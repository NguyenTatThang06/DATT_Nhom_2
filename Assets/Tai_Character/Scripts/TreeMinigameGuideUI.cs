
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TreeMinigameGuideUI : MonoBehaviour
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
    private TreeInteract currentTree;

    private int currentPageIndex;
    private bool hasViewedAllPages;
    private bool isStarting;

    private void Awake()
    {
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

        if (guidePanel != null)
            guidePanel.SetActive(false);

        if (readyConfirmPanel != null)
            readyConfirmPanel.SetActive(false);
    }

    private void OnDestroy()
    {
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

    public void Open(MinigamePortal portal, TreeInteract tree)
    {
        if (portal == null || tree == null)
        {
            Debug.LogError("TreeMinigameGuideUI: Portal hoặc Tree không hợp lệ.");
            return;
        }

        if (guidePanel == null)
        {
            Debug.LogError("TreeMinigameGuideUI: Chưa gán Guide Panel.");
            return;
        }

        currentPortal = portal;
        currentTree = tree;

        currentPageIndex = 0;
        isStarting = false;

        hasViewedAllPages =
            portal.GuidePages != null &&
            portal.GuidePages.Count == 1;

        if (readyConfirmPanel != null)
            readyConfirmPanel.SetActive(false);

        guidePanel.SetActive(true);

        if (guideHeaderText != null)
            guideHeaderText.text = portal.MinigameDisplayName;

        DisplayCurrentPage();
    }

    private void ShowPreviousPage()
    {
        if (currentPortal == null || currentPageIndex <= 0)
            return;

        currentPageIndex--;
        DisplayCurrentPage();
    }

    private void ShowNextPage()
    {
        if (currentPortal == null)
            return;

        var pages = currentPortal.GuidePages;

        if (pages == null || currentPageIndex >= pages.Count - 1)
            return;

        currentPageIndex++;

        if (currentPageIndex == pages.Count - 1)
            hasViewedAllPages = true;

        DisplayCurrentPage();
    }

    private void DisplayCurrentPage()
    {
        if (currentPortal == null)
            return;

        var pages = currentPortal.GuidePages;
        int totalPages = pages != null ? pages.Count : 0;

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
                pageDescriptionText.text = "Chưa có nội dung hướng dẫn.";

            if (pageNumberText != null)
                pageNumberText.text = "0 / 0";

            UpdateNavigationButtons(false, false);
            UpdateSkipStartButton();
            ResetScrollPosition();
            return;
        }

        currentPageIndex = Mathf.Clamp(
            currentPageIndex, 0, totalPages - 1
        );

        MinigameGuidePageData page = pages[currentPageIndex];

        if (page == null)
            return;

        if (pageImage != null)
        {
            bool hasImage = page.pageImage != null;
            pageImage.gameObject.SetActive(hasImage);
            pageImage.sprite = page.pageImage;
            pageImage.preserveAspect = true;
        }

        if (pageTitleText != null)
            pageTitleText.text = page.pageTitle;

        if (pageDescriptionText != null)
        {
            pageDescriptionText.text =
                string.IsNullOrWhiteSpace(page.pageDescription)
                ? "Chưa có nội dung cho trang này."
                : page.pageDescription;
        }

        if (pageNumberText != null)
            pageNumberText.text =
                $"{currentPageIndex + 1} / {totalPages}";

        UpdateNavigationButtons(
            currentPageIndex > 0,
            currentPageIndex < totalPages - 1
        );

        UpdateSkipStartButton();
        ResetScrollPosition();
    }

    private void UpdateNavigationButtons(bool canGoPrevious, bool canGoNext)
    {
        if (previousButton != null)
            previousButton.interactable = canGoPrevious;

        if (nextButton != null)
            nextButton.interactable = canGoNext;
    }

    private void UpdateSkipStartButton()
    {
        if (skipStartButtonText != null)
        {
            skipStartButtonText.text =
                hasViewedAllPages ? "START" : "SKIP";
        }
    }

    private void OnSkipStartPressed()
    {
        if (currentPortal == null || isStarting)
            return;

        if (hasViewedAllPages)
            StartTreeMinigame();
        else
            OpenConfirmation();
    }

    private void OpenConfirmation()
    {
        if (readyConfirmPanel == null)
        {
            Debug.LogError("TreeMinigameGuideUI: Chưa gán Ready Confirm Panel.");
            return;
        }

        if (confirmMessageText != null)
            confirmMessageText.text =
                "Bạn đã sẵn sàng bắt đầu minigame này chưa?";

        readyConfirmPanel.SetActive(true);
    }

    private void CloseConfirmation()
    {
        if (readyConfirmPanel != null)
            readyConfirmPanel.SetActive(false);
    }

    private void OnReadyPressed()
    {
        StartTreeMinigame();
    }

    private void CloseGuide()
    {
        if (readyConfirmPanel != null)
            readyConfirmPanel.SetActive(false);

        if (guidePanel != null)
            guidePanel.SetActive(false);

        currentPortal = null;
        currentTree = null;
        currentPageIndex = 0;
        hasViewedAllPages = false;
        isStarting = false;
    }

    private void StartTreeMinigame()
    {
        if (currentTree == null || isStarting)
            return;

        if (currentTree.TreeCutDown)
        {
            Debug.Log("Cây đã bị chặt.");
            CloseGuide();
            return;
        }

        isStarting = true;

        if (readyConfirmPanel != null)
            readyConfirmPanel.SetActive(false);

        if (guidePanel != null)
            guidePanel.SetActive(false);

        TreeInteract tree = currentTree;

        currentPortal = null;
        currentTree = null;

        TreeMinigameSession.Open(tree);
    }

    private void ResetScrollPosition()
    {
        if (guideScrollRect == null)
            return;

        guideScrollRect.StopMovement();
        Canvas.ForceUpdateCanvases();
        guideScrollRect.verticalNormalizedPosition = 1f;
    }
}
