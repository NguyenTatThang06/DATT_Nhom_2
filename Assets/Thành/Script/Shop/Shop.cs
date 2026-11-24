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

    [Serializable]
    private class ListingTemplate
    {
        [Tooltip("Khung Item mẫu; các UI khác cần nằm bên trong khung này.")]
        public GameObject root;
        [Tooltip("UI Image để hiển thị icon Item.")]
        public Image icon;
        [Tooltip("TMP Text để hiển thị tên Item.")]
        public TMP_Text itemNameText;
        [Tooltip("TMP Text để hiển thị giá Item.")]
        public TMP_Text priceText;
        [Tooltip("TMP Text để hiển thị số lượng; bắt buộc với hạt giống.")]
        public TMP_Text quantityText;
        [Tooltip("Button mua Item.")]
        public Button buyButton;
        [Tooltip("TMP Text nằm trên Button mua.")]
        public TMP_Text buttonText;

        public bool IsConfigured(bool requireQuantity)
        {
            return root != null &&
                   IsWithinRoot(icon, root) &&
                   IsWithinRoot(itemNameText, root) &&
                   IsWithinRoot(priceText, root) &&
                   IsWithinRoot(buyButton, root) &&
                   IsWithinRoot(buttonText, root) &&
                   (!requireQuantity || IsWithinRoot(quantityText, root));
        }

        public Transform GetListingRoot(Transform content)
        {
            Transform listingRoot = icon.transform;
            Component[] components =
            {
                itemNameText,
                priceText,
                quantityText,
                buyButton,
                buttonText
            };

            foreach (Component component in components)
            {
                if (component == null)
                {
                    continue;
                }

                while (listingRoot != null &&
                       component.transform != listingRoot &&
                       !component.transform.IsChildOf(listingRoot))
                {
                    listingRoot = listingRoot.parent;
                }
            }

            while (listingRoot.parent != null &&
                   (listingRoot.parent == root.transform ||
                    listingRoot.parent.IsChildOf(root.transform)) &&
                   content != listingRoot.parent &&
                   !content.IsChildOf(listingRoot.parent))
            {
                listingRoot = listingRoot.parent;
            }

            return listingRoot;
        }

        private static bool IsWithinRoot(Component component, GameObject templateRoot)
        {
            return component != null &&
                   (component.transform == templateRoot.transform ||
                    component.transform.IsChildOf(templateRoot.transform));
        }
    }

    private class ListingView
    {
        public GameObject root;
        public Image icon;
        public TMP_Text itemNameText;
        public TMP_Text priceText;
        public TMP_Text quantityText;
        public Button buyButton;
        public TMP_Text buttonText;
    }

    [SerializeField] private PurchaseOption[] purchaseOptions;
    [Header("Tool Shop")]
    [SerializeField] private RectTransform toolContent;
    [Header("Tool Listing UI")]
    [Tooltip("Kéo UI mẫu cần câu vào đây và gán các thành phần bên trong.")]
    [SerializeField] private ListingTemplate toolListingTemplate;
    [Header("Seed Shop")]
    [SerializeField] private RectTransform seedContent;
    [SerializeField] private ItemData[] seedItems;
    [Header("Seed Listing UI")]
    [Tooltip("Kéo UI mẫu hạt giống vào đây và gán các thành phần bên trong.")]
    [SerializeField] private ListingTemplate seedListingTemplate;
    [Header("Sell Shop")]
    [SerializeField] private RectTransform sellContent;
    [Tooltip("Danh sách ItemData Harvest có thể bán; chỉ hiện item đang có trong inventory.")]
    [SerializeField] private ItemData[] sellItems;
    [Header("Sell Listing UI")]
    [Tooltip("Kéo UI mẫu item bán vào đây và gán các thành phần bên trong.")]
    [SerializeField] private ListingTemplate sellListingTemplate;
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
    private bool sellShopInitialized;
    private bool loggedEmptySellInventory;
    private List<ItemData> availableSeedItems;
    private readonly Dictionary<string, ItemData> sellItemsById = new Dictionary<string, ItemData>();
    private readonly HashSet<string> warnedSellItems = new HashSet<string>();
    private readonly List<GameObject> runtimeSeedListings = new List<GameObject>();
    private readonly List<GameObject> runtimeToolListings = new List<GameObject>();
    private readonly List<GameObject> runtimeSellListings = new List<GameObject>();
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
        Debug.Log($"{name}: Shop.Start đang chạy.", this);
        InitializePanelSwipe();
        InitializeToolShop();
        InitializeSeedShop();

        if (InventoryManager.Instance == null)
        {
            Debug.LogError(
                $"{name}: Shop.Start đã chạy nhưng không tìm thấy InventoryManager trong scene.",
                this);
            return;
        }

        Debug.Log(
            $"{name}: Bắt đầu khởi tạo Sell Shop. sellContent={(sellContent != null ? sellContent.name : "NULL")}, " +
            $"sellItems={(sellItems == null ? "NULL" : sellItems.Length.ToString())}.",
            this);
        InventoryManager.Instance.OnInventoryChanged += RefreshSellListings;
        InitializeSellShop();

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

        if (!TryGetListingTemplateRoot(
                seedListingTemplate,
                seedContent,
                true,
                out Transform seedTemplateRoot))
        {
            return;
        }

        seedTemplateRoot.gameObject.SetActive(false);
        EnsureListingLayout(seedContent);
        EnsureSeedRefreshCountdown(scrollRect);
        availableSeedItems = availableSeeds;
        seedScrollRect = scrollRect;
        PopulateSeedListings(availableSeeds, scrollRect);
        seedShopInitialized = true;
        nextSeedRefreshTime = Time.realtimeSinceStartupAsDouble + Mathf.Max(1f, seedRefreshInterval);
        seedRefreshCoroutine = StartCoroutine(SeedRefreshCountdown());
    }

    private void InitializeSellShop()
    {
        if (sellContent == null)
        {
            Debug.LogError(
                $"{name}: Không thể khởi tạo Sell Shop vì chưa gán Sell Content trong Inspector.",
                this);
            return;
        }

        if (InventoryManager.Instance == null)
        {
            Debug.LogError($"{name}: Không tìm thấy InventoryManager khi khởi tạo Sell Shop.", this);
            return;
        }

        if (sellItems == null || sellItems.Length == 0)
        {
            Debug.LogError(
                $"{name}: Chưa gán item nào vào Sell Items. Hãy thêm các ItemData Harvest vào Inspector.",
                this);
            return;
        }

        sellItemsById.Clear();
        warnedSellItems.Clear();
        foreach (ItemData item in sellItems)
        {
            if (item == null)
            {
                Debug.LogError($"{name}: Sell Items có phần tử rỗng (None).", this);
                continue;
            }

            if (item.itemType != ItemType.Harvest)
            {
                Debug.LogError(
                    $"{name}: Sell Items chỉ nhận item type Harvest; '{item.itemName}' hiện là {item.itemType}.",
                    item);
                continue;
            }

            if (string.IsNullOrWhiteSpace(item.itemId) || item.sellPrice <= 0)
            {
                Debug.LogError(
                    $"{name}: Harvest '{item.itemName}' thiếu itemId hoặc sellPrice phải lớn hơn 0.",
                    item);
                continue;
            }

            if (sellItemsById.ContainsKey(item.itemId))
            {
                Debug.LogWarning(
                    $"{name}: Sell Items có itemId '{item.itemId}' bị trùng; chỉ dùng '{sellItemsById[item.itemId].name}'.",
                    item);
                continue;
            }

            sellItemsById.Add(item.itemId, item);
        }

        if (sellItemsById.Count == 0)
        {
            Debug.LogError($"{name}: Không có ItemData Harvest hợp lệ trong Sell Items.", this);
            return;
        }

        if (sellContent.GetComponentInParent<ScrollRect>(true) == null)
        {
            Debug.LogError($"{name}: Sell Content phải nằm bên trong một ScrollRect.", sellContent);
            return;
        }

        if (!TryGetListingTemplateRoot(
                sellListingTemplate,
                sellContent,
                true,
                out Transform sellTemplateRoot,
                "Sell"))
        {
            return;
        }

        EnsureListingLayout(sellContent);
        sellTemplateRoot.gameObject.SetActive(false);
        sellShopInitialized = true;
        Debug.Log(
            $"{name}: Sell Shop khởi tạo thành công với {sellItemsById.Count} ItemData Harvest.",
            this);
        RefreshSellListings();
    }

    private void RefreshSellListings()
    {
        if (!sellShopInitialized || sellContent == null || InventoryManager.Instance == null)
        {
            return;
        }

        if (runtimeSellListings.Count > 0)
        {
            Debug.Log(
                $"{name}: Đang dọn {runtimeSellListings.Count} sell listing cũ trước khi refresh.",
                this);
        }

        DestroyListings(runtimeSellListings);

        Dictionary<string, long> quantitiesById = new Dictionary<string, long>();
        List<string> inventoryHarvestIds = new List<string>();
        List<string> otherInventoryItems = new List<string>();
        int occupiedInventorySlotCount = 0;
        int inventoryHarvestCount = 0;
        foreach (InventorySlot slot in InventoryManager.Instance.slots)
        {
            if (slot == null || slot.IsEmpty)
            {
                continue;
            }

            occupiedInventorySlotCount++;
            ItemData item = slot.itemData;
            if (item.itemType != ItemType.Harvest)
            {
                otherInventoryItems.Add(
                    $"{item.itemName} (type: {item.itemType}, itemId: {item.itemId}, quantity: {slot.quantity})");
                continue;
            }

            inventoryHarvestCount++;
            if (string.IsNullOrWhiteSpace(item.itemId))
            {
                WarnSellItemOnce(
                    $"Harvest '{item.itemName}' đang có trong inventory nhưng chưa có itemId.",
                    item);
                continue;
            }

            if (!inventoryHarvestIds.Contains(item.itemId))
            {
                inventoryHarvestIds.Add(item.itemId);
            }

            if (!sellItemsById.ContainsKey(item.itemId))
            {
                WarnSellItemOnce(
                    $"Harvest '{item.itemName}' (itemId: {item.itemId}) đang có trong kho nhưng chưa được thêm vào Sell Items.",
                    item);
                continue;
            }

            if (!quantitiesById.ContainsKey(item.itemId))
            {
                quantitiesById.Add(item.itemId, 0);
            }

            quantitiesById[item.itemId] += slot.quantity;
        }

        int listingCount = 0;
        foreach (KeyValuePair<string, long> itemQuantity in quantitiesById)
        {
            ItemData item = sellItemsById[itemQuantity.Key];
            long quantity = itemQuantity.Value;
            int sellPrice = item.sellPrice;
            if (quantity > int.MaxValue || quantity * sellPrice > int.MaxValue)
            {
                Debug.LogError(
                    $"{name}: Không thể hiển thị giá bán của '{item.itemName}' vì vượt giới hạn số nguyên.",
                    item);
                continue;
            }

            if (CreateSellListing(item, (int)quantity, (int)(quantity * sellPrice)))
            {
                listingCount++;
            }
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(sellContent);
        ScrollRect scrollRect = sellContent.GetComponentInParent<ScrollRect>(true);
        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 1f;
        }

        if (listingCount == 0 && inventoryHarvestCount == 0)
        {
            if (occupiedInventorySlotCount == 0)
            {
                if (!loggedEmptySellInventory)
                {
                    Debug.Log(
                        $"{name}: Sell Shop đang chạy nhưng inventory hiện trống. " +
                        "Danh sách sẽ được cập nhật khi có item Harvest.",
                        this);
                    loggedEmptySellInventory = true;
                }
            }
            else
            {
                Debug.LogWarning(
                    $"{name}: Inventory có {occupiedInventorySlotCount} slot nhưng không có item type Harvest. " +
                    $"Các item hiện có: {string.Join("; ", otherInventoryItems)}. " +
                    "Sell chỉ hiển thị ItemData có itemType = Harvest.",
                    this);
                loggedEmptySellInventory = true;
            }
        }
        else if (listingCount == 0)
        {
            string harvestIds = inventoryHarvestIds.Count == 0
                ? "không có Harvest nào"
                : string.Join(", ", inventoryHarvestIds);
            Debug.LogWarning(
                $"{name}: Đã chạy RefreshSellListings nhưng không tạo được listing. " +
                $"Số slot Harvest trong kho: {inventoryHarvestCount}; " +
                $"Harvest itemId trong kho: {harvestIds}; " +
                $"Sell Items hợp lệ: {sellItemsById.Count}.",
                this);
        }
        else
        {
            loggedEmptySellInventory = false;
            Debug.Log(
                $"{name}: RefreshSellListings đã tạo {listingCount} listing từ {inventoryHarvestCount} slot Harvest trong kho.",
                this);
        }
    }

    private bool CreateSellListing(ItemData item, int quantity, int totalPrice)
    {
        if (!TryCreateListing(
                sellListingTemplate,
                sellContent,
                true,
                out ListingView listing,
                "Sell"))
        {
            return false;
        }

        listing.root.name = $"{item.itemName} Sell Listing";
        listing.icon.sprite = item.itemIcon;
        listing.itemNameText.text = item.itemName;
        listing.priceText.text = $"Sell: {totalPrice} coins";
        listing.quantityText.text = $"Quantity: {quantity}";
        listing.buttonText.text = "Sell";
        listing.buyButton.interactable = true;
        listing.buyButton.onClick.AddListener(() => SellHarvestItem(item));

        runtimeSellListings.Add(listing.root);
        listing.root.SetActive(true);
        Debug.Log(
            $"{name}: Đã Instantiate '{listing.root.name}' (InstanceID: {listing.root.GetInstanceID()}) " +
            $"dưới '{GetHierarchyPath(listing.root.transform.parent)}'; " +
            $"activeSelf={listing.root.activeSelf}, activeInHierarchy={listing.root.activeInHierarchy}.",
            listing.root);
        return true;
    }

    private static string GetHierarchyPath(Transform target)
    {
        if (target == null)
        {
            return "<no parent>";
        }

        StringBuilder path = new StringBuilder(target.name);
        while (target.parent != null)
        {
            target = target.parent;
            path.Insert(0, target.name + "/");
        }

        return path.ToString();
    }

    private void WarnSellItemOnce(string message, UnityEngine.Object context)
    {
        if (warnedSellItems.Add(message))
        {
            Debug.LogWarning($"{name}: {message}", context);
        }
    }

    private void SellHarvestItem(ItemData item)
    {
        if (item == null || item.itemType != ItemType.Harvest || string.IsNullOrWhiteSpace(item.itemId))
        {
            Debug.LogError($"{name}: Không thể bán Harvest không hợp lệ.", this);
            return;
        }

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

        long quantity = 0;
        foreach (InventorySlot slot in InventoryManager.Instance.slots)
        {
            if (slot != null && !slot.IsEmpty && slot.itemData.itemId == item.itemId &&
                slot.itemData.itemType == ItemType.Harvest)
            {
                quantity += slot.quantity;
            }
        }

        if (quantity <= 0 || quantity > int.MaxValue || item.sellPrice <= 0 ||
            quantity > int.MaxValue / item.sellPrice)
        {
            Debug.LogWarning($"{name}: Không còn số lượng hợp lệ để bán '{item.itemName}'.", item);
            RefreshSellListings();
            return;
        }

        int totalPrice = (int)(quantity * item.sellPrice);
        if (!InventoryManager.Instance.RemoveItem(item.itemId, (int)quantity))
        {
            Debug.LogWarning($"{name}: Không thể xóa '{item.itemName}' khỏi kho để bán.", item);
            RefreshSellListings();
            return;
        }

        CoinManager.Instance.AddCoins(totalPrice);
    }

    private void PopulateSeedListings(List<ItemData> availableSeeds, ScrollRect scrollRect)
    {
        foreach (GameObject listing in runtimeSeedListings)
        {
            if (listing != null)
            {
                listing.SetActive(false);
                Destroy(listing);
            }
        }

        runtimeSeedListings.Clear();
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
            GameObject listing = CreateSeedListing(item, stock);
            if (listing != null)
            {
                runtimeSeedListings.Add(listing);
            }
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

        if (!TryGetListingTemplateRoot(
                toolListingTemplate,
                toolContent,
                false,
                out Transform toolTemplateRoot))
        {
            return;
        }

        toolTemplateRoot.gameObject.SetActive(false);
        EnsureListingLayout(toolContent);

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

            if (CreateToolListing(option, item, price))
            {
                listingCount++;
            }
        }

        if (listingCount == 0)
        {
            Debug.LogError($"{name}: Không có cần câu hợp lệ để hiển thị trong ToolBuy.", this);
            return;
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(toolContent);
        scrollRect.verticalNormalizedPosition = 1f;
    }

    private static void EnsureListingLayout(RectTransform content)
    {
        if (content.GetComponent<LayoutGroup>() == null)
        {
            content.gameObject.AddComponent<VerticalLayoutGroup>();
        }

        if (content.GetComponent<ContentSizeFitter>() == null)
        {
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
    }

    private bool CreateToolListing(PurchaseOption option, ItemData item, int price)
    {
        if (!TryCreateListing(toolListingTemplate, toolContent, false, out ListingView listing))
        {
            return false;
        }

        listing.root.name = $"{item.itemName} Listing";
        listing.icon.sprite = option.rodData.Icon != null ? option.rodData.Icon : item.itemIcon;
        listing.itemNameText.text = item.itemName;
        listing.priceText.text = $"Price: {price} coins";
        listing.buttonText.text = "Buy";
        listing.buyButton.interactable = true;

        option.runtimeButton = listing.buyButton;
        option.runtimeStateText = listing.buttonText;
        option.runtimeClickHandler = () => HandlePurchaseButton(option);
        listing.buyButton.onClick.AddListener(option.runtimeClickHandler);
        runtimeToolListings.Add(listing.root);
        listing.root.SetActive(true);
        return true;
    }

    private bool TryCreateListing(
        ListingTemplate template,
        RectTransform parent,
        bool requireQuantity,
        out ListingView listing,
        string listingType = null)
    {
        listing = null;
        if (!TryGetListingTemplateRoot(
                template,
                parent,
                requireQuantity,
                out Transform templateRoot,
                listingType))
        {
            return false;
        }

        GameObject root = Instantiate(templateRoot.gameObject, parent, false);
        listing = new ListingView
        {
            root = root,
            icon = GetClonedComponent(templateRoot, root.transform, template.icon),
            itemNameText = GetClonedComponent(
                templateRoot,
                root.transform,
                template.itemNameText),
            priceText = GetClonedComponent(templateRoot, root.transform, template.priceText),
            quantityText = template.quantityText != null
                ? GetClonedComponent(templateRoot, root.transform, template.quantityText)
                : null,
            buyButton = GetClonedComponent(templateRoot, root.transform, template.buyButton),
            buttonText = GetClonedComponent(templateRoot, root.transform, template.buttonText)
        };

        if (listing.icon == null ||
            listing.itemNameText == null ||
            listing.priceText == null ||
            listing.buyButton == null ||
            listing.buttonText == null ||
            (requireQuantity && listing.quantityText == null))
        {
            Destroy(root);
            listing = null;
            Debug.LogError($"{name}: Không thể tìm UI đã gán bên trong bản sao của Template.", this);
            return false;
        }

        return true;
    }

    private bool TryGetListingTemplateRoot(
        ListingTemplate template,
        RectTransform content,
        bool requireQuantity,
        out Transform templateRoot,
        string listingType = null)
    {
        templateRoot = null;
        if (template == null || !template.IsConfigured(requireQuantity))
        {
            string templateType = string.IsNullOrEmpty(listingType)
                ? (requireQuantity ? "Seed" : "Tool")
                : listingType;
            Debug.LogError(
                $"{name}: Hãy gán {templateType} Listing Template và đủ UI con trong Inspector.",
                this);
            return false;
        }

        templateRoot = template.GetListingRoot(content);
        if (templateRoot == null ||
            content == templateRoot ||
            content.IsChildOf(templateRoot))
        {
            Debug.LogError(
                $"{name}: Content không được nằm bên trong Listing Template được nhân bản. " +
                "Hãy gán các UI thành phần nằm trong một khung Item riêng.",
                content);
            templateRoot = null;
            return false;
        }

        return true;
    }

    private static T GetClonedComponent<T>(Transform sourceRoot, Transform cloneRoot, T sourceComponent)
        where T : Component
    {
        if (sourceComponent == null)
        {
            return null;
        }

        List<int> childIndices = new List<int>();
        Transform sourceTransform = sourceComponent.transform;
        while (sourceTransform != sourceRoot)
        {
            if (sourceTransform == null)
            {
                return null;
            }

            childIndices.Add(sourceTransform.GetSiblingIndex());
            sourceTransform = sourceTransform.parent;
        }

        Transform cloneTransform = cloneRoot;
        for (int i = childIndices.Count - 1; i >= 0; i--)
        {
            int childIndex = childIndices[i];
            if (childIndex >= cloneTransform.childCount)
            {
                return null;
            }

            cloneTransform = cloneTransform.GetChild(childIndex);
        }

        return cloneTransform.GetComponent<T>();
    }

    private GameObject CreateSeedListing(ItemData item, int stock)
    {
        if (!TryCreateListing(seedListingTemplate, seedContent, true, out ListingView listing))
        {
            return null;
        }

        int totalPrice = (int)((long)item.sellPrice * stock);
        listing.root.name = $"{item.itemName} Listing";
        listing.icon.sprite = item.itemIcon;
        listing.itemNameText.text = item.itemName;
        listing.priceText.text = $"Price: {totalPrice} coins";
        listing.quantityText.text = $"Stock: {stock}";
        listing.buttonText.text = "Buy";
        listing.buyButton.interactable = true;

        listing.buyButton.onClick.AddListener(
            () => PurchaseSeed(
                item,
                stock,
                totalPrice,
                listing.quantityText,
                listing.buttonText,
                listing.buyButton));

        listing.root.SetActive(true);
        return listing.root;
    }

    private static GameObject CreateSeedUiObject(string objectName, Transform parent)
    {
        GameObject gameObject = new GameObject(objectName, typeof(RectTransform));
        gameObject.layer = parent.gameObject.layer;
        gameObject.transform.SetParent(parent, false);
        return gameObject;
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
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= RefreshSellListings;
        }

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

        DestroyListings(runtimeToolListings);
        DestroyListings(runtimeSeedListings);
        DestroyListings(runtimeSellListings);
    }

    private static void DestroyListings(List<GameObject> listings)
    {
        foreach (GameObject listing in listings)
        {
            if (listing != null)
            {
                Destroy(listing);
            }
        }

        listings.Clear();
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
