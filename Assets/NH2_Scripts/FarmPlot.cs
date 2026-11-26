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
    
    // LƯU TRỮ TIẾN ĐỘ THỜI GIAN THỰC
    public float CurrentProgress { get; private set; } = 0f;
    private bool hasRolledBug = false; // Khoá chốt để bọ đẻ 1 lần duy nhất

    // ============================================================
    // MINIGAME / SÂU BỌ EVENT
    // ============================================================
    [Header("== MINIGAME EVENT ==")]
    private GameObject bugAlertIcon;
    [Range(0f, 100f)] [SerializeField] private float bugSpawnChance = 100f; // Tỉ lệ xuất hiện bọ
    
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
        Vector3Int originCell, Camera camera, ProgressCircleUI progressPrefab,
        Transform canvas, Vector3 visualOffset, string sortingLayer,
        int sortingOrder, GameObject bugPrefab) 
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

        if (bugPrefab != null)
        {
            bugAlertIcon = Instantiate(bugPrefab, transform);
            bugAlertIcon.transform.localPosition = visualOffset + new Vector3(0, 0.8f, 0); 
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
        
        // Reset tiến độ cho cây mới
        CurrentProgress = 0f;
        HasBugEvent = false;
        hasRolledBug = false; 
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
        StartCoroutine(GrowthRoutine(0f)); // Bắt đầu tính thời gian lớn từ 0
    }

    // ============================================================
    // GROWTH ROUTINE
    // ============================================================
    // NỐI TIẾP THỜI GIAN CŨ THAY VÌ CHẠY LẠI TỪ 0
    private IEnumerator GrowthRoutine(float startProgress)
    {
        if (cropData == null) yield break;

        IsBusy = true;
        CurrentProgress = startProgress;
        float duration = cropData.growthDuration;
        float elapsed = CurrentProgress * duration; // Khôi phục thời gian đã trôi qua

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            CurrentProgress = Mathf.Clamp01(elapsed / duration);

            UpdateGrowthVisual(CurrentProgress);

            int currentStage = Mathf.FloorToInt(CurrentProgress * 10f);
            currentStage = Mathf.Clamp(currentStage, 0, 9);

            // TỈ LỆ RA BỌ (Chỉ được check 1 LẦN DUY NHẤT trong đời)
            if (currentStage >= 4 && currentStage <= 8)
            {
                if (!hasRolledBug)
                {
                    hasRolledBug = true; // Chốt cửa, không cho check lại nữa
                    RollForBugEvent();
                }
            }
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
                Sprite bugSprite = null;
                if (cropData != null && cropData.rhythmData != null && cropData.rhythmData.shortNoteIcons != null && cropData.rhythmData.shortNoteIcons.Length > 0)
                {
                    bugSprite = cropData.rhythmData.shortNoteIcons[0];
                }

                BugIconClick iconClick = bugAlertIcon.GetComponent<BugIconClick>();
                if (iconClick != null) iconClick.Setup(this, bugSprite);
            }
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
        if (State == FarmPlotState.Mature) StartCoroutine(HarvestRoutine());
        else if (State == FarmPlotState.Stubble) StartCoroutine(ClearStubbleRoutine());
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

        if (cropData is CropData specificCropData)
        {
            if (specificCropData.resultingItemData == null)
            {
                Debug.LogError(
                    $"{name}: Crop '{specificCropData.cropName}' không có Resulting Item Data; không thể thêm vật phẩm thu hoạch.",
                    this);
            }
            else if (InventoryManager.Instance == null)
            {
                Debug.LogError(
                    $"{name}: Không tìm thấy InventoryManager; không thể thêm '{specificCropData.resultingItemData.itemName}' vào inventory.",
                    this);
            }
            else
            {
                int quantity = specificCropData.harvestQuantity > 0
                    ? specificCropData.harvestQuantity
                    : 1;
                bool added = InventoryManager.Instance.AddItem(
                    specificCropData.resultingItemData,
                    quantity);
                if (added)
                {
                    // [LEVEL SYSTEM - ADDED - 26/11/2026]
                    // Cấp EXP duy nhất sau khi kho thực sự nhận sản phẩm thu hoạch.
                    LevelSystemSettings.Award(LevelExpActivity.CropHarvest);
                    Debug.Log(
                        $"{name}: Thu hoạch thành công: đã thêm {quantity} '{specificCropData.resultingItemData.itemName}' " +
                        $"(itemId: {specificCropData.resultingItemData.itemId}, type: {specificCropData.resultingItemData.itemType}) vào inventory.",
                        this);

                    string cropQuestId = string.IsNullOrWhiteSpace(specificCropData.cropName)
                        ? string.Empty
                        : specificCropData.cropName.Trim().ToLowerInvariant();
                    if (string.IsNullOrEmpty(cropQuestId))
                    {
                        Debug.LogError($"{name}: Crop '{specificCropData.name}' thiếu cropName để cập nhật nhiệm vụ thu hoạch.", this);
                    }
                    else
                    {
                        QuestEvent questEvent = FindFirstObjectByType<QuestEvent>(FindObjectsInactive.Include);
                        if (questEvent == null)
                        {
                            Debug.LogWarning($"{name}: Không tìm thấy QuestEvent; không thể cập nhật nhiệm vụ thu hoạch.", this);
                        }
                        else
                        {
                            questEvent.RegisterSuccessfulHarvest(cropQuestId, quantity);
                        }
                    }
                }
                else
                {
                    Debug.LogWarning(
                        $"{name}: InventoryManager không thêm được '{specificCropData.resultingItemData.itemName}' sau khi thu hoạch.",
                        this);
                }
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
        CurrentProgress = 0f;
        hasRolledBug = false;
        if (cropVisualObject != null) cropVisualObject.SetActive(false);
        IsBusy = false;
    }

    private IEnumerator RunProgress(float duration, Color color, Action<float> onProgress = null)
    {
        if (duration <= 0f) { onProgress?.Invoke(1f); yield break; }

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

    // ============================================================
    // PHỤC HỒI TRẠNG THÁI TỪ PLAYFAB & KÍCH HOẠT LẠI SỰ SỐNG
    // ============================================================
    public void ForceRestore(FarmPlotState savedState, CropData savedCrop, bool hasBug, float savedProgress)
    {
        State = savedState;
        cropData = savedCrop;
        HasBugEvent = hasBug;
        CurrentProgress = savedProgress; // Gán lại đúng % đã lưu
        IsBusy = false;

        if (State == FarmPlotState.Empty || cropData == null)
        {
            if (cropVisualObject != null) cropVisualObject.SetActive(false);
            if (bugAlertIcon != null) bugAlertIcon.SetActive(false);
            return;
        }

        // Nếu cây đã chạy qua mốc 40% (Stage 4), chốt khoá luôn để KHÔNG THỂ sinh bọ thêm lần nào nữa.
        if (CurrentProgress >= 0.4f)
        {
            hasRolledBug = true; 
        }
        else
        {
            hasRolledBug = false; 
        }

        // Khôi phục hình ảnh khớp với tiến độ
        if (State == FarmPlotState.Seedling) SetGrowthSprite(0);
        else if (State == FarmPlotState.Growing) UpdateGrowthVisual(CurrentProgress); 
        else if (State == FarmPlotState.Mature) SetGrowthSprite(cropData.growthSprites.Length - 1);
        else if (State == FarmPlotState.Stubble)
        {
            if (cropRenderer != null)
            {
                cropRenderer.sprite = cropData.stubbleSprite;
                cropVisualObject.SetActive(cropData.stubbleSprite != null);
            }
        }

        if (HasBugEvent && bugAlertIcon != null)
        {
            bugAlertIcon.SetActive(true);
            BugIconClick iconClick = bugAlertIcon.GetComponent<BugIconClick>();
            if (iconClick != null && cropData.rhythmData != null && cropData.rhythmData.shortNoteIcons.Length > 0)
            {
                iconClick.Setup(this, cropData.rhythmData.shortNoteIcons[0]);
            }
        }
        else if (bugAlertIcon != null)
        {
            bugAlertIcon.SetActive(false);
        }

        // CHỈ KHỞI ĐỘNG LẠI THỜI GIAN NẾU CÂY ĐANG LỚN (ĐÃ TƯỚI NƯỚC)
        if (State == FarmPlotState.Growing)
        {
            StartCoroutine(GrowthRoutine(CurrentProgress)); 
        }
    }
}