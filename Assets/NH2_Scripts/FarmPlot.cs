using System;
using System.Collections;
using UnityEngine;

public enum FarmPlotState
{
    Empty,
    Seedling,
    Growing,
    Mature,
    Stubble
}

public class FarmPlot : MonoBehaviour
{
    // ============================================================
    // STATE
    // ============================================================
    public FarmPlotState State { get; private set; } = FarmPlotState.Empty;
    public Vector3Int OriginCell { get; private set; }
    public bool IsBusy { get; private set; }

    // ============================================================
    // MINIGAME / SÂU BỌ EVENT
    // ============================================================
    [Header("== MINIGAME EVENT ==")]
    private GameObject bugAlertIcon;
    [Range(0f, 100f)] [SerializeField] private float bugSpawnChance = 100f; // Tỉ lệ 30%
    
    public bool HasBugEvent { get; private set; } = false;
    private int lastRolledStage = -1;

    // ============================================================
    // AVAILABLE ACTIONS
    // ============================================================
    public bool CanPlant => !IsBusy && State == FarmPlotState.Empty;
    public bool CanWater => !IsBusy && State == FarmPlotState.Seedling;
    public bool CanHarvest => !IsBusy && State == FarmPlotState.Mature;
    public bool CanClearStubble => !IsBusy && State == FarmPlotState.Stubble;
    public bool CanUseHand => !IsBusy && (State == FarmPlotState.Mature || State == FarmPlotState.Stubble);
    public bool CanRemoveWholePlot => !IsBusy && State == FarmPlotState.Empty;

    // ============================================================
    // CROP DATA
    // ============================================================
    private CropData cropData;
    public CropData CurrentCropData => cropData;

    // ============================================================
    // PROGRESS & VISUAL
    // ============================================================
    private ProgressCircleUI progressCirclePrefab;
    private Transform progressCanvas;
    private Camera mainCamera;
    private GameObject cropVisualObject;
    private SpriteRenderer cropRenderer;
    private Vector3 cropVisualOffset;
    private string cropSortingLayer;
    private int cropSortingOrder;

    public void Initialize(
        Vector3Int originCell,
        Camera camera,
        ProgressCircleUI progressPrefab,
        Transform canvas,
        Vector3 visualOffset,
        string sortingLayer,
        int sortingOrder,
        GameObject bugPrefab) // BỔ SUNG: Nạp Prefab từ FarmPlotManager
    {
        OriginCell = originCell;
        mainCamera = camera;
        progressCirclePrefab = progressPrefab;
        progressCanvas = canvas;
        cropVisualOffset = visualOffset;
        cropSortingLayer = sortingLayer;
        cropSortingOrder = sortingOrder;
        State = FarmPlotState.Empty;

        CreateCropVisual();

        // TỰ ĐỘNG TẠO ICON BỌ TỪ PREFAB VÀ ẨN ĐI
        if (bugPrefab != null)
        {
            bugAlertIcon = Instantiate(bugPrefab, transform);
            bugAlertIcon.transform.localPosition = visualOffset + new Vector3(0, 0.8f, 0); // Đặt bay cao hơn cây 0.8m
            bugAlertIcon.SetActive(false);
        }
    }

    private void CreateCropVisual()
    {
        cropVisualObject = new GameObject("CropVisual");
        cropVisualObject.transform.SetParent(transform);
        cropVisualObject.transform.localPosition = cropVisualOffset;

        cropRenderer = cropVisualObject.AddComponent<SpriteRenderer>();
        cropRenderer.sortingLayerName = cropSortingLayer;
        cropRenderer.sortingOrder = cropSortingOrder;
        cropVisualObject.SetActive(false);
    }

    // ============================================================
    // SEED & WATER
    // ============================================================
    public void TryPlant(CropData data)
    {
        if (!CanPlant || data == null) return;
        StartCoroutine(PlantRoutine(data));
    }

    private IEnumerator PlantRoutine(CropData data)
    {
        IsBusy = true;
        yield return RunProgress(data.plantDuration, new Color(0.3f, 1f, 0.3f, 1f));

        cropData = data;
        State = FarmPlotState.Seedling;
        HasBugEvent = false;
        lastRolledStage = -1;

        SetGrowthSprite(0);
        IsBusy = false;
    }

    public void TryWater()
    {
        if (!CanWater || cropData == null) return;
        StartCoroutine(WaterRoutine());
    }

    private IEnumerator WaterRoutine()
    {
        IsBusy = true;
        yield return RunProgress(cropData.waterDuration, new Color(0.25f, 0.65f, 1f, 1f));

        State = FarmPlotState.Growing;
        IsBusy = false;

        StartCoroutine(GrowthRoutine());
    }

    // ============================================================
    // GROWTH ROUTINE
    // ============================================================
    private IEnumerator GrowthRoutine()
    {
        if (cropData == null) yield break;

        IsBusy = true;
        float duration = cropData.growthDuration;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);

            UpdateGrowthVisual(progress);

            int currentStage = Mathf.FloorToInt(progress * 10f);
            currentStage = Mathf.Clamp(currentStage, 0, 9);

            // GIAI ĐOẠN 4 -> 8 (40% - 89%): ROLL SÂU BỌ
            if (currentStage >= 4 && currentStage <= 8)
            {
                if (currentStage != lastRolledStage && !HasBugEvent)
                {
                    lastRolledStage = currentStage;
                    RollForBugEvent();
                }
            }
            // GIAI ĐOẠN 9 (90%+): TỰ ĐỘNG XÓA BỌ NẾU CÒN
            else if (currentStage >= 9 && HasBugEvent)
            {
                ClearBugEvent();
            }

            yield return null;
        }

        if (cropData.growthSprites != null && cropData.growthSprites.Length > 0)
        {
            SetGrowthSprite(cropData.growthSprites.Length - 1);
        }

        State = FarmPlotState.Mature;
        IsBusy = false;
    }

    private void RollForBugEvent()
    {
        float roll = UnityEngine.Random.Range(0f, 100f);
        if (roll <= bugSpawnChance)
        {
            HasBugEvent = true;

            if (bugAlertIcon != null)
            {
                bugAlertIcon.SetActive(true);

                // LẤY ICON BỌ TỪ RHYTHM DATA NẠP VÀO SCRIPT BUGICONCLICK
                Sprite bugSprite = null;
                if (cropData != null && cropData.rhythmData != null && cropData.rhythmData.shortNoteIcons != null && cropData.rhythmData.shortNoteIcons.Length > 0)
                {
                    bugSprite = cropData.rhythmData.shortNoteIcons[0];
                }

                BugIconClick iconClick = bugAlertIcon.GetComponent<BugIconClick>();
                if (iconClick != null)
                {
                    iconClick.Setup(this, bugSprite);
                }
            }

            Debug.Log($"[FarmPlot] Sâu bọ xuất hiện ở stage {lastRolledStage}!");
        }
    }

    public void ClearBugEvent()
    {
        HasBugEvent = false;
        if (bugAlertIcon != null) bugAlertIcon.SetActive(false);
    }

    private void UpdateGrowthVisual(float progress)
    {
        if (cropData == null || cropData.growthSprites == null || cropData.growthSprites.Length == 0) return;

        int stageCount = cropData.growthSprites.Length;
        int stage = Mathf.FloorToInt(progress * stageCount);
        stage = Mathf.Clamp(stage, 0, stageCount - 1);

        SetGrowthSprite(stage);
    }

    private void SetGrowthSprite(int index)
    {
        if (cropRenderer == null || cropData == null || cropData.growthSprites == null || cropData.growthSprites.Length == 0) return;

        index = Mathf.Clamp(index, 0, cropData.growthSprites.Length - 1);
        cropRenderer.sprite = cropData.growthSprites[index];
        cropVisualObject.SetActive(true);
    }

    // ============================================================
    // HAND & HARVEST & STUBBLE
    // ============================================================
    public void TryUseHand()
    {
        if (!CanUseHand) return;

        if (State == FarmPlotState.Mature)
        {
            StartCoroutine(HarvestRoutine());
            return;
        }

        if (State == FarmPlotState.Stubble)
        {
            StartCoroutine(ClearStubbleRoutine());
        }
    }

    public void TryHarvest()
    {
        if (!CanHarvest) return;
        StartCoroutine(HarvestRoutine());
    }

    private IEnumerator HarvestRoutine()
    {
        if (cropData == null) yield break;

        IsBusy = true;
        yield return RunProgress(cropData.harvestDuration, new Color(1f, 0.85f, 0.2f, 1f));

        if (cropData is CropData specificCropData && specificCropData.resultingItemData != null)
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(
                    specificCropData.resultingItemData, 
                    specificCropData.harvestQuantity > 0 ? specificCropData.harvestQuantity : 1
                );
            }
        }

        State = FarmPlotState.Stubble;
        if (cropRenderer != null)
        {
            cropRenderer.sprite = cropData.stubbleSprite;
            cropVisualObject.SetActive(cropData.stubbleSprite != null);
        }

        IsBusy = false;
    }

    public void TryClearStubble()
    {
        if (!CanClearStubble) return;
        StartCoroutine(ClearStubbleRoutine());
    }

    private IEnumerator ClearStubbleRoutine()
    {
        if (cropData == null) yield break;

        IsBusy = true;
        yield return RunProgress(cropData.clearStubbleDuration, new Color(1f, 0.65f, 0.2f, 1f));

        cropData = null;
        State = FarmPlotState.Empty;
        if (cropVisualObject != null) cropVisualObject.SetActive(false);

        IsBusy = false;
    }

    private IEnumerator RunProgress(float duration, Color color, Action<float> onProgress = null)
    {
        if (duration <= 0f)
        {
            onProgress?.Invoke(1f);
            yield break;
        }

        if (progressCirclePrefab == null || progressCanvas == null || mainCamera == null)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                onProgress?.Invoke(Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            onProgress?.Invoke(1f);
            yield break;
        }

        ProgressCircleUI progressUI = Instantiate(progressCirclePrefab, progressCanvas);
        yield return progressUI.Play(transform.position, mainCamera, duration, color, onProgress);

        if (progressUI != null) Destroy(progressUI.gameObject);
    }
}