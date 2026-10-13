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

    public FarmPlotState State { get; private set; } =
        FarmPlotState.Empty;

    public Vector3Int OriginCell { get; private set; }

    public bool IsBusy { get; private set; }

    // ============================================================
    // AVAILABLE ACTIONS
    // ============================================================

    public bool CanPlant =>
        !IsBusy &&
        State == FarmPlotState.Empty;

    public bool CanWater =>
        !IsBusy &&
        State == FarmPlotState.Seedling;

    public bool CanHarvest =>
        !IsBusy &&
        State == FarmPlotState.Mature;

    public bool CanClearStubble =>
        !IsBusy &&
        State == FarmPlotState.Stubble;

    // HAND có thể làm 2 việc:
    // Mature  -> Harvest
    // Stubble -> Clear
    public bool CanUseHand =>
        !IsBusy &&
        (
            State == FarmPlotState.Mature ||
            State == FarmPlotState.Stubble
        );

    public bool CanRemoveWholePlot =>
        !IsBusy &&
        State == FarmPlotState.Empty;

    // ============================================================
    // CROP DATA
    // ============================================================

    private CropData cropData;

    // ============================================================
    // PROGRESS
    // ============================================================

    private ProgressCircleUI progressCirclePrefab;
    private Transform progressCanvas;
    private Camera mainCamera;

    // ============================================================
    // CROP VISUAL
    // ============================================================

    private GameObject cropVisualObject;
    private SpriteRenderer cropRenderer;

    private Vector3 cropVisualOffset;

    private string cropSortingLayer;
    private int cropSortingOrder;

    // ============================================================
    // INITIALIZE
    // ============================================================

    public void Initialize(
        Vector3Int originCell,
        Camera camera,
        ProgressCircleUI progressPrefab,
        Transform canvas,
        Vector3 visualOffset,
        string sortingLayer,
        int sortingOrder)
    {
        OriginCell =
            originCell;

        mainCamera =
            camera;

        progressCirclePrefab =
            progressPrefab;

        progressCanvas =
            canvas;

        cropVisualOffset =
            visualOffset;

        cropSortingLayer =
            sortingLayer;

        cropSortingOrder =
            sortingOrder;

        State =
            FarmPlotState.Empty;

        CreateCropVisual();
    }

    // ============================================================
    // CREATE CROP VISUAL
    // ============================================================

    private void CreateCropVisual()
    {
        cropVisualObject =
            new GameObject(
                "CropVisual"
            );

        cropVisualObject.transform.SetParent(
            transform
        );

        cropVisualObject.transform.localPosition =
            cropVisualOffset;

        cropRenderer =
            cropVisualObject.AddComponent<
                SpriteRenderer
            >();

        cropRenderer.sortingLayerName =
            cropSortingLayer;

        cropRenderer.sortingOrder =
            cropSortingOrder;

        cropVisualObject.SetActive(false);
    }

    // ============================================================
    // SEED
    // ============================================================

    public void TryPlant(
        CropData data)
    {
        if (!CanPlant)
        {
            Debug.Log(
                $"Không thể gieo. State = {State}"
            );

            return;
        }

        if (data == null)
        {
            Debug.LogWarning(
                "CropData chưa được gán."
            );

            return;
        }

        StartCoroutine(
            PlantRoutine(data)
        );
    }

    private IEnumerator PlantRoutine(
        CropData data)
    {
        IsBusy = true;

        Debug.Log(
            $"Bắt đầu gieo {data.cropName}."
        );

        yield return RunProgress(
            data.plantDuration,
            new Color(
                0.3f,
                1f,
                0.3f,
                1f
            )
        );

        cropData =
            data;

        State =
            FarmPlotState.Seedling;

        SetGrowthSprite(0);

        IsBusy = false;

        Debug.Log(
            $"Đã gieo {data.cropName}."
        );
    }

    // ============================================================
    // WATER
    // ============================================================

    public void TryWater()
    {
        if (!CanWater)
        {
            Debug.Log(
                $"Không thể tưới. State = {State}"
            );

            return;
        }

        if (cropData == null)
            return;

        StartCoroutine(
            WaterRoutine()
        );
    }

    private IEnumerator WaterRoutine()
    {
        IsBusy = true;

        Debug.Log(
            $"Bắt đầu tưới {cropData.cropName}."
        );

        yield return RunProgress(
            cropData.waterDuration,
            new Color(
                0.25f,
                0.65f,
                1f,
                1f
            )
        );

        // Tưới xong -> Growing
        State =
            FarmPlotState.Growing;

        IsBusy = false;

        Debug.Log(
            $"{cropData.cropName} bắt đầu sinh trưởng."
        );

        StartCoroutine(
            GrowthRoutine()
        );
    }

    // ============================================================
    // GROWTH
    // ============================================================

    private IEnumerator GrowthRoutine()
    {
        if (cropData == null)
            yield break;

        IsBusy = true;

        Debug.Log(
            $"{cropData.cropName} đang sinh trưởng."
        );

        yield return RunProgress(
            cropData.growthDuration,
            new Color(
                0.3f,
                1f,
                0.35f,
                1f
            ),
            UpdateGrowthVisual
        );

        // Đảm bảo sprite cuối cùng
        if (cropData.growthSprites != null &&
            cropData.growthSprites.Length > 0)
        {
            SetGrowthSprite(
                cropData.growthSprites.Length - 1
            );
        }

        // ========================================================
        // QUAN TRỌNG:
        // Growth chỉ chuyển sang Mature.
        // KHÔNG harvest.
        // ========================================================

        State =
            FarmPlotState.Mature;

        IsBusy = false;

        Debug.Log(
            $"{cropData.cropName} đã trưởng thành!"
        );

        Debug.Log(
            "Chọn Hand để thu hoạch."
        );
    }

    private void UpdateGrowthVisual(
        float progress)
    {
        if (cropData == null)
            return;

        if (cropData.growthSprites == null ||
            cropData.growthSprites.Length == 0)
        {
            return;
        }

        int stageCount =
            cropData.growthSprites.Length;

        int stage =
            Mathf.FloorToInt(
                progress * stageCount
            );

        stage =
            Mathf.Clamp(
                stage,
                0,
                stageCount - 1
            );

        SetGrowthSprite(stage);
    }

    private void SetGrowthSprite(
        int index)
    {
        if (cropRenderer == null)
            return;

        if (cropData == null)
            return;

        if (cropData.growthSprites == null ||
            cropData.growthSprites.Length == 0)
        {
            return;
        }

        index =
            Mathf.Clamp(
                index,
                0,
                cropData.growthSprites.Length - 1
            );

        cropRenderer.sprite =
            cropData.growthSprites[index];

        cropVisualObject.SetActive(true);
    }

    // ============================================================
    // HAND
    // ============================================================

    public void TryUseHand()
    {
        if (!CanUseHand)
        {
            Debug.Log(
                $"Không thể dùng Hand. State = {State}"
            );

            return;
        }

        // --------------------------------------------------------
        // CÂY ĐÃ CHÍN
        // Hand = Harvest
        // --------------------------------------------------------

        if (State == FarmPlotState.Mature)
        {
            Debug.Log(
                "Hand: Bắt đầu thu hoạch."
            );

            StartCoroutine(
                HarvestRoutine()
            );

            return;
        }

        // --------------------------------------------------------
        // GỐC RẠ
        // Hand = Clear Stubble
        // --------------------------------------------------------

        if (State == FarmPlotState.Stubble)
        {
            Debug.Log(
                "Hand: Bắt đầu dọn gốc."
            );

            StartCoroutine(
                ClearStubbleRoutine()
            );
        }
    }

    // ============================================================
    // HARVEST
    // ============================================================

    public void TryHarvest()
    {
        if (!CanHarvest)
        {
            Debug.Log(
                $"Không thể Harvest. State = {State}"
            );

            return;
        }

        StartCoroutine(
            HarvestRoutine()
        );
    }

    private IEnumerator HarvestRoutine()
    {
        if (cropData == null)
            yield break;

        IsBusy = true;

        Debug.Log(
            $"Đang thu hoạch {cropData.cropName}."
        );

        yield return RunProgress(
            cropData.harvestDuration,
            new Color(
                1f,
                0.85f,
                0.2f,
                1f
            )
        );

        // ========================================================
        // HARVEST HOÀN TẤT - TÍCH HỢP VÀO KHO (INVENTORY)
        // ========================================================
        if (cropData is CropData specificCropData && specificCropData.resultingItemData != null)
        {
            if (InventoryManager.Instance != null)
            {
                // Thêm vào kho, áp dụng đầy đủ cơ chế giới hạn trần maxStackSize và thông báo kho đầy
                bool addedSuccess = InventoryManager.Instance.AddItem(
                    specificCropData.resultingItemData, 
                    specificCropData.harvestQuantity > 0 ? specificCropData.harvestQuantity : 1
                );

                if (addedSuccess)
                {
                    Debug.Log($"[FarmPlot] Đã đưa {specificCropData.harvestQuantity} {specificCropData.resultingItemData.itemName} vào kho thành công!");
                }
                else
                {
                    Debug.LogWarning("[FarmPlot] Kho đã đầy hoặc đạt giới hạn tối đa, không thể nhận thêm nông sản!");
                    // Nếu bạn muốn dừng việc chuyển thành gốc rạ khi kho đầy, có thể xử lý hoàn tác ở đây.
                    // Nhưng hiện tại theo chuẩn game, cây vẫn thu hoạch xong, phần dư thừa sẽ bị từ chối hoặc giữ lại tùy ý bạn.
                }
            }
        }
        else
        {
            Debug.LogWarning("[FarmPlot] CropData chưa được gán resultingItemData để đồng bộ với Inventory!");
        }

        Debug.Log(
            $"Đã thu hoạch {cropData.cropName}."
        );

        // Chuyển thành gốc rạ
        State =
            FarmPlotState.Stubble;

        if (cropRenderer != null)
        {
            cropRenderer.sprite =
                cropData.stubbleSprite;

            cropVisualObject.SetActive(
                cropData.stubbleSprite != null
            );
        }

        IsBusy = false;

        Debug.Log(
            "Đã còn lại gốc rạ."
        );

        Debug.Log(
            "Chọn Hand lần nữa để dọn gốc."
        );
    }

    // ============================================================
    // CLEAR STUBBLE
    // ============================================================

    public void TryClearStubble()
    {
        if (!CanClearStubble)
        {
            Debug.Log(
                $"Không thể dọn gốc. State = {State}"
            );

            return;
        }

        StartCoroutine(
            ClearStubbleRoutine()
        );
    }

    private IEnumerator ClearStubbleRoutine()
    {
        if (cropData == null)
            yield break;

        IsBusy = true;

        Debug.Log(
            "Đang dọn gốc rạ."
        );

        yield return RunProgress(
            cropData.clearStubbleDuration,
            new Color(
                1f,
                0.65f,
                0.2f,
                1f
            )
        );

        // Xóa cây
        cropData = null;

        State =
            FarmPlotState.Empty;

        if (cropVisualObject != null)
        {
            cropVisualObject.SetActive(
                false
            );
        }

        IsBusy = false;

        Debug.Log(
            "Đã dọn gốc. Có thể trồng cây mới."
        );
    }

    // ============================================================
    // LOADING
    // ============================================================

    private IEnumerator RunProgress(
        float duration,
        Color color,
        Action<float> onProgress = null)
    {
        if (duration <= 0f)
        {
            onProgress?.Invoke(1f);
            yield break;
        }

        // Nếu chưa setup Progress UI
        // vẫn giữ thời gian chờ
        if (progressCirclePrefab == null ||
            progressCanvas == null ||
            mainCamera == null)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float progress =
                    Mathf.Clamp01(
                        elapsed / duration
                    );

                onProgress?.Invoke(
                    progress
                );

                yield return null;
            }

            onProgress?.Invoke(1f);

            yield break;
        }

        ProgressCircleUI progressUI =
            Instantiate(
                progressCirclePrefab,
                progressCanvas
            );

        yield return progressUI.Play(
            transform.position,
            mainCamera,
            duration,
            color,
            onProgress
        );

        if (progressUI != null)
        {
            Destroy(
                progressUI.gameObject
            );
        }
    }
}