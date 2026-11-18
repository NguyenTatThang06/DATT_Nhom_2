using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

public class Shop : MonoBehaviour
{
    public static FishingRodData EquippedRodData { get; private set; }
    public static ItemData EquippedRodItem { get; private set; }
    public static event Action<FishingRodData, ItemData> EquippedRodChanged;

    [Serializable]
    private class PurchaseOption
    {
        public Button button;
        public ItemData itemData;
        public FishingRodData rodData;
        public TMP_Text priceText;
        public TMP_Text stateText;
        public int purchasePrice;

        [NonSerialized] public UnityAction clickHandler;
        [NonSerialized] public UnityAction runtimeClickHandler;
        [NonSerialized] public Button runtimeButton;
        [NonSerialized] public TMP_Text runtimeStateText;
    }

    [SerializeField] private PurchaseOption[] purchaseOptions;
    [Header("Tool Shop")]
    [SerializeField] private RectTransform toolContent;
    [Header("Seed Shop")]
    [SerializeField] private RectTransform seedContent;
    [SerializeField] private ItemData[] seedItems;
    [SerializeField, Min(1)] private int minSeedListings = 3;
    [SerializeField, Min(1)] private int maxSeedListings = 6;
    [SerializeField, Min(1)] private int minSeedStock = 1;
    [SerializeField, Min(1)] private int maxSeedStock = 10;
    [SerializeField, Min(1f)] private float seedRefreshInterval = 180f;
    [SerializeField] private TMP_Text seedRefreshCountdownText;
    [SerializeField, Tooltip("UI area that receives horizontal drag input.")]
    private RectTransform swipeArea;
    [SerializeField, Tooltip("Parent RectTransform containing all panels as direct children.")]
    private RectTransform panelContainer;
    [SerializeField, Tooltip("Panels ordered from first to last, left to right.")]
    private RectTransform[] swipePanels;
    [SerializeField, Min(0f)] private float panelSnapDuration = 0.15f;

    private ItemData equippedItem;
    private EventTrigger swipeEventTrigger;
    private bool createdSwipeEventTrigger;
    private Vector2 pointerStartPosition;
    private Vector2 containerStartPosition;
    private Vector2 containerOriginPosition;
    private bool isDraggingPanels;
    private float[] panelOffsets;
    private Coroutine snapCoroutine;
    private Coroutine seedRefreshCoroutine;
    private int displayedSeedRefreshSeconds = -1;
    private double nextSeedRefreshTime;
    private bool seedShopInitialized;
    private List<ItemData> availableSeedItems;
    private ScrollRect seedScrollRect;
    private EventTrigger.Entry beginDragEntry;
    private EventTrigger.Entry dragEntry;
    private EventTrigger.Entry endDragEntry;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetEquippedRod()
    {
        EquippedRodData = null;
        EquippedRodItem = null;
        EquippedRodChanged = null;
    }

    private void Awake()
    {
        if (purchaseOptions == null || toolContent != null)
        {
            return;
        }

        foreach (PurchaseOption option in purchaseOptions)
        {
            if (option == null || option.button == null)
            {
                continue;
            }

            PurchaseOption currentOption = option;
            option.clickHandler = () => HandlePurchaseButton(currentOption);
            option.button.onClick.AddListener(option.clickHandler);
        }
    }

    private void Start()
    {
        InitializePanelSwipe();
        InitializeToolShop();
        InitializeSeedShop();

        if (InventoryManager.Instance == null)
        {
            Debug.LogError($"{name}: Không tìm thấy InventoryManager trong scene.", this);
            return;
        }

        if (purchaseOptions != null)
        {
            if (EquippedRodItem != null && HasItem(InventoryManager.Instance, EquippedRodItem))
            {
                equippedItem = EquippedRodItem;
            }

            foreach (PurchaseOption option in purchaseOptions)
            {
                if (option != null && GetItemData(option) != null &&
                    HasItem(InventoryManager.Instance, GetItemData(option)))
                {
                    ItemData itemData = GetItemData(option);
                    if (equippedItem == null)
                    {
                        equippedItem = itemData;
                    }

                    if (equippedItem == itemData)
                    {
                        SetEquippedRod(option.rodData, equippedItem);
                        break;
                    }
                }
            }
        }

        RefreshPurchaseOptions();
    }

    private void OnEnable()
    {
        if (seedShopInitialized && seedRefreshCoroutine == null)
        {
            seedRefreshCoroutine = StartCoroutine(SeedRefreshCountdown());
        }
    }

    private void OnDisable()
    {
        if (seedRefreshCoroutine != null)
        {
            StopCoroutine(seedRefreshCoroutine);
            seedRefreshCoroutine = null;
        }
    }

    private void InitializeSeedShop()
    {
        if (seedContent == null)
        {
            Debug.LogError($"{name}: Chưa gán Seed Content trong Inspector.", this);
            return;
        }

        List<ItemData> availableSeeds = new List<ItemData>();
        HashSet<string> itemIds = new HashSet<string>();
        if (seedItems != null)
        {
            foreach (ItemData item in seedItems)
            {
                if (item == null || item.itemType != ItemType.Seed)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(item.itemId))
                {
                    Debug.LogError($"{name}: Seed '{item.name}' chưa có itemId.", item);
                    continue;
                }

                if (!itemIds.Add(item.itemId))
                {
                    Debug.LogError($"{name}: itemId '{item.itemId}' bị trùng trong Seed Items.", item);
                    continue;
                }

                if (item.maxStackSize <= 0 || item.sellPrice <= 0)
                {
                    Debug.LogError(
                        $"{name}: Seed '{item.itemName}' cần maxStackSize và sellPrice lớn hơn 0.",
                        item);
                    continue;
                }

                availableSeeds.Add(item);
            }
        }

        if (availableSeeds.Count == 0)
        {
            Debug.LogError($"{name}: Không có ItemData hạt giống hợp lệ trong Seed Items.", this);
            return;
        }

        ScrollRect scrollRect = seedContent.GetComponentInParent<ScrollRect>(true);
        if (scrollRect == null)
        {
            Debug.LogError($"{name}: Seed Content phải nằm bên trong một ScrollRect.", seedContent);
            return;
        }

        ConfigureListingContent(seedContent);
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        VerticalLayoutGroup seedLayout = seedContent.GetComponent<VerticalLayoutGroup>();
        seedLayout.padding.top = 56;
        EnsureSeedRefreshCountdown(scrollRect);
        availableSeedItems = availableSeeds;
        seedScrollRect = scrollRect;
        PopulateSeedListings(availableSeeds, scrollRect);
        seedShopInitialized = true;
        nextSeedRefreshTime = Time.realtimeSinceStartupAsDouble + Mathf.Max(1f, seedRefreshInterval);
        seedRefreshCoroutine = StartCoroutine(SeedRefreshCountdown());
    }

    private void PopulateSeedListings(List<ItemData> availableSeeds, ScrollRect scrollRect)
    {
        for (int i = seedContent.childCount - 1; i >= 0; i--)
        {
            Transform child = seedContent.GetChild(i);
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        List<ItemData> availableListingSeeds = new List<ItemData>(availableSeeds);
        int minimumListings = Mathf.Clamp(minSeedListings, 1, availableListingSeeds.Count);
        int maximumListings = Mathf.Clamp(maxSeedListings, minimumListings, availableListingSeeds.Count);
        int listingCount = UnityEngine.Random.Range(minimumListings, maximumListings + 1);
        for (int i = 0; i < listingCount; i++)
        {
            int seedIndex = UnityEngine.Random.Range(0, availableListingSeeds.Count);
            ItemData item = availableListingSeeds[seedIndex];
            availableListingSeeds.RemoveAt(seedIndex);

            int maximumStock = Mathf.Min(
                Mathf.Min(maxSeedStock, item.maxStackSize),
                int.MaxValue / item.sellPrice);
            maximumStock = Mathf.Clamp(maximumStock, 1, int.MaxValue - 1);
            int minimumStock = Mathf.Clamp(minSeedStock, 1, maximumStock);
            int stock = UnityEngine.Random.Range(minimumStock, maximumStock + 1);
            CreateSeedListing(item, stock);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(seedContent);
        scrollRect.verticalNormalizedPosition = 1f;
    }

    private void EnsureSeedRefreshCountdown(ScrollRect scrollRect)
    {
        if (seedRefreshCountdownText == null)
        {
            seedRefreshCountdownText = CreateSeedText(
                "Seed Refresh Countdown",
                scrollRect.transform,
                string.Empty,
                24f,
                0f,
                FontStyles.Bold);
            seedRefreshCountdownText.alignment = TextAlignmentOptions.Right;
            seedRefreshCountdownText.color = new Color(0.16f, 0.2f, 0.14f, 1f);
            RectTransform countdownRect = seedRefreshCountdownText.rectTransform;
            countdownRect.anchorMin = new Vector2(1f, 1f);
            countdownRect.anchorMax = new Vector2(1f, 1f);
            countdownRect.pivot = new Vector2(1f, 1f);
            countdownRect.anchoredPosition = new Vector2(-16f, -8f);
            countdownRect.sizeDelta = new Vector2(280f, 40f);
        }

        seedRefreshCountdownText.raycastTarget = false;
        UpdateSeedRefreshCountdown(Mathf.Max(1f, seedRefreshInterval));
    }

    private IEnumerator SeedRefreshCountdown()
    {
        while (true)
        {
            double remainingTime = nextSeedRefreshTime - Time.realtimeSinceStartupAsDouble;
            if (remainingTime <= 0d)
            {
                PopulateSeedListings(availableSeedItems, seedScrollRect);
                nextSeedRefreshTime =
                    Time.realtimeSinceStartupAsDouble + Mathf.Max(1f, seedRefreshInterval);
                remainingTime = Mathf.Max(1f, seedRefreshInterval);
            }

            UpdateSeedRefreshCountdown((float)remainingTime);
            yield return new WaitForSecondsRealtime(Mathf.Min(1f, (float)remainingTime));
        }
    }

    private void UpdateSeedRefreshCountdown(float remainingTime)
    {
        if (seedRefreshCountdownText == null)
        {
            return;
        }

        int remainingSeconds = Mathf.Max(0, Mathf.CeilToInt(remainingTime));
        if (remainingSeconds == displayedSeedRefreshSeconds)
        {
            return;
        }

        displayedSeedRefreshSeconds = remainingSeconds;
        seedRefreshCountdownText.text =
            $"Làm mới sau {remainingSeconds / 60:00}:{remainingSeconds % 60:00}";
    }

    private void InitializeToolShop()
    {
        if (toolContent == null)
        {
            return;
        }

        if (purchaseOptions == null || purchaseOptions.Length == 0)
        {
            Debug.LogError($"{name}: Chưa thêm cần câu vào Purchase Options.", this);
            return;
        }

        ScrollRect scrollRect = toolContent.GetComponentInParent<ScrollRect>(true);
        if (scrollRect == null)
        {
            Debug.LogError($"{name}: Tool Content phải nằm bên trong một ScrollRect.", toolContent);
            return;
        }

        ConfigureListingContent(toolContent);
        scrollRect.horizontal = false;
        scrollRect.vertical = true;

        for (int i = toolContent.childCount - 1; i >= 0; i--)
        {
            Transform child = toolContent.GetChild(i);
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        HashSet<string> itemIds = new HashSet<string>();
        int listingCount = 0;
        foreach (PurchaseOption option in purchaseOptions)
        {
            if (option == null)
            {
                continue;
            }

            ItemData item = GetItemData(option);
            if (option.rodData == null || item == null)
            {
                Debug.LogError($"{name}: Mỗi Tool Purchase Option cần Item Data và Rod Data.", this);
                continue;
            }

            if (string.IsNullOrWhiteSpace(item.itemId))
            {
                Debug.LogError($"{name}: Cần câu '{item.itemName}' chưa có itemId.", item);
                continue;
            }

            if (!itemIds.Add(item.itemId))
            {
                Debug.LogError($"{name}: Cần câu '{item.itemName}' bị lặp trong Purchase Options.", item);
                continue;
            }

            if (option.rodData.ItemData != item)
            {
                Debug.LogError(
                    $"{name}: Rod Data của '{item.itemName}' phải trỏ đến cùng Item Data.",
                    option.rodData);
                continue;
            }

            if (!TryGetPurchasePrice(option, out int price))
            {
                Debug.LogError($"{name}: Chưa gán giá hợp lệ cho cần câu '{item.itemName}'.", item);
                continue;
            }

            CreateToolListing(option, item, price);
            listingCount++;
        }

        if (listingCount == 0)
        {
            Debug.LogError($"{name}: Không có cần câu hợp lệ để hiển thị trong ToolBuy.", this);
            return;
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(toolContent);
        scrollRect.verticalNormalizedPosition = 1f;
    }

    private void ConfigureListingContent(RectTransform content)
    {
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        GridLayoutGroup gridLayout = content.GetComponent<GridLayoutGroup>();
        if (gridLayout != null)
        {
            gridLayout.enabled = false;
        }

        HorizontalLayoutGroup horizontalLayout = content.GetComponent<HorizontalLayoutGroup>();
        if (horizontalLayout != null)
        {
            horizontalLayout.enabled = false;
        }

        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        if (layout == null)
        {
            layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        }

        layout.padding = new RectOffset(16, 16, 16, 16);
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        if (fitter == null)
        {
            fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        }

        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private void CreateToolListing(PurchaseOption option, ItemData item, int price)
    {
        GameObject row = CreateSeedUiObject($"{item.itemName} Listing", toolContent);
        Image background = row.AddComponent<Image>();
        background.color = new Color(0.91f, 0.96f, 0.86f, 1f);
        background.raycastTarget = false;

        LayoutElement rowLayout = row.AddComponent<LayoutElement>();
        rowLayout.minHeight = 160f;
        rowLayout.preferredHeight = 160f;
        rowLayout.flexibleWidth = 1f;

        HorizontalLayoutGroup rowGroup = row.AddComponent<HorizontalLayoutGroup>();
        rowGroup.padding = new RectOffset(12, 12, 10, 10);
        rowGroup.spacing = 12f;
        rowGroup.childAlignment = TextAnchor.MiddleLeft;
        rowGroup.childControlWidth = true;
        rowGroup.childControlHeight = true;
        rowGroup.childForceExpandWidth = false;
        rowGroup.childForceExpandHeight = false;

        Image icon = CreateSeedUiObject("Icon", row.transform).AddComponent<Image>();
        icon.sprite = option.rodData.Icon != null ? option.rodData.Icon : item.itemIcon;
        icon.preserveAspect = true;
        icon.color = Color.white;
        AddFixedLayout(icon.gameObject, 112f, 112f);

        GameObject details = CreateSeedUiObject("Details", row.transform);
        LayoutElement detailsLayout = details.AddComponent<LayoutElement>();
        detailsLayout.flexibleWidth = 1f;
        detailsLayout.preferredHeight = 100f;

        VerticalLayoutGroup detailsGroup = details.AddComponent<VerticalLayoutGroup>();
        detailsGroup.spacing = 8f;
        detailsGroup.childAlignment = TextAnchor.MiddleLeft;
        detailsGroup.childControlWidth = true;
        detailsGroup.childControlHeight = false;
        detailsGroup.childForceExpandWidth = true;
        detailsGroup.childForceExpandHeight = false;

        CreateSeedText("Name", details.transform, item.itemName, 25f, 36f, FontStyles.Bold);
        CreateSeedText(
            "Price",
            details.transform,
            $"Price: {price} coins",
            21f,
            30f,
            FontStyles.Normal);

        GameObject buyObject = CreateSeedUiObject("Buy Button", row.transform);
        Image buttonImage = buyObject.AddComponent<Image>();
        buttonImage.color = new Color(0.27f, 0.62f, 0.28f, 1f);
        Button buyButton = buyObject.AddComponent<Button>();
        buyButton.targetGraphic = buttonImage;
        AddFixedLayout(buyObject, 128f, 72f);

        TMP_Text stateText = CreateSeedText(
            "Label",
            buyObject.transform,
            "Buy",
            23f,
            0f,
            FontStyles.Bold);
        RectTransform labelRect = stateText.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        stateText.alignment = TextAlignmentOptions.Center;
        stateText.color = Color.white;

        option.runtimeButton = buyButton;
        option.runtimeStateText = stateText;
        option.runtimeClickHandler = () => HandlePurchaseButton(option);
        buyButton.onClick.AddListener(option.runtimeClickHandler);

    }

    private void CreateSeedListing(ItemData item, int stock)
    {
        int totalPrice = (int)((long)item.sellPrice * stock);
        GameObject row = CreateSeedUiObject($"{item.itemName} Listing", seedContent);
        Image background = row.AddComponent<Image>();
        background.color = new Color(0.91f, 0.96f, 0.86f, 1f);
        background.raycastTarget = false;

        LayoutElement rowLayout = row.AddComponent<LayoutElement>();
        rowLayout.minHeight = 160f;
        rowLayout.preferredHeight = 160f;
        rowLayout.flexibleWidth = 1f;

        HorizontalLayoutGroup rowGroup = row.AddComponent<HorizontalLayoutGroup>();
        rowGroup.padding = new RectOffset(12, 12, 10, 10);
        rowGroup.spacing = 12f;
        rowGroup.childAlignment = TextAnchor.MiddleLeft;
        rowGroup.childControlWidth = true;
        rowGroup.childControlHeight = true;
        rowGroup.childForceExpandWidth = false;
        rowGroup.childForceExpandHeight = false;

        Image icon = CreateSeedUiObject("Icon", row.transform).AddComponent<Image>();
        icon.sprite = item.itemIcon;
        icon.preserveAspect = true;
        icon.color = Color.white;
        AddFixedLayout(icon.gameObject, 112f, 112f);

        GameObject details = CreateSeedUiObject("Details", row.transform);
        LayoutElement detailsLayout = details.AddComponent<LayoutElement>();
        detailsLayout.flexibleWidth = 1f;
        detailsLayout.preferredHeight = 120f;

        VerticalLayoutGroup detailsGroup = details.AddComponent<VerticalLayoutGroup>();
        detailsGroup.spacing = 4f;
        detailsGroup.childAlignment = TextAnchor.MiddleLeft;
        detailsGroup.childControlWidth = true;
        detailsGroup.childControlHeight = false;
        detailsGroup.childForceExpandWidth = true;
        detailsGroup.childForceExpandHeight = false;

        CreateSeedText("Name", details.transform, item.itemName, 25f, 36f, FontStyles.Bold);
        TMP_Text stockText = CreateSeedText(
            "Stock",
            details.transform,
            $"Stock: {stock}",
            21f,
            30f,
            FontStyles.Normal);
        CreateSeedText("Price", details.transform, $"Price: {totalPrice} coins", 21f, 30f, FontStyles.Normal);

        GameObject buyObject = CreateSeedUiObject("Buy Button", row.transform);
        Image buttonImage = buyObject.AddComponent<Image>();
        buttonImage.color = new Color(0.27f, 0.62f, 0.28f, 1f);
        Button buyButton = buyObject.AddComponent<Button>();
        buyButton.targetGraphic = buttonImage;
        AddFixedLayout(buyObject, 128f, 72f);

        TMP_Text buttonText = CreateSeedText(
            "Label",
            buyObject.transform,
            "Buy",
            23f,
            0f,
            FontStyles.Bold);
        RectTransform labelRect = buttonText.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        buttonText.alignment = TextAlignmentOptions.Center;
        buttonText.color = Color.white;

        buyButton.onClick.AddListener(
            () => PurchaseSeed(item, stock, totalPrice, stockText, buttonText, buyButton));
    }

    private static GameObject CreateSeedUiObject(string objectName, Transform parent)
    {
        GameObject gameObject = new GameObject(objectName, typeof(RectTransform));
        gameObject.layer = parent.gameObject.layer;
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    private static void AddFixedLayout(GameObject gameObject, float width, float height)
    {
        LayoutElement layout = gameObject.AddComponent<LayoutElement>();
        layout.preferredWidth = width;
        layout.preferredHeight = height;
        layout.minWidth = width;
        layout.minHeight = height;
    }

    private TMP_Text CreateSeedText(
        string objectName,
        Transform parent,
        string text,
        float fontSize,
        float preferredHeight,
        FontStyles fontStyle)
    {
        TextMeshProUGUI label = CreateSeedUiObject(objectName, parent).AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = fontStyle;
        label.color = new Color(0.16f, 0.2f, 0.14f, 1f);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;

        if (preferredHeight > 0f)
        {
            LayoutElement layout = label.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = preferredHeight;
            layout.minHeight = preferredHeight;
        }

        return label;
    }

    private void PurchaseSeed(
        ItemData item,
        int amount,
        int totalPrice,
        TMP_Text stockText,
        TMP_Text buttonText,
        Button buyButton)
    {
        if (InventoryManager.Instance == null)
        {
            Debug.LogError($"{name}: Không tìm thấy InventoryManager trong scene.", this);
            return;
        }

        if (CoinManager.Instance == null)
        {
            Debug.LogError($"{name}: Không tìm thấy CoinManager trong scene.", this);
            return;
        }

        if (!CanAddFullAmount(InventoryManager.Instance, item, amount))
        {
            Debug.LogWarning($"{name}: Kho không đủ chỗ hoặc hạt giống đã đạt giới hạn stack.", this);
            return;
        }

        if (!CoinManager.Instance.TrySpendCoins(totalPrice))
        {
            Debug.LogWarning($"{name}: Không đủ tiền để mua '{item.itemName}'.", this);
            return;
        }

        if (!InventoryManager.Instance.AddItem(item, amount))
        {
            CoinManager.Instance.AddCoins(totalPrice);
            Debug.LogWarning($"{name}: Không thể thêm '{item.itemName}' vào kho; đã hoàn lại tiền.", this);
            return;
        }

        stockText.text = "Stock: 0";
        buttonText.text = "Sold out";
        buyButton.interactable = false;
    }

    private static bool CanAddFullAmount(InventoryManager inventory, ItemData item, int amount)
    {
        if (item == null || string.IsNullOrWhiteSpace(item.itemId) || amount <= 0 || item.maxStackSize <= 0)
        {
            return false;
        }

        long currentAmount = 0;
        bool alreadyOwned = false;
        foreach (InventorySlot slot in inventory.slots)
        {
            if (slot == null || slot.IsEmpty || slot.itemData.itemId != item.itemId)
            {
                continue;
            }

            alreadyOwned = true;
            currentAmount += slot.quantity;
        }

        if (currentAmount + amount > item.maxStackSize)
        {
            return false;
        }

        return alreadyOwned || inventory.slots.Exists(slot => slot != null && slot.IsEmpty);
    }

    private void InitializePanelSwipe()
    {
        bool swipeIsUnconfigured = swipeArea == null && panelContainer == null &&
                                   (swipePanels == null || swipePanels.Length == 0);
        if (swipeIsUnconfigured)
        {
            return;
        }

        if (swipeArea == null || panelContainer == null || swipePanels == null || swipePanels.Length == 0)
        {
            Debug.LogError(
                $"{name}: Cần gán Swipe Area, Panel Container và ít nhất một panel trong Inspector.",
                this);
            return;
        }

        if (!(panelContainer.parent is RectTransform))
        {
            Debug.LogError($"{name}: Panel Container phải nằm dưới một RectTransform.", this);
            return;
        }

        for (int i = 0; i < swipePanels.Length; i++)
        {
            if (swipePanels[i] == null || swipePanels[i].parent != panelContainer)
            {
                Debug.LogError(
                    $"{name}: Panel ở ô {i} chưa được gán hoặc không phải con trực tiếp của Panel Container.",
                    this);
                return;
            }
        }

        containerOriginPosition = panelContainer.anchoredPosition;
        panelOffsets = new float[swipePanels.Length];
        float firstPanelPositionX = swipePanels[0].localPosition.x;
        for (int i = 0; i < swipePanels.Length; i++)
        {
            panelOffsets[i] = swipePanels[i].localPosition.x - firstPanelPositionX;
            if (i > 0 && panelOffsets[i] <= panelOffsets[i - 1])
            {
                Debug.LogError(
                    $"{name}: Swipe Panels phải được gán theo thứ tự từ trái sang phải và có vị trí X tăng dần.",
                    this);
                panelOffsets = null;
                return;
            }
        }

        swipeEventTrigger = swipeArea.GetComponent<EventTrigger>();
        if (swipeEventTrigger == null)
        {
            swipeEventTrigger = swipeArea.gameObject.AddComponent<EventTrigger>();
            createdSwipeEventTrigger = true;
        }

        beginDragEntry = AddSwipeEvent(EventTriggerType.BeginDrag, OnSwipeBeginDrag);
        dragEntry = AddSwipeEvent(EventTriggerType.Drag, OnSwipeDrag);
        endDragEntry = AddSwipeEvent(EventTriggerType.EndDrag, OnSwipeEndDrag);
    }

    private EventTrigger.Entry AddSwipeEvent(
        EventTriggerType eventType,
        UnityAction<BaseEventData> callback)
    {
        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = eventType };
        entry.callback.AddListener(callback);

        if (swipeEventTrigger.triggers == null)
        {
            swipeEventTrigger.triggers = new System.Collections.Generic.List<EventTrigger.Entry>();
        }

        swipeEventTrigger.triggers.Add(entry);
        return entry;
    }

    private void OnSwipeBeginDrag(BaseEventData eventData)
    {
        isDraggingPanels = false;
        PointerEventData pointerEvent = eventData as PointerEventData;
        if (pointerEvent == null ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                panelContainer.parent as RectTransform,
                pointerEvent.position,
                pointerEvent.pressEventCamera,
                out pointerStartPosition))
        {
            return;
        }

        if (snapCoroutine != null)
        {
            StopCoroutine(snapCoroutine);
            snapCoroutine = null;
        }

        containerStartPosition = panelContainer.anchoredPosition;
        isDraggingPanels = true;
    }

    private void OnSwipeDrag(BaseEventData eventData)
    {
        if (!isDraggingPanels)
        {
            return;
        }

        PointerEventData pointerEvent = eventData as PointerEventData;
        if (pointerEvent == null ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                panelContainer.parent as RectTransform,
                pointerEvent.position,
                pointerEvent.pressEventCamera,
                out Vector2 currentPointerPosition))
        {
            return;
        }

        float dragDelta = currentPointerPosition.x - pointerStartPosition.x;
        float minimumX = containerOriginPosition.x - panelOffsets[panelOffsets.Length - 1];
        float maximumX = containerOriginPosition.x;
        Vector2 position = panelContainer.anchoredPosition;
        position.x = Mathf.Clamp(containerStartPosition.x + dragDelta, minimumX, maximumX);
        panelContainer.anchoredPosition = position;
    }

    private void OnSwipeEndDrag(BaseEventData eventData)
    {
        if (!isDraggingPanels)
        {
            return;
        }

        isDraggingPanels = false;
        float currentOffset = containerOriginPosition.x - panelContainer.anchoredPosition.x;
        int targetPanel = 0;
        float closestDistance = Mathf.Abs(currentOffset - panelOffsets[0]);
        for (int i = 1; i < panelOffsets.Length; i++)
        {
            float distance = Mathf.Abs(currentOffset - panelOffsets[i]);
            if (distance < closestDistance)
            {
                targetPanel = i;
                closestDistance = distance;
            }
        }

        float targetX = containerOriginPosition.x - panelOffsets[targetPanel];

        if (snapCoroutine != null)
        {
            StopCoroutine(snapCoroutine);
        }

        snapCoroutine = StartCoroutine(SnapToPanel(targetX));
    }

    private IEnumerator SnapToPanel(float targetX)
    {
        Vector2 startPosition = panelContainer.anchoredPosition;
        if (panelSnapDuration <= 0f)
        {
            panelContainer.anchoredPosition = new Vector2(targetX, startPosition.y);
            snapCoroutine = null;
            yield break;
        }

        float elapsedTime = 0f;
        while (elapsedTime < panelSnapDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsedTime / panelSnapDuration);
            float easedProgress = progress * progress * (3f - 2f * progress);
            panelContainer.anchoredPosition = Vector2.Lerp(
                startPosition,
                new Vector2(targetX, startPosition.y),
                easedProgress);
            yield return null;
        }

        panelContainer.anchoredPosition = new Vector2(targetX, startPosition.y);
        snapCoroutine = null;
    }

    private void HandlePurchaseButton(PurchaseOption option)
    {
        ItemData itemData = GetItemData(option);
        if (itemData == null)
        {
            Debug.LogError($"{name}: Chưa gán Rod Data hoặc Item Data cho một nút mua.", this);
            return;
        }

        TMP_Text stateText = option.runtimeStateText != null ? option.runtimeStateText : option.stateText;
        if (stateText == null)
        {
            Debug.LogError($"{name}: Chưa gán State Text cho item '{itemData.itemName}'.", this);
            return;
        }

        if (InventoryManager.Instance == null)
        {
            Debug.LogError($"{name}: Không tìm thấy InventoryManager trong scene.", this);
            return;
        }

        if (HasItem(InventoryManager.Instance, itemData))
        {
            equippedItem = equippedItem == itemData ? null : itemData;
            SetEquippedRod(equippedItem == null ? null : option.rodData, equippedItem);
            RefreshPurchaseOptions();
            return;
        }

        if (!TryGetPurchasePrice(option, out int price))
        {
            Debug.LogError($"{name}: Giá của '{itemData.itemName}' không hợp lệ.", this);
            return;
        }

        if (CoinManager.Instance == null)
        {
            Debug.LogError($"{name}: Không tìm thấy CoinManager trong scene.", this);
            return;
        }

        if (!CoinManager.Instance.TrySpendCoins(price))
        {
            Debug.LogWarning($"{name}: Không đủ tiền để mua '{itemData.itemName}'.", this);
            return;
        }

        if (!InventoryManager.Instance.AddItem(itemData, 1))
        {
            CoinManager.Instance.AddCoins(price);
            Debug.LogWarning($"{name}: Không thể thêm '{itemData.itemName}' vào kho; đã hoàn lại tiền.", this);
            return;
        }

        equippedItem = itemData;
        SetEquippedRod(option.rodData, itemData);
        RefreshPurchaseOptions();
    }

    private bool TryGetPurchasePrice(PurchaseOption option, out int price)
    {
        price = 0;
        if (option == null)
        {
            return false;
        }

        if (option.purchasePrice > 0)
        {
            price = option.purchasePrice;
            return true;
        }

        return TryGetPrice(option.priceText, out price);
    }

    private bool TryGetPrice(TMP_Text priceText, out int price)
    {
        price = 0;
        if (priceText == null)
        {
            return false;
        }

        StringBuilder digits = new StringBuilder();
        foreach (char character in priceText.text)
        {
            if (character >= '0' && character <= '9')
            {
                digits.Append(character);
            }
        }

        return int.TryParse(digits.ToString(), out price) && price > 0;
    }

    private void RefreshPurchaseOptions()
    {
        if (purchaseOptions == null || InventoryManager.Instance == null)
        {
            return;
        }

        foreach (PurchaseOption option in purchaseOptions)
        {
            TMP_Text stateText = option != null && option.runtimeStateText != null
                ? option.runtimeStateText
                : option != null ? option.stateText : null;
            if (option == null || GetItemData(option) == null || stateText == null)
            {
                continue;
            }

            ItemData itemData = GetItemData(option);
            bool isOwned = HasItem(InventoryManager.Instance, itemData);
            if (!isOwned)
            {
                stateText.text = "Buy";
                continue;
            }

            stateText.text = equippedItem == itemData ? "Unuse" : "Use";
        }
    }

    private static ItemData GetItemData(PurchaseOption option)
    {
        return option.rodData != null ? option.rodData.ItemData : option.itemData;
    }

    private static void SetEquippedRod(FishingRodData rodData, ItemData itemData)
    {
        if (rodData != null && itemData != null &&
            rodData.ItemData != itemData &&
            (rodData.ItemData == null || string.IsNullOrEmpty(itemData.itemId) ||
             rodData.ItemData.itemId != itemData.itemId))
        {
            Debug.LogError(
                $"FishingRodData '{rodData.name}' không liên kết với ItemData '{itemData.itemName}'.",
                rodData);
            rodData = null;
        }

        EquippedRodData = rodData;
        EquippedRodItem = itemData;

        if (itemData != null && rodData == null)
        {
            Debug.LogWarning(
                $"Cần câu '{itemData.itemName}' đã được chọn nhưng chưa gán FishingRodData vào ô Rod Data trong Shop.",
                itemData);
        }

        EquippedRodChanged?.Invoke(EquippedRodData, EquippedRodItem);
    }

    private static bool HasItem(InventoryManager inventory, ItemData item)
    {
        foreach (InventorySlot slot in inventory.slots)
        {
            if (!slot.IsEmpty &&
                (slot.itemData == item ||
                 (!string.IsNullOrEmpty(item.itemId) && slot.itemData.itemId == item.itemId)))
            {
                return true;
            }
        }

        return false;
    }

    private void OnDestroy()
    {
        if (snapCoroutine != null)
        {
            StopCoroutine(snapCoroutine);
        }

        RemoveSwipeEvent(beginDragEntry, OnSwipeBeginDrag);
        RemoveSwipeEvent(dragEntry, OnSwipeDrag);
        RemoveSwipeEvent(endDragEntry, OnSwipeEndDrag);

        if (createdSwipeEventTrigger && swipeEventTrigger != null)
        {
            Destroy(swipeEventTrigger);
        }

        if (purchaseOptions != null)
        {
            foreach (PurchaseOption option in purchaseOptions)
            {
                if (option != null && option.button != null && option.clickHandler != null)
                {
                    option.button.onClick.RemoveListener(option.clickHandler);
                }

                if (option != null && option.runtimeButton != null && option.runtimeClickHandler != null)
                {
                    option.runtimeButton.onClick.RemoveListener(option.runtimeClickHandler);
                }
            }
        }
    }

    private static void RemoveSwipeEvent(
        EventTrigger.Entry entry,
        UnityAction<BaseEventData> callback)
    {
        if (entry != null)
        {
            entry.callback.RemoveListener(callback);
        }
    }
}
