using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Tilemaps;

public class FarmPlotManager : MonoBehaviour
{
    public static FarmPlotManager Instance; // Khai báo Singleton ở đầu file
    private List<CropData> cropDatabase = new List<CropData>();

    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private Tilemap farmSoilTilemap;
    [SerializeField] private Tilemap farmSoilPreviewTilemap;

    [Header("Farm Tile")]
    [SerializeField] private TileBase soilTile;
    [SerializeField] private TileBase previewTile;

    [Header("Crop")]
    public CropData selectedCrop;

    [Header("Progress UI")]
    [SerializeField] private ProgressCircleUI progressCirclePrefab;
    [SerializeField] private Canvas progressCanvas;

    [Header("Bug Event Visual")]
    [SerializeField] private GameObject bugAlertPrefab; 

    [Header("Terrain Action Time")]
    [Min(0f)] [SerializeField] private float cultivateDuration = 1f;
    [Min(0f)] [SerializeField] private float removePlotDuration = 1f;

    [Header("Plot Footprint")]
    [SerializeField]
    private List<Vector3Int> footprintOffsets = new List<Vector3Int>
    {
        new Vector3Int(0, 0, 0), new Vector3Int(1, 0, 0), new Vector3Int(2, 0, 0),
        new Vector3Int(0, 1, 0), new Vector3Int(1, 1, 0), new Vector3Int(2, 1, 0)
    };

    [Header("Crop Visual")]
    [SerializeField] private Vector3 cropVisualOffset = new Vector3(0f, 0.25f, 0f);
    [SerializeField] private string cropSortingLayer = "Default";
    [SerializeField] private int cropSortingOrder = 50;

    [Header("Preview Colors")]
    [SerializeField] private Color validPreviewColor = new Color(1f, 1f, 1f, 0.45f);
    [SerializeField] private Color invalidPreviewColor = new Color(1f, 0.15f, 0.15f, 0.55f);
    [SerializeField] private Color seedPreviewColor = new Color(0.3f, 1f, 0.3f, 0.65f);
    [SerializeField] private Color waterPreviewColor = new Color(0.25f, 0.65f, 1f, 0.65f);
    [SerializeField] private Color harvestPreviewColor = new Color(1f, 0.85f, 0.2f, 0.65f);
    [SerializeField] private Color handPreviewColor = new Color(1f, 0.55f, 0.1f, 0.7f);
    [SerializeField] private Color removePreviewColor = new Color(1f, 0.25f, 0.05f, 0.7f);

    private readonly HashSet<Vector3Int> occupiedCells = new HashSet<Vector3Int>();
    private readonly HashSet<Vector3Int> pendingPlots = new HashSet<Vector3Int>();
    private readonly Dictionary<Vector3Int, Vector3Int> cellToPlotOrigin = new Dictionary<Vector3Int, Vector3Int>();
    private readonly Dictionary<Vector3Int, FarmPlot> plots = new Dictionary<Vector3Int, FarmPlot>();

    [Header("Mobile Farm Touch")]
    [SerializeField, Min(1f)] private float maxTapMovementPixels = 45f;
    [SerializeField, Min(0.05f)] private float maxTapDurationSeconds = 0.4f;

    private int trackedTouchId = -1;
    private Vector2 trackedTouchStart;
    private float trackedTouchStartTime;
    private bool canTapWorld;
    private bool blockedByMultiTouch;
    private readonly List<RaycastResult> touchUIRaycasts = new List<RaycastResult>(8);

    private void Awake()
    {
        Instance = this; // Gán Singleton
        if (mainCamera == null) mainCamera = Camera.main;
        if (previewTile == null) previewTile = soilTile;

        // TỰ ĐỘNG NẠP DANH SÁCH CÂY TỪ RESOURCES
        CropData[] loadedCrops = Resources.LoadAll<CropData>("CropData");
        cropDatabase = new List<CropData>(loadedCrops);

        SetupPreviewTilemap();
        RebuildPlotData();
        ClearPreview();
    }

    private void Start()
    {
        // TỰ ĐỘNG VẼ LẠI NÔNG TRẠI TỪ MÂY
        LoadPlotsFromCloud();

        // // SAU KHI LOAD XONG, KIỂM TRA XEM CÓ PHẢI VỪA THẮNG GAME VỀ KHÔNG
        // if (MinigameBridge.IsMinigameSuccess)
        // {
        //     ClearAllBugs(); // Diệt sạch bọ toàn map
        //     MinigameBridge.IsMinigameSuccess = false; // Reset lại cờ báo hiệu
        // }
    }

    private void Update()
    {
        if (mainCamera == null || farmSoilTilemap == null || ToolManager.Instance == null ||
            InventoryUI.IsOpen || WarehouseController.IsPointerOverWarehouse ||
            ModalUIBlocker.IsModalOpen)
        {
            ResetTouchTracking();
            ClearPreview();
            return;
        }

        ToolType currentTool = ToolManager.Instance.CurrentTool;
        if (currentTool == ToolType.None)
        {
            ResetTouchTracking();
            ClearPreview();
            return;
        }

        // Android: use native touch instead of mouse emulation.
        if (Application.isMobilePlatform && Touchscreen.current != null)
        {
            HandleMobileTouch(currentTool);
            return;
        }

        HandleMouseInput(currentTool);
    }

    private void HandleMouseInput(ToolType tool)
    {
        if (Mouse.current == null)
        {
            ClearPreview();
            return;
        }

        Vector2 screenPosition = Mouse.current.position.ReadValue();
        if (!TryGetScreenCell(screenPosition, out Vector3Int cellPosition))
        {
            ClearPreview();
            return;
        }

        UpdatePreview(tool, cellPosition);

        if (IsPointerOverUI() || !Mouse.current.leftButton.wasPressedThisFrame)
            return;

        ExecuteTool(tool, cellPosition);
    }

    private void HandleMobileTouch(ToolType tool)
    {
        var touches = Touchscreen.current.touches;
        int pressedCount = 0;
        TouchControl onlyPressedTouch = null;
        TouchControl trackedRelease = null;

        foreach (TouchControl touch in touches)
        {
            if (touch.press.isPressed)
            {
                pressedCount++;
                if (pressedCount == 1)
                    onlyPressedTouch = touch;
            }

            if (touch.press.wasReleasedThisFrame &&
                touch.touchId.ReadValue() == trackedTouchId)
            {
                trackedRelease = touch;
            }
        }

        // Pinch / multi-touch must never cultivate or plant.
        if (pressedCount > 1)
        {
            canTapWorld = false;
            blockedByMultiTouch = true;
            ClearPreview();
            return;
        }

        if (pressedCount == 1)
        {
            int id = onlyPressedTouch.touchId.ReadValue();
            Vector2 position = onlyPressedTouch.position.ReadValue();

            if (onlyPressedTouch.press.wasPressedThisFrame)
            {
                trackedTouchId = id;
                trackedTouchStart = position;
                trackedTouchStartTime = Time.unscaledTime;
                canTapWorld = !blockedByMultiTouch && !IsScreenPointOverUI(position);
            }
            else if (trackedTouchId != id)
            {
                // If a gesture starts while the component is not tracking,
                // don't retroactively turn it into a planting tap.
                trackedTouchId = id;
                canTapWorld = false;
            }

            if (Vector2.Distance(trackedTouchStart, position) > maxTapMovementPixels ||
                Time.unscaledTime - trackedTouchStartTime > maxTapDurationSeconds)
            {
                canTapWorld = false;
            }

            if (!canTapWorld || blockedByMultiTouch || IsScreenPointOverUI(position) ||
                !TryGetScreenCell(position, out Vector3Int previewCell))
            {
                ClearPreview();
                return;
            }

            UpdatePreview(tool, previewCell);
            return;
        }

        // A valid tap is executed on RELEASE, not on initial press.
        // This prevents one-finger camera pan from accidentally planting.
        ClearPreview();
        if (trackedRelease != null && canTapWorld && !blockedByMultiTouch)
        {
            Vector2 releasePosition = trackedRelease.position.ReadValue();
            bool isQuickTap =
                Vector2.Distance(trackedTouchStart, releasePosition) <= maxTapMovementPixels &&
                Time.unscaledTime - trackedTouchStartTime <= maxTapDurationSeconds;

            if (isQuickTap && !IsScreenPointOverUI(releasePosition) &&
                TryGetScreenCell(releasePosition, out Vector3Int tapCell))
            {
                ExecuteTool(tool, tapCell);
            }
        }

        ResetTouchTracking();
    }

    private void ResetTouchTracking()
    {
        trackedTouchId = -1;
        trackedTouchStart = Vector2.zero;
        trackedTouchStartTime = 0f;
        canTapWorld = false;
        blockedByMultiTouch = false;
    }

    private bool TryGetScreenCell(Vector2 screenPosition, out Vector3Int cellPosition)
    {
        cellPosition = Vector3Int.zero;
        if (mainCamera == null || farmSoilTilemap == null) return false;

        float distance = Mathf.Abs(mainCamera.transform.position.z -
                                    farmSoilTilemap.transform.position.z);
        Vector3 worldPosition = mainCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, distance));
        cellPosition = farmSoilTilemap.WorldToCell(worldPosition);
        return true;
    }

    private bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private bool IsScreenPointOverUI(Vector2 screenPosition)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return false;

        PointerEventData pointer = new PointerEventData(eventSystem)
        {
            position = screenPosition
        };
        touchUIRaycasts.Clear();
        eventSystem.RaycastAll(pointer, touchUIRaycasts);
        return touchUIRaycasts.Count > 0;
    }

    private void ExecuteTool(ToolType tool, Vector3Int cellPosition)
    {
        switch (tool)
        {
            case ToolType.Hoe: TryCreateFarmPlot(cellPosition); break;
            case ToolType.Seed: TryUseSeed(cellPosition); break;
            case ToolType.Water: TryWater(cellPosition); break;
            case ToolType.Harvest: TryHarvest(cellPosition); break;
            case ToolType.Hand: TryUseHand(cellPosition); break;
            case ToolType.RemoveFarm: TryRemoveFarmPlot(cellPosition); break;
        }
    }

    private void UpdatePreview(ToolType tool, Vector3Int cellPosition)
    {
        ClearPreview();
        if (farmSoilPreviewTilemap == null || previewTile == null) return;

        if (tool == ToolType.Hoe)
        {
            bool valid = CanPlacePlot(cellPosition);
            SetPreviewTile(cellPosition, valid ? validPreviewColor : invalidPreviewColor);
            return;
        }

        if (!cellToPlotOrigin.TryGetValue(cellPosition, out Vector3Int origin)) return;
        if (!plots.TryGetValue(origin, out FarmPlot plot)) return;

        bool validTool = false;
        Color previewColor = invalidPreviewColor;

        switch (tool)
        {
            case ToolType.Seed:
                validTool = plot.CanPlant && selectedCrop != null;
                previewColor = seedPreviewColor;
                break;
            case ToolType.Water:
                validTool = plot.CanWater;
                previewColor = waterPreviewColor;
                break;
            case ToolType.Harvest:
                validTool = plot.CanHarvest;
                previewColor = harvestPreviewColor;
                break;
            case ToolType.Hand:
                validTool = plot.CanUseHand;
                previewColor = handPreviewColor;
                break;
            case ToolType.RemoveFarm:
                validTool = plot.CanRemoveWholePlot;
                previewColor = removePreviewColor;
                break;
        }

        SetPreviewTile(origin, validTool ? previewColor : invalidPreviewColor);
    }

    private void SetPreviewTile(Vector3Int cell, Color color)
    {
        if (farmSoilPreviewTilemap == null || previewTile == null) return;
        farmSoilPreviewTilemap.SetTile(cell, previewTile);
        farmSoilPreviewTilemap.SetTileFlags(cell, TileFlags.None);
        farmSoilPreviewTilemap.SetColor(cell, color);
    }

    private void ClearPreview()
    {
        if (farmSoilPreviewTilemap != null) farmSoilPreviewTilemap.ClearAllTiles();
    }

    private bool CanPlacePlot(Vector3Int origin)
    {
        foreach (Vector3Int offset in footprintOffsets)
        {
            Vector3Int target = origin + offset;
            if (!groundTilemap.HasTile(target) || occupiedCells.Contains(target) || pendingPlots.Contains(target)) return false;
        }
        return true;
    }

    private void TryCreateFarmPlot(Vector3Int origin)
    {
        if (!CanPlacePlot(origin)) return;
        foreach (Vector3Int offset in footprintOffsets) pendingPlots.Add(origin + offset);
        StartCoroutine(CreateFarmPlotRoutine(origin));
    }

    private IEnumerator CreateFarmPlotRoutine(Vector3Int origin)
    {
        Vector3 worldPosition = farmSoilTilemap.GetCellCenterWorld(origin);
        yield return RunWorldProgress(worldPosition, cultivateDuration, new Color(1f, 0.8f, 0.2f, 1f));

        farmSoilTilemap.SetTile(origin, soilTile);

        foreach (Vector3Int offset in footprintOffsets)
        {
            Vector3Int target = origin + offset;
            pendingPlots.Remove(target);
            occupiedCells.Add(target);
            cellToPlotOrigin[target] = origin;
        }

        CreatePlotObject(origin);
        ClearPreview();
    }

    private void TryUseSeed(Vector3Int cell)
    {
        if (selectedCrop == null || !TryGetPlot(cell, out FarmPlot plot)) return;
        plot.TryPlant(selectedCrop);
    }

    private void TryWater(Vector3Int cell)
    {
        if (TryGetPlot(cell, out FarmPlot plot)) plot.TryWater();
    }

    private void TryHarvest(Vector3Int cell)
    {
        if (TryGetPlot(cell, out FarmPlot plot)) plot.TryHarvest();
    }

    private void TryUseHand(Vector3Int cell)
    {
        if (TryGetPlot(cell, out FarmPlot plot))
        {
            plot.TryUseHand();
        }
    }

    private void TryRemoveFarmPlot(Vector3Int cell)
    {
        if (!TryGetPlot(cell, out FarmPlot plot) || !plot.CanRemoveWholePlot) return;
        StartCoroutine(RemoveFarmPlotRoutine(plot));
    }

    private IEnumerator RemoveFarmPlotRoutine(FarmPlot plot)
    {
        yield return RunWorldProgress(plot.transform.position, removePlotDuration, new Color(1f, 0.3f, 0.1f, 1f));

        Vector3Int origin = plot.OriginCell;
        farmSoilTilemap.SetTile(origin, null);

        foreach (Vector3Int offset in footprintOffsets)
        {
            Vector3Int target = origin + offset;
            occupiedCells.Remove(target);
            cellToPlotOrigin.Remove(target);
            pendingPlots.Remove(target);
        }

        plots.Remove(origin);
        Destroy(plot.gameObject);
        ClearPreview();
    }

    private bool TryGetPlot(Vector3Int cell, out FarmPlot plot)
    {
        plot = null;
        if (!cellToPlotOrigin.TryGetValue(cell, out Vector3Int origin)) return false;
        return plots.TryGetValue(origin, out plot);
    }

    private void CreatePlotObject(Vector3Int origin)
    {
        if (plots.ContainsKey(origin)) return;

        GameObject plotObject = new GameObject($"FarmPlot_{origin.x}_{origin.y}");
        plotObject.transform.position = farmSoilTilemap.GetCellCenterWorld(origin);

        FarmPlot plot = plotObject.AddComponent<FarmPlot>();

        plot.Initialize(
            origin,
            mainCamera,
            progressCirclePrefab,
            progressCanvas != null ? progressCanvas.transform : null,
            cropVisualOffset,
            cropSortingLayer,
            cropSortingOrder,
            bugAlertPrefab
        );

        plots.Add(origin, plot);
    }

    private void RebuildPlotData()
    {
        occupiedCells.Clear();
        pendingPlots.Clear();
        cellToPlotOrigin.Clear();
        plots.Clear();

        if (farmSoilTilemap == null) return;

        BoundsInt bounds = farmSoilTilemap.cellBounds;
        foreach (Vector3Int cell in bounds.allPositionsWithin)
        {
            if (!farmSoilTilemap.HasTile(cell)) continue;

            Vector3Int origin = cell;
            foreach (Vector3Int offset in footprintOffsets)
            {
                Vector3Int target = origin + offset;
                occupiedCells.Add(target);
                cellToPlotOrigin[target] = origin;
            }

            CreatePlotObject(origin);
        }
    }

    private IEnumerator RunWorldProgress(Vector3 worldPosition, float duration, Color color)
    {
        if (duration <= 0f) yield break;
        if (progressCirclePrefab == null || progressCanvas == null || mainCamera == null)
        {
            yield return new WaitForSeconds(duration);
            yield break;
        }

        ProgressCircleUI progressUI = Instantiate(progressCirclePrefab, progressCanvas.transform);
        yield return progressUI.Play(worldPosition, mainCamera, duration, color);
        if (progressUI != null) Destroy(progressUI.gameObject);
    }

    private void SetupPreviewTilemap()
    {
        if (farmSoilPreviewTilemap == null) return;
        TilemapRenderer renderer = farmSoilPreviewTilemap.GetComponent<TilemapRenderer>();
        if (renderer != null) renderer.sortingOrder = 100;
    }

    // ============================================================
    // DỒN DỮ LIỆU LƯU & TẢI Ô ĐẤT VỚI PLAYFAB
    // ============================================================

    public void SavePlotsToCloud()
    {
        if (FarmDataManager.Instance == null) return;

        FarmDataManager.Instance.Data.plots.Clear();

        foreach (var pair in plots)
        {
            Vector3Int origin = pair.Key;
            FarmPlot plot = pair.Value;

            PlotSaveData saveData = new PlotSaveData
            {
                x = origin.x,
                y = origin.y,
                z = origin.z,
                state = plot.State.ToString(),
                cropName = plot.CurrentCropData != null ? plot.CurrentCropData.cropName : "",
                hasBug = plot.HasBugEvent,
                progress = plot.CurrentProgress // LƯU % THỜI GIAN ĐÃ LỚN
            };

            FarmDataManager.Instance.Data.plots.Add(saveData);
        }

        FarmDataManager.Instance.SaveFarmData();
        Debug.Log("[FarmPlotManager] Đã lưu dữ liệu Ô đất lên PlayFab!");
    }

    public void LoadPlotsFromCloud()
    {
        if (FarmDataManager.Instance == null) return;
        var cloudPlots = FarmDataManager.Instance.Data.plots;
        if (cloudPlots == null || cloudPlots.Count == 0) return;

        foreach (var saveData in cloudPlots)
        {
            Vector3Int origin = new Vector3Int(saveData.x, saveData.y, saveData.z);

            // 1. Phục hồi khung đất
            if (!farmSoilTilemap.HasTile(origin))
            {
                farmSoilTilemap.SetTile(origin, soilTile);
                foreach (Vector3Int offset in footprintOffsets)
                {
                    Vector3Int target = origin + offset;
                    occupiedCells.Add(target);
                    cellToPlotOrigin[target] = origin;
                }
                CreatePlotObject(origin);
            }

            // 2. Phục hồi hình hài cái cây
            if (plots.TryGetValue(origin, out FarmPlot plot))
            {
                CropData matchedCrop = cropDatabase.Find(c => c != null && c.cropName == saveData.cropName);
                
                if (System.Enum.TryParse(saveData.state, out FarmPlotState parsedState))
                {
                    // TẢI % THỜI GIAN ĐÃ LỚN VÀO LẠI
                    plot.ForceRestore(parsedState, matchedCrop, saveData.hasBug, saveData.progress);
                }
            }
        }
        Debug.Log("[FarmPlotManager] Đã TÁI TẠO NÔNG TRẠI TỪ MÂY THÀNH CÔNG!");
    }

    // DIỆT SẠCH BỌ TRÊN TOÀN MAP
    public void ClearAllBugs()
    {
        bool hasChanged = false;
        
        foreach (var pair in plots)
        {
            if (pair.Value.HasBugEvent)
            {
                pair.Value.ClearBugEvent();
                hasChanged = true;
            }
        }
        
        if (hasChanged)
        {
            SavePlotsToCloud();
            Debug.Log("[FarmPlotManager] Đã diệt sạch bọ toàn nông trại sau khi Win Minigame!");
        }
    }

    private void OnDisable()
    {
        ResetTouchTracking();
        ClearPreview();
    }

    // Tự động được gọi khi Scene hiện tại bị hủy (chuyển Scene)
    private void OnDestroy()
    {
        if (Instance == this)
        {
            SavePlotsToCloud();
            Debug.Log("[Auto-Save] Đã lưu mây trước khi rời Scene Nông Trại!");
        }
    }

    // Dự phòng: Tự động lưu khi người chơi ẩn app ra ngoài (trên điện thoại)
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && Instance == this)
        {
            SavePlotsToCloud();
            Debug.Log("[Auto-Save] Đã lưu mây vì người chơi ẩn Game!");
        }
    }
}