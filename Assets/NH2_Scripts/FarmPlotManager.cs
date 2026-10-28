using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

public class FarmPlotManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private Camera mainCamera;

    [SerializeField]
    private Tilemap groundTilemap;

    [SerializeField]
    private Tilemap farmSoilTilemap;

    [SerializeField]
    private Tilemap farmSoilPreviewTilemap;

    [Header("Farm Tile")]
    [SerializeField]
    private TileBase soilTile;

    [SerializeField]
    private TileBase previewTile;

    [Header("Crop")]
    public CropData selectedCrop; // Đổi thành public để bên ngoài gán vào được

    [Header("Progress UI")]
    [SerializeField]
    private ProgressCircleUI progressCirclePrefab;

    [SerializeField]
    private Canvas progressCanvas;

    [Header("Terrain Action Time")]
    [Min(0f)]
    [SerializeField]
    private float cultivateDuration = 1f;

    [Min(0f)]
    [SerializeField]
    private float removePlotDuration = 1f;

    [Header("Plot Footprint")]
    [SerializeField]
    private List<Vector3Int> footprintOffsets =
        new List<Vector3Int>
        {
            new Vector3Int(0, 0, 0),
            new Vector3Int(1, 0, 0),
            new Vector3Int(2, 0, 0),

            new Vector3Int(0, 1, 0),
            new Vector3Int(1, 1, 0),
            new Vector3Int(2, 1, 0)
        };

    [Header("Crop Visual")]
    [SerializeField]
    private Vector3 cropVisualOffset =
        new Vector3(
            0f,
            0.25f,
            0f
        );

    [SerializeField]
    private string cropSortingLayer =
        "Default";

    [SerializeField]
    private int cropSortingOrder = 50;

    [Header("Preview Colors")]

    [SerializeField]
    private Color validPreviewColor =
        new Color(
            1f,
            1f,
            1f,
            0.45f
        );

    [SerializeField]
    private Color invalidPreviewColor =
        new Color(
            1f,
            0.15f,
            0.15f,
            0.55f
        );

    [SerializeField]
    private Color seedPreviewColor =
        new Color(
            0.3f,
            1f,
            0.3f,
            0.65f
        );

    [SerializeField]
    private Color waterPreviewColor =
        new Color(
            0.25f,
            0.65f,
            1f,
            0.65f
        );

    [SerializeField]
    private Color harvestPreviewColor =
        new Color(
            1f,
            0.85f,
            0.2f,
            0.65f
        );

    [SerializeField]
    private Color handPreviewColor =
        new Color(
            1f,
            0.55f,
            0.1f,
            0.7f
        );

    [SerializeField]
    private Color removePreviewColor =
        new Color(
            1f,
            0.25f,
            0.05f,
            0.7f
        );

    // ============================================================
    // DATA
    // ============================================================

    private readonly HashSet<Vector3Int>
        occupiedCells =
        new HashSet<Vector3Int>();

    private readonly HashSet<Vector3Int>
        pendingPlots =
        new HashSet<Vector3Int>();

    private readonly Dictionary<
        Vector3Int,
        Vector3Int>
        cellToPlotOrigin =
        new Dictionary<
            Vector3Int,
            Vector3Int>();

    private readonly Dictionary<
        Vector3Int,
        FarmPlot>
        plots =
        new Dictionary<
            Vector3Int,
            FarmPlot>();

    // ============================================================
    // UNITY
    // ============================================================

    private void Awake()
    {
        if (mainCamera == null)
        {
            mainCamera =
                Camera.main;
        }

        if (previewTile == null)
        {
            previewTile =
                soilTile;
        }

        SetupPreviewTilemap();

        RebuildPlotData();

        ClearPreview();
    }

    private void Update()
    {
        if (Mouse.current == null)
            return;

        if (ToolManager.Instance == null)
            return;
        
        if (InventoryUI.IsOpen ||
    WarehouseController.IsPointerOverWarehouse)
{
    ClearPreview();
    return;
}

        ToolType currentTool =
            ToolManager.Instance.CurrentTool;

        // --------------------------------------------------------
        // NONE
        // --------------------------------------------------------

        if (currentTool == ToolType.None)
        {
            ClearPreview();
            return;
        }

        // --------------------------------------------------------
        // MOUSE CELL
        // --------------------------------------------------------

        if (!TryGetMouseCell(
                out Vector3Int cellPosition))
        {
            ClearPreview();
            return;
        }

        // --------------------------------------------------------
        // PREVIEW
        // --------------------------------------------------------

        UpdatePreview(
            currentTool,
            cellPosition
        );

        // Không cho click xuyên UI
        if (IsPointerOverUI())
            return;

        // Chưa click
        if (!Mouse.current.leftButton
            .wasPressedThisFrame)
        {
            return;
        }

        // --------------------------------------------------------
        // TOOL ACTION
        // --------------------------------------------------------

        switch (currentTool)
        {
            case ToolType.Hoe:

                TryCreateFarmPlot(
                    cellPosition
                );

                break;

            case ToolType.Seed:

                TryUseSeed(
                    cellPosition
                );

                break;

            case ToolType.Water:

                TryWater(
                    cellPosition
                );

                break;

            case ToolType.Harvest:

                TryHarvest(
                    cellPosition
                );

                break;

            case ToolType.Hand:

                TryUseHand(
                    cellPosition
                );

                break;

            case ToolType.RemoveFarm:

                TryRemoveFarmPlot(
                    cellPosition
                );

                break;
        }
    }

    // ============================================================
    // MOUSE → CELL
    // ============================================================

    private bool TryGetMouseCell(
        out Vector3Int cellPosition)
    {
        cellPosition =
            Vector3Int.zero;

        if (mainCamera == null ||
            farmSoilTilemap == null)
        {
            return false;
        }

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        float distance =
            Mathf.Abs(
                mainCamera.transform.position.z -
                farmSoilTilemap.transform.position.z
            );

        Vector3 worldPosition =
            mainCamera.ScreenToWorldPoint(
                new Vector3(
                    mousePosition.x,
                    mousePosition.y,
                    distance
                )
            );

        cellPosition =
            farmSoilTilemap.WorldToCell(
                worldPosition
            );

        return true;
    }

    // ============================================================
    // UI CHECK
    // ============================================================

    private bool IsPointerOverUI()
    {
        if (EventSystem.current == null)
            return false;

        return EventSystem.current
            .IsPointerOverGameObject();
    }

    // ============================================================
    // PREVIEW
    // ============================================================

    private void UpdatePreview(
        ToolType tool,
        Vector3Int cellPosition)
    {
        ClearPreview();

        if (farmSoilPreviewTilemap == null ||
            previewTile == null)
        {
            return;
        }

        // ========================================================
        // HOE
        // ========================================================

        if (tool == ToolType.Hoe)
        {
            bool valid =
                CanPlacePlot(
                    cellPosition
                );

            SetPreviewTile(
                cellPosition,
                valid
                    ? validPreviewColor
                    : invalidPreviewColor
            );

            return;
        }

        // ========================================================
        // FIND PLOT
        // ========================================================

        if (!cellToPlotOrigin.TryGetValue(
                cellPosition,
                out Vector3Int origin))
        {
            return;
        }

        if (!plots.TryGetValue(
                origin,
                out FarmPlot plot))
        {
            return;
        }

        bool validTool = false;

        Color previewColor =
            invalidPreviewColor;

        switch (tool)
        {
            case ToolType.Seed:

                validTool =
                    plot.CanPlant &&
                    selectedCrop != null;

                previewColor =
                    seedPreviewColor;

                break;

            case ToolType.Water:

                validTool =
                    plot.CanWater;

                previewColor =
                    waterPreviewColor;

                break;

            case ToolType.Harvest:

                validTool =
                    plot.CanHarvest;

                previewColor =
                    harvestPreviewColor;

                break;

            case ToolType.Hand:

                // Mature -> Harvest
                // Stubble -> Clear
                validTool =
                    plot.CanUseHand;

                previewColor =
                    handPreviewColor;

                break;

            case ToolType.RemoveFarm:

                validTool =
                    plot.CanRemoveWholePlot;

                previewColor =
                    removePreviewColor;

                break;
        }

        SetPreviewTile(
            origin,
            validTool
                ? previewColor
                : invalidPreviewColor
        );
    }

    private void SetPreviewTile(
        Vector3Int cell,
        Color color)
    {
        if (farmSoilPreviewTilemap == null ||
            previewTile == null)
        {
            return;
        }

        farmSoilPreviewTilemap.SetTile(
            cell,
            previewTile
        );

        // Cho phép thay đổi màu Tile
        farmSoilPreviewTilemap.SetTileFlags(
            cell,
            TileFlags.None
        );

        farmSoilPreviewTilemap.SetColor(
            cell,
            color
        );
    }

    private void ClearPreview()
    {
        if (farmSoilPreviewTilemap == null)
            return;

        farmSoilPreviewTilemap.ClearAllTiles();
    }

    // ============================================================
    // CREATE FARM PLOT
    // ============================================================

    private bool CanPlacePlot(
        Vector3Int origin)
    {
        foreach (
            Vector3Int offset
            in footprintOffsets)
        {
            Vector3Int target =
                origin + offset;

            if (!groundTilemap.HasTile(
                    target))
            {
                return false;
            }

            if (occupiedCells.Contains(
                    target))
            {
                return false;
            }

            if (pendingPlots.Contains(
                    target))
            {
                return false;
            }
        }

        return true;
    }

    private void TryCreateFarmPlot(
        Vector3Int origin)
    {
        if (!CanPlacePlot(origin))
            return;

        // Khóa vùng ngay khi bắt đầu
        foreach (
            Vector3Int offset
            in footprintOffsets)
        {
            pendingPlots.Add(
                origin + offset
            );
        }

        StartCoroutine(
            CreateFarmPlotRoutine(
                origin
            )
        );
    }

    private IEnumerator CreateFarmPlotRoutine(
        Vector3Int origin)
    {
        Vector3 worldPosition =
            farmSoilTilemap
                .GetCellCenterWorld(
                    origin
                );

        yield return RunWorldProgress(
            worldPosition,
            cultivateDuration,
            new Color(
                1f,
                0.8f,
                0.2f,
                1f
            )
        );

        farmSoilTilemap.SetTile(
            origin,
            soilTile
        );

        foreach (
            Vector3Int offset
            in footprintOffsets)
        {
            Vector3Int target =
                origin + offset;

            pendingPlots.Remove(
                target
            );

            occupiedCells.Add(
                target
            );

            cellToPlotOrigin[target] =
                origin;
        }

        CreatePlotObject(
            origin
        );

        ClearPreview();

        Debug.Log(
            "Đã tạo Farm Plot."
        );
    }

    // ============================================================
    // SEED
    // ============================================================

    private void TryUseSeed(
        Vector3Int cell)
    {
        if (selectedCrop == null)
        {
            Debug.LogWarning(
                "Chưa gán Selected Crop."
            );

            return;
        }

        if (!TryGetPlot(
                cell,
                out FarmPlot plot))
        {
            return;
        }

        plot.TryPlant(
            selectedCrop
        );
    }

    // ============================================================
    // WATER
    // ============================================================

    private void TryWater(
        Vector3Int cell)
    {
        if (!TryGetPlot(
                cell,
                out FarmPlot plot))
        {
            return;
        }

        plot.TryWater();
    }

    // ============================================================
    // HARVEST
    // ============================================================

    private void TryHarvest(
        Vector3Int cell)
    {
        if (!TryGetPlot(
                cell,
                out FarmPlot plot))
        {
            return;
        }

        plot.TryHarvest();
    }

    // ============================================================
    // HAND
    // ============================================================

    private void TryUseHand(
        Vector3Int cell)
    {
        if (!TryGetPlot(
                cell,
                out FarmPlot plot))
        {
            return;
        }

        plot.TryUseHand();
    }

    // ============================================================
    // REMOVE FARM
    // ============================================================

    private void TryRemoveFarmPlot(
        Vector3Int cell)
    {
        if (!TryGetPlot(
                cell,
                out FarmPlot plot))
        {
            return;
        }

        if (!plot.CanRemoveWholePlot)
        {
            Debug.Log(
                "Không thể xóa Plot hiện tại."
            );

            return;
        }

        StartCoroutine(
            RemoveFarmPlotRoutine(
                plot
            )
        );
    }

    private IEnumerator RemoveFarmPlotRoutine(
        FarmPlot plot)
    {
        yield return RunWorldProgress(
            plot.transform.position,
            removePlotDuration,
            new Color(
                1f,
                0.3f,
                0.1f,
                1f
            )
        );

        Vector3Int origin =
            plot.OriginCell;

        farmSoilTilemap.SetTile(
            origin,
            null
        );

        foreach (
            Vector3Int offset
            in footprintOffsets)
        {
            Vector3Int target =
                origin + offset;

            occupiedCells.Remove(
                target
            );

            cellToPlotOrigin.Remove(
                target
            );

            pendingPlots.Remove(
                target
            );
        }

        plots.Remove(
            origin
        );

        Destroy(
            plot.gameObject
        );

        ClearPreview();
    }

    // ============================================================
    // GET PLOT
    // ============================================================

    private bool TryGetPlot(
        Vector3Int cell,
        out FarmPlot plot)
    {
        plot = null;

        if (!cellToPlotOrigin.TryGetValue(
                cell,
                out Vector3Int origin))
        {
            return false;
        }

        return plots.TryGetValue(
            origin,
            out plot
        );
    }

    // ============================================================
    // CREATE PLOT OBJECT
    // ============================================================

    private void CreatePlotObject(
        Vector3Int origin)
    {
        if (plots.ContainsKey(origin))
            return;

        GameObject plotObject =
            new GameObject(
                $"FarmPlot_{origin.x}_{origin.y}"
            );

        plotObject.transform.position =
            farmSoilTilemap
                .GetCellCenterWorld(
                    origin
                );

        FarmPlot plot =
            plotObject.AddComponent<FarmPlot>();

        plot.Initialize(
            origin,
            mainCamera,
            progressCirclePrefab,
            progressCanvas != null
                ? progressCanvas.transform
                : null,
            cropVisualOffset,
            cropSortingLayer,
            cropSortingOrder
        );

        plots.Add(
            origin,
            plot
        );
    }

    // ============================================================
    // REBUILD PLOTS
    // ============================================================

    private void RebuildPlotData()
    {
        occupiedCells.Clear();
        pendingPlots.Clear();
        cellToPlotOrigin.Clear();
        plots.Clear();

        if (farmSoilTilemap == null)
            return;

        BoundsInt bounds =
            farmSoilTilemap.cellBounds;

        foreach (
            Vector3Int cell
            in bounds.allPositionsWithin)
        {
            if (!farmSoilTilemap.HasTile(
                    cell))
            {
                continue;
            }

            Vector3Int origin =
                cell;

            foreach (
                Vector3Int offset
                in footprintOffsets)
            {
                Vector3Int target =
                    origin + offset;

                occupiedCells.Add(
                    target
                );

                cellToPlotOrigin[
                    target
                ] = origin;
            }

            CreatePlotObject(
                origin
            );
        }
    }

    // ============================================================
    // PROGRESS
    // ============================================================

    private IEnumerator RunWorldProgress(
        Vector3 worldPosition,
        float duration,
        Color color)
    {
        if (duration <= 0f)
            yield break;

        if (progressCirclePrefab == null ||
            progressCanvas == null ||
            mainCamera == null)
        {
            yield return new WaitForSeconds(
                duration
            );

            yield break;
        }

        ProgressCircleUI progressUI =
            Instantiate(
                progressCirclePrefab,
                progressCanvas.transform
            );

        yield return progressUI.Play(
            worldPosition,
            mainCamera,
            duration,
            color
        );

        if (progressUI != null)
        {
            Destroy(
                progressUI.gameObject
            );
        }
    }

    // ============================================================
    // PREVIEW TILEMAP
    // ============================================================

    private void SetupPreviewTilemap()
    {
        if (farmSoilPreviewTilemap == null)
            return;

        TilemapRenderer renderer =
            farmSoilPreviewTilemap
                .GetComponent<TilemapRenderer>();

        if (renderer != null)
        {
            renderer.sortingOrder = 100;
        }
    }
}