
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MinigameGuideUI : MonoBehaviour
{
    [Header("MAIN PANELS")]
    [SerializeField] private GameObject guidePanel;
    [SerializeField] private GameObject readyConfirmPanel;

    [Header("GUIDE HEADER")]
    [SerializeField] private TMP_Text guideHeaderText;

    [Header("PAGE CONTENT")]
    [SerializeField] private Image pageImage;
    [SerializeField] private TMP_Text pageTitleText;
    [SerializeField] private TMP_Text pageDescriptionText;
    [SerializeField] private TMP_Text pageNumberText;
    [SerializeField] private ScrollRect guideScrollRect;

    [Header("PAGE NAVIGATION")]
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button skipStartButton;
    [SerializeField] private TMP_Text skipStartButtonText;
    [SerializeField] private Button guideCloseButton;

    [Header("READY CONFIRMATION")]
    [SerializeField] private TMP_Text confirmMessageText;
    [SerializeField] private Button confirmCloseButton;
    [SerializeField] private Button readyButton;

    private MinigamePortal currentPortal;

    private int currentPageIndex = 0;

    // Khi true, nút SKIP sẽ luôn giữ thành START
    // kể cả khi người chơi quay lại trang trước
    private bool hasViewedAllPages = false;

    private bool isStarting = false;

    private void Awake()
    {
        // Đăng ký sự kiện cho các nút
        if (previousButton != null)
            previousButton.onClick.AddListener(ShowPreviousPage);

        if (nextButton != null)
            nextButton.onClick.AddListener(ShowNextPage);

        if (skipStartButton != null)
            skipStartButton.onClick.AddListener(OnSkipStartPressed);

        if (guideCloseButton != null)
            guideCloseButton.onClick.AddListener(CloseGuide);

        if (confirmCloseButton != null)
            confirmCloseButton.onClick.AddListener(CloseConfirmation);

        if (readyButton != null)
            readyButton.onClick.AddListener(OnReadyPressed);

        // Tắt giao diện khi bắt đầu
        if (guidePanel != null)
            guidePanel.SetActive(false);

        if (readyConfirmPanel != null)
            readyConfirmPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        // Gỡ đăng ký sự kiện để tránh đăng ký lặp
        if (previousButton != null)
            previousButton.onClick.RemoveListener(ShowPreviousPage);

        if (nextButton != null)
            nextButton.onClick.RemoveListener(ShowNextPage);

        if (skipStartButton != null)
            skipStartButton.onClick.RemoveListener(OnSkipStartPressed);

        if (guideCloseButton != null)
            guideCloseButton.onClick.RemoveListener(CloseGuide);

        if (confirmCloseButton != null)
            confirmCloseButton.onClick.RemoveListener(CloseConfirmation);

        if (readyButton != null)
            readyButton.onClick.RemoveListener(OnReadyPressed);
    }

    // Mở bảng hướng dẫn cho GameObject được nhấn
    public void Open(MinigamePortal portal)
    {
        if (portal == null)
        {
            Debug.LogError("MinigameGuideUI: Portal không hợp lệ.");
            return;
        }

        if (guidePanel == null)
        {
            Debug.LogError("MinigameGuideUI: Chưa gán Guide Panel.");
            return;
        }

        currentPortal = portal;

        currentPageIndex = 0;

        isStarting = false;

        // Chỉ có một trang thì trang đó đã được hiển thị ngay
        hasViewedAllPages =
            portal.GuidePages != null &&
            portal.GuidePages.Count == 1;

        if (readyConfirmPanel != null)
            readyConfirmPanel.SetActive(false);

        if (guidePanel.activeSelf == false)
            guidePanel.SetActive(true);

        if (guideHeaderText != null)
        {
            guideHeaderText.text = portal.MinigameDisplayName;
        }

        DisplayCurrentPage();
    }

    // Chuyển về trang trước
    private void ShowPreviousPage()
    {
        if (currentPortal == null)
            return;

        if (currentPageIndex <= 0)
            return;

        currentPageIndex--;

        DisplayCurrentPage();

        // Không đặt hasViewedAllPages = false ở đây.
        // Vì vậy START sẽ không quay về SKIP.
    }

    // Chuyển sang trang tiếp theo
    private void ShowNextPage()
    {
        if (currentPortal == null)
            return;

        var pages = currentPortal.GuidePages;

        if (pages == null || pages.Count == 0)
            return;

        if (currentPageIndex >= pages.Count - 1)
            return;

        currentPageIndex++;

        // Khi người chơi tới trang cuối,
        // đánh dấu đã xem hết hướng dẫn
        if (currentPageIndex == pages.Count - 1)
        {
            hasViewedAllPages = true;
        }

        DisplayCurrentPage();
    }

    // Cập nhật giao diện của trang hiện tại
    private void DisplayCurrentPage()
    {
        if (currentPortal == null)
            return;

        var pages = currentPortal.GuidePages;

        int totalPages = pages != null ? pages.Count : 0;

        // Trường hợp chưa có dữ liệu trang
        if (totalPages == 0)
        {
            if (pageImage != null)
            {
                pageImage.sprite = null;
                pageImage.gameObject.SetActive(false);
            }

            if (pageTitleText != null)
                pageTitleText.text = "";

            if (pageDescriptionText != null)
                pageDescriptionText.text =
                    "Chưa có nội dung hướng dẫn.";

            if (pageNumberText != null)
                pageNumberText.text = "0 / 0";

            UpdateNavigationButtons(false, false);
            UpdateSkipStartButton();
            ResetScrollPosition();

            return;
        }

        // Giữ chỉ số trang trong giới hạn hợp lệ
        currentPageIndex = Mathf.Clamp(
            currentPageIndex,
            0,
            totalPages - 1
        );

        MinigameGuidePageData page = pages[currentPageIndex];

        if (page == null)
            return;

        // Hiển thị ảnh
        if (pageImage != null)
        {
            bool hasImage = page.pageImage != null;

            pageImage.gameObject.SetActive(hasImage);

            pageImage.sprite = page.pageImage;

            pageImage.preserveAspect = true;
        }

        // Hiển thị tiêu đề trang
        if (pageTitleText != null)
        {
            pageTitleText.text = page.pageTitle;
        }

        // Hiển thị nội dung
        if (pageDescriptionText != null)
        {
            pageDescriptionText.text =
                string.IsNullOrWhiteSpace(page.pageDescription)
                ? "Chưa có nội dung cho trang này."
                : page.pageDescription;
        }

        // Hiển thị số trang
        if (pageNumberText != null)
        {
            pageNumberText.text =
                $"{currentPageIndex + 1} / {totalPages}";
        }

        // Điều khiển nút Trước và Sau
        bool canGoPrevious = currentPageIndex > 0;

        bool canGoNext = currentPageIndex < totalPages - 1;

        UpdateNavigationButtons(
            canGoPrevious,
            canGoNext
        );

        UpdateSkipStartButton();

        ResetScrollPosition();
    }

    private void UpdateNavigationButtons(
        bool canGoPrevious,
        bool canGoNext)
    {
        if (previousButton != null)
            previousButton.interactable = canGoPrevious;

        if (nextButton != null)
            nextButton.interactable = canGoNext;
    }

    // Đổi chữ SKIP thành START khi đã xem hết
    private void UpdateSkipStartButton()
    {
        if (skipStartButtonText != null)
        {
            skipStartButtonText.text =
                hasViewedAllPages ? "START" : "SKIP";
        }
    }

    // Người chơi nhấn nút giữa
    private void OnSkipStartPressed()
    {
        if (currentPortal == null || isStarting)
            return;

        if (hasViewedAllPages)
        {
            // Đã xem hết: chuyển Scene ngay
            StartCurrentMinigame();
        }
        else
        {
            // Chưa xem hết: hỏi xác nhận
            OpenConfirmation();
        }
    }

    // Hiện bảng xác nhận
    private void OpenConfirmation()
    {
        if (readyConfirmPanel == null)
        {
            Debug.LogError(
                "MinigameGuideUI: Chưa gán Ready Confirm Panel."
            );

            return;
        }

        if (confirmMessageText != null)
        {
            confirmMessageText.text =
                "Bạn đã sẵn sàng bắt đầu minigame này chưa?";
        }

        readyConfirmPanel.SetActive(true);
    }

    // Nút Close bên trong bảng xác nhận
    // Chỉ đóng bảng xác nhận, không đóng hướng dẫn
    private void CloseConfirmation()
    {
        if (readyConfirmPanel != null)
        {
            readyConfirmPanel.SetActive(false);
        }
    }

    // Nút Ready bên trong bảng xác nhận
    private void OnReadyPressed()
    {
        StartCurrentMinigame();
    }

    // Nút Close chính của bảng hướng dẫn
    private void CloseGuide()
    {
        if (readyConfirmPanel != null)
            readyConfirmPanel.SetActive(false);

        if (guidePanel != null)
            guidePanel.SetActive(false);

        // Hủy phiên hướng dẫn hiện tại
        currentPortal = null;

        currentPageIndex = 0;

        hasViewedAllPages = false;

        isStarting = false;
    }

    // Bắt đầu minigame
    private void StartCurrentMinigame()
    {
        if (currentPortal == null || isStarting)
            return;

        bool success = currentPortal.StartMinigame();

        if (success)
        {
            isStarting = true;
        }
    }

    // Reset vị trí cuộn của phần chữ
    private void ResetScrollPosition()
    {
        if (guideScrollRect == null)
            return;

        guideScrollRect.StopMovement();

        Canvas.ForceUpdateCanvases();

        guideScrollRect.verticalNormalizedPosition = 1f;
    }
}
