using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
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

        [NonSerialized] public UnityAction clickHandler;
    }

    [SerializeField] private GameObject shopPanel;
    [SerializeField] private PurchaseOption[] purchaseOptions;
    [SerializeField, Tooltip("UI area that receives horizontal drag input.")]
    private RectTransform swipeArea;
    [SerializeField, Tooltip("Parent RectTransform containing all panels as direct children.")]
    private RectTransform panelContainer;
    [SerializeField, Tooltip("Panels ordered from first to last, left to right.")]
    private RectTransform[] swipePanels;
    [SerializeField, Min(0f)] private float panelSnapDuration = 0.15f;

    private Button button;
    private ItemData equippedItem;
    private EventTrigger swipeEventTrigger;
    private bool createdSwipeEventTrigger;
    private Vector2 pointerStartPosition;
    private Vector2 containerStartPosition;
    private Vector2 containerOriginPosition;
    private bool isDraggingPanels;
    private float[] panelOffsets;
    private Coroutine snapCoroutine;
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
        button = GetComponent<Button>();
        button.onClick.AddListener(OpenShop);

        if (purchaseOptions == null)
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

    private void OpenShop()
    {
        if (shopPanel == null)
        {
            Debug.LogError($"{name}: Chưa gán shopPanel trong Inspector.", this);
            return;
        }

        shopPanel.SetActive(true);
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

        if (option.stateText == null)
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

        if (!TryGetPrice(option.priceText, out int price))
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
            if (option == null || GetItemData(option) == null || option.stateText == null)
            {
                continue;
            }

            ItemData itemData = GetItemData(option);
            bool isOwned = HasItem(InventoryManager.Instance, itemData);
            if (!isOwned)
            {
                option.stateText.text = "Buy";
                continue;
            }

            option.stateText.text = equippedItem == itemData ? "Unuse" : "Use";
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

        if (button != null)
        {
            button.onClick.RemoveListener(OpenShop);
        }

        if (purchaseOptions != null)
        {
            foreach (PurchaseOption option in purchaseOptions)
            {
                if (option != null && option.button != null && option.clickHandler != null)
                {
                    option.button.onClick.RemoveListener(option.clickHandler);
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
