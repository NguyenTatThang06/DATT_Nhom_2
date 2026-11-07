
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class NpcGuidePageData
{
    [Header("Page Image")]
    public Sprite image;

    [Header("Page Description")]
    [TextArea(4, 12)]
    public string description;
}

public class NpcGuideBookUI : MonoBehaviour
{
    [Header("GUIDE PAGES")]
    [SerializeField]
    private List<NpcGuidePageData> pages =
        new List<NpcGuidePageData>();

    [Header("IMAGE AND TEXT")]
    [SerializeField] private Image pageImage;
    [SerializeField] private TMP_Text pageText;

    [Header("PAGE NAVIGATION")]
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text pageNumberText;

    [Header("SCROLL VIEW - OPTIONAL")]
    [SerializeField] private ScrollRect textScrollRect;

    private int currentPageIndex = 0;

    private void OnEnable()
    {
        currentPageIndex = 0;

        if (previousButton != null)
        {
            previousButton.onClick.AddListener(ShowPreviousPage);
        }

        if (nextButton != null)
        {
            nextButton.onClick.AddListener(ShowNextPage);
        }

        DisplayCurrentPage();
    }

    private void OnDisable()
    {
        if (previousButton != null)
        {
            previousButton.onClick.RemoveListener(ShowPreviousPage);
        }

        if (nextButton != null)
        {
            nextButton.onClick.RemoveListener(ShowNextPage);
        }
    }

    private void ShowPreviousPage()
    {
        if (currentPageIndex <= 0)
            return;

        currentPageIndex--;

        DisplayCurrentPage();
    }

    private void ShowNextPage()
    {
        if (pages == null || currentPageIndex >= pages.Count - 1)
            return;

        currentPageIndex++;

        DisplayCurrentPage();
    }

    private void DisplayCurrentPage()
    {
        int totalPages = pages != null ? pages.Count : 0;

        // Không có trang hướng dẫn
        if (totalPages == 0)
        {
            if (pageImage != null)
            {
                pageImage.sprite = null;
                pageImage.gameObject.SetActive(false);
            }

            if (pageText != null)
            {
                pageText.text = "Chưa có nội dung hướng dẫn.";
            }

            if (pageNumberText != null)
            {
                pageNumberText.text = "0 / 0";
            }

            SetNavigationButtons(false, false);
            ResetTextScroll();

            return;
        }

        // Đảm bảo chỉ số trang luôn hợp lệ
        currentPageIndex = Mathf.Clamp(
            currentPageIndex,
            0,
            totalPages - 1
        );

        NpcGuidePageData currentPage = pages[currentPageIndex];

        // Hiển thị ảnh
        if (pageImage != null)
        {
            bool hasImage =
                currentPage != null &&
                currentPage.image != null;

            pageImage.gameObject.SetActive(hasImage);

            pageImage.sprite = hasImage
                ? currentPage.image
                : null;
        }

        // Hiển thị nội dung chữ
        if (pageText != null)
        {
            if (currentPage != null &&
                !string.IsNullOrWhiteSpace(currentPage.description))
            {
                pageText.text = currentPage.description;
            }
            else
            {
                pageText.text = "Chưa có nội dung cho trang này.";
            }
        }

        // Hiển thị số trang
        if (pageNumberText != null)
        {
            pageNumberText.text =
                $"{currentPageIndex + 1} / {totalPages}";
        }

        // Vô hiệu hóa nút ở hai đầu danh sách
        bool canGoPrevious = currentPageIndex > 0;
        bool canGoNext = currentPageIndex < totalPages - 1;

        SetNavigationButtons(canGoPrevious, canGoNext);

        // Đưa thanh cuộn về đầu văn bản
        ResetTextScroll();
    }

    private void SetNavigationButtons(
        bool canGoPrevious,
        bool canGoNext)
    {
        if (previousButton != null)
        {
            previousButton.interactable = canGoPrevious;
        }

        if (nextButton != null)
        {
            nextButton.interactable = canGoNext;
        }
    }

    private void ResetTextScroll()
    {
        if (textScrollRect == null)
            return;

        textScrollRect.StopMovement();

        Canvas.ForceUpdateCanvases();

        textScrollRect.verticalNormalizedPosition = 1f;
    }
}
