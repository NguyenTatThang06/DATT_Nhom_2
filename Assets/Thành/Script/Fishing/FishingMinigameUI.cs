using UnityEngine;
using UnityEngine.UI;

public class FishingMinigameUI : MonoBehaviour
{
    private const int TargetSlotCount = 3;

    private sealed class TargetView
    {
        public RectTransform Rect;
        public Image Frame;
        public Image Fill;
        public Text TapPrompt;
    }

    public RectTransform CanvasRect => canvasRect;

    private Canvas canvas;
    private RectTransform canvasRect;
    private RectTransform spawnRegionRect;
    private Image spawnRegionImage;
    private readonly TargetView[] targets = new TargetView[TargetSlotCount];
    private Text instructionLabel;
    private Text progressLabel;
    private RectTransform rewardPanel;
    private RectTransform failurePanel;
    private Image rewardFlash;
    private Image rewardIcon;
    private Text rewardTitle;
    private Text rarityLabel;
    private Text failureTitle;
    private Text failureHint;
    private Sprite circleSprite;
    private Sprite ringSprite;
    private Sprite spawnRegionRingOverride;
    private Sprite fallbackFishSprite;
    private Texture2D circleTexture;
    private Texture2D ringTexture;
    private Texture2D fallbackFishTexture;

    public void Initialize(
        Sprite rewardItemIcon,
        Sprite targetRingSprite,
        Sprite targetFillSprite,
        Sprite spawnRegionRingSprite)
    {
        CreateCircleSprites(targetRingSprite, targetFillSprite, spawnRegionRingSprite);
        CreateInterface(rewardItemIcon);
    }

    public void SetInstruction(string text)
    {
        instructionLabel.text = text;
        instructionLabel.gameObject.SetActive(!string.IsNullOrEmpty(text));
    }

    public void SetProgress(int current, int required)
    {
        progressLabel.text = $"{current} / {required}";
    }

    public void SetProgressVisible(bool visible)
    {
        progressLabel.gameObject.SetActive(visible);
    }

    public void ShowSpawnRegion(Vector2 size)
    {
        spawnRegionRect.anchoredPosition = Vector2.zero;
        spawnRegionRect.sizeDelta = size;
        spawnRegionImage.gameObject.SetActive(true);
    }

    public void HideSpawnRegion()
    {
        spawnRegionImage.gameObject.SetActive(false);
    }

    public void ShowTarget(int slot, float size, Vector2 position)
    {
        TargetView target = targets[slot];
        target.Rect.sizeDelta = Vector2.one * size;
        target.Rect.anchoredPosition = position;
        target.Fill.rectTransform.sizeDelta = Vector2.zero;
        target.Fill.color = new Color(0.25f, 0.9f, 1f, 0.8f);
        target.Frame.color = Color.white;
        target.TapPrompt.gameObject.SetActive(false);
        target.Rect.gameObject.SetActive(true);
    }

    public void SetTargetFill(int slot, float progress, float size)
    {
        targets[slot].Fill.rectTransform.sizeDelta = Vector2.one * size * progress;
    }

    public void ShowTargetReady(int slot, float blink)
    {
        TargetView target = targets[slot];
        target.Frame.color = Color.Lerp(new Color(1f, 0.85f, 0.25f, 0.25f), Color.white, blink);
        target.TapPrompt.gameObject.SetActive(true);
        target.TapPrompt.color = Color.Lerp(new Color(1f, 0.85f, 0.25f, 0.35f), Color.white, blink);
    }

    public void HideTarget(int slot)
    {
        targets[slot].Rect.gameObject.SetActive(false);
    }

    public void HideAllTargets()
    {
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] != null)
            {
                HideTarget(i);
            }
        }
    }

    public void ShowReward(string title, Sprite itemIcon, string rarity, Color rarityColor)
    {
        rewardTitle.text = title;
        rewardTitle.color = Color.white;
        rarityLabel.text = rarity;
        rarityLabel.color = rarityColor;
        rewardIcon.sprite = itemIcon != null ? itemIcon : fallbackFishSprite;
        rewardIcon.color = Color.white;
        rewardIcon.rectTransform.localScale = Vector3.one * 0.5f;
        rewardFlash.color = new Color(1f, 0.94f, 0.68f, 0.85f);
        rewardPanel.gameObject.SetActive(true);
    }

    public void UpdateRewardReveal(float elapsed, float duration)
    {
        float progress = Mathf.Clamp01(elapsed / duration);
        float easedProgress = Mathf.SmoothStep(0f, 1f, progress);
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.04f;
        rewardFlash.color = new Color(1f, 0.94f, 0.68f, Mathf.Lerp(0.85f, 0.38f, easedProgress));
        rewardIcon.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, easedProgress) * pulse;
        rewardTitle.color = new Color(1f, 1f, 1f, easedProgress);
        rarityLabel.color = new Color(rarityLabel.color.r, rarityLabel.color.g, rarityLabel.color.b, easedProgress);
    }

    public void HideReward()
    {
        rewardPanel.gameObject.SetActive(false);
    }

    public void ShowFailure()
    {
        HideAllTargets();
        HideSpawnRegion();
        HideReward();
        SetProgressVisible(false);
        SetInstruction(string.Empty);
        failurePanel.gameObject.SetActive(true);
    }

    public void HideFailure()
    {
        failurePanel.gameObject.SetActive(false);
    }

    private void CreateInterface(Sprite rewardItemIcon)
    {
        GameObject canvasObject = new GameObject(
            "Fishing Minigame Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, true);

        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        canvasRect = canvasObject.GetComponent<RectTransform>();

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        instructionLabel = CreateText("Start Instruction", canvasRect, font, 30, TextAnchor.MiddleCenter);
        RectTransform instructionRect = instructionLabel.rectTransform;
        instructionRect.anchorMin = new Vector2(0.1f, 0.85f);
        instructionRect.anchorMax = new Vector2(0.9f, 0.95f);
        instructionRect.offsetMin = Vector2.zero;
        instructionRect.offsetMax = Vector2.zero;
        // instructionLabel.text = "Chạm vào mặt nước để bắt đầu";

        spawnRegionRect = CreateRectTransform("Fishing Spawn Region", canvasRect);
        spawnRegionRect.anchorMin = new Vector2(0.5f, 0.5f);
        spawnRegionRect.anchorMax = new Vector2(0.5f, 0.5f);
        spawnRegionRect.pivot = new Vector2(0.5f, 0.5f);
        spawnRegionImage = CreateImage("Spawn Region Outline", spawnRegionRect, ringSprite);
        spawnRegionImage.sprite = spawnRegionRingOverride != null
            ? spawnRegionRingOverride
            : ringSprite;
        spawnRegionImage.color = new Color(0.25f, 0.9f, 1f, 0.8f);
        SetStretch(spawnRegionImage.rectTransform);
        spawnRegionRect.gameObject.SetActive(false);

        for (int i = 0; i < targets.Length; i++)
        {
            RectTransform targetRect = CreateRectTransform($"Fishing Target {i + 1}", canvasRect);
            targetRect.anchorMin = new Vector2(0.5f, 0.5f);
            targetRect.anchorMax = new Vector2(0.5f, 0.5f);
            targetRect.pivot = new Vector2(0.5f, 0.5f);

            Image fill = CreateImage("Expanding Circle", targetRect, circleSprite);
            fill.color = new Color(0.25f, 0.9f, 1f, 0.8f);
            fill.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            fill.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            fill.rectTransform.anchoredPosition = Vector2.zero;

            Image frame = CreateImage("Target Frame", targetRect, ringSprite);
            SetStretch(frame.rectTransform);

            Text tapPrompt = CreateText("Tap Prompt", targetRect, font, 25, TextAnchor.MiddleCenter);
            tapPrompt.text = "CHẠM!";
            SetCenteredTextRect(tapPrompt.rectTransform);
            tapPrompt.gameObject.SetActive(false);

            targetRect.gameObject.SetActive(false);

            targets[i] = new TargetView
            {
                Rect = targetRect,
                Frame = frame,
                Fill = fill,
                TapPrompt = tapPrompt
            };
        }

        progressLabel = CreateText("Catch Progress", canvasRect, font, 26, TextAnchor.MiddleCenter);
        RectTransform progressRect = progressLabel.rectTransform;
        progressRect.anchorMin = new Vector2(0.4f, 0.91f);
        progressRect.anchorMax = new Vector2(0.6f, 0.98f);
        progressRect.offsetMin = Vector2.zero;
        progressRect.offsetMax = Vector2.zero;
        progressLabel.gameObject.SetActive(false);

        rewardPanel = CreateRectTransform("Fishing Reward", canvasRect);
        SetStretch(rewardPanel);

        rewardFlash = CreateImage("Reward Flash", rewardPanel, null);
        rewardFlash.color = Color.white;
        SetStretch(rewardFlash.rectTransform);

        rewardTitle = CreateText("Reward Title", rewardPanel, font, 38, TextAnchor.MiddleCenter);
        rewardTitle.rectTransform.anchorMin = new Vector2(0.15f, 0.68f);
        rewardTitle.rectTransform.anchorMax = new Vector2(0.85f, 0.82f);
        rewardTitle.rectTransform.offsetMin = Vector2.zero;
        rewardTitle.rectTransform.offsetMax = Vector2.zero;

        rewardIcon = CreateImage("Reward Item Icon", rewardPanel, rewardItemIcon);
        rewardIcon.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rewardIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rewardIcon.rectTransform.sizeDelta = new Vector2(180f, 180f);
        rewardIcon.rectTransform.anchoredPosition = new Vector2(0f, 15f);
        rewardIcon.preserveAspect = true;

        rarityLabel = CreateText("Item Rarity", rewardPanel, font, 42, TextAnchor.MiddleCenter);
        rarityLabel.rectTransform.anchorMin = new Vector2(0.15f, 0.27f);
        rarityLabel.rectTransform.anchorMax = new Vector2(0.85f, 0.4f);
        rarityLabel.rectTransform.offsetMin = Vector2.zero;
        rarityLabel.rectTransform.offsetMax = Vector2.zero;
        rewardPanel.gameObject.SetActive(false);

        failurePanel = CreateRectTransform("Fishing Failure", canvasRect);
        SetStretch(failurePanel);
        Image failureBackground = CreateImage("Failure Background", failurePanel, null);
        failureBackground.color = new Color(0.04f, 0.07f, 0.12f, 0.88f);
        SetStretch(failureBackground.rectTransform);

        failureTitle = CreateText("Failure Title", failurePanel, font, 58, TextAnchor.MiddleCenter);
        failureTitle.text = "THẤT BẠI";
        failureTitle.color = new Color(1f, 0.35f, 0.3f);
        failureTitle.rectTransform.anchorMin = new Vector2(0.1f, 0.52f);
        failureTitle.rectTransform.anchorMax = new Vector2(0.9f, 0.68f);
        failureTitle.rectTransform.offsetMin = Vector2.zero;
        failureTitle.rectTransform.offsetMax = Vector2.zero;

        failureHint = CreateText("Failure Hint", failurePanel, font, 28, TextAnchor.MiddleCenter);
        failureHint.text = "Bạn đã trượt 4 lần\nChạm để tiếp tục";
        failureHint.color = Color.white;
        failureHint.rectTransform.anchorMin = new Vector2(0.1f, 0.32f);
        failureHint.rectTransform.anchorMax = new Vector2(0.9f, 0.5f);
        failureHint.rectTransform.offsetMin = Vector2.zero;
        failureHint.rectTransform.offsetMax = Vector2.zero;
        failurePanel.gameObject.SetActive(false);

        if (rewardItemIcon == null)
        {
            fallbackFishSprite = CreateFallbackFishSprite();
        }
    }

    private Text CreateText(string objectName, Transform parent, Font font, int fontSize, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));
        textObject.transform.SetParent(parent, false);

        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private Image CreateImage(string objectName, Transform parent, Sprite sprite)
    {
        GameObject imageObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        imageObject.transform.SetParent(parent, false);

        Image image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    private RectTransform CreateRectTransform(string objectName, Transform parent)
    {
        GameObject rectObject = new GameObject(objectName, typeof(RectTransform));
        rectObject.transform.SetParent(parent, false);
        return rectObject.GetComponent<RectTransform>();
    }

    private void SetStretch(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private void SetCenteredTextRect(RectTransform textRect)
    {
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = new Vector2(180f, 55f);
        textRect.anchoredPosition = Vector2.zero;
    }

    private void CreateCircleSprites(
        Sprite targetRingSprite,
        Sprite targetFillSprite,
        Sprite spawnRegionRingSprite)
    {
        const int textureSize = 128;
        spawnRegionRingOverride = spawnRegionRingSprite;
        if (targetFillSprite == null)
        {
            circleTexture = CreateCircleTexture(textureSize, false);
            circleSprite = Sprite.Create(
                circleTexture,
                new Rect(0f, 0f, textureSize, textureSize),
                new Vector2(0.5f, 0.5f),
                textureSize);
        }
        else
        {
            circleSprite = targetFillSprite;
        }

        if (targetRingSprite == null && spawnRegionRingSprite == null)
        {
            ringTexture = CreateCircleTexture(textureSize, true);
            ringSprite = Sprite.Create(
                ringTexture,
                new Rect(0f, 0f, textureSize, textureSize),
                new Vector2(0.5f, 0.5f),
                textureSize);
        }
        else
        {
            ringSprite = targetRingSprite != null ? targetRingSprite : spawnRegionRingSprite;
        }

    }

    private Texture2D CreateCircleTexture(int textureSize, bool ring)
    {
        Texture2D texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
        texture.name = ring ? "Fishing Target Ring" : "Fishing Circle";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[textureSize * textureSize];
        float center = (textureSize - 1f) * 0.5f;
        float radius = textureSize * 0.5f - 1f;
        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / radius;
                float outerAlpha = Mathf.Clamp01((1f - distance) * textureSize + 0.5f);
                float innerAlpha = ring ? Mathf.Clamp01((distance - 0.88f) * textureSize + 0.5f) : 1f;
                pixels[y * textureSize + x] = new Color(1f, 1f, 1f, outerAlpha * innerAlpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    private Sprite CreateFallbackFishSprite()
    {
        const int textureSize = 128;
        fallbackFishTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
        fallbackFishTexture.name = "Fishing Reward Fish Icon";
        fallbackFishTexture.filterMode = FilterMode.Bilinear;
        fallbackFishTexture.wrapMode = TextureWrapMode.Clamp;

        Color bodyColor = new Color(0.18f, 0.68f, 0.82f);
        Color finColor = new Color(0.1f, 0.47f, 0.64f);
        Color[] pixels = new Color[textureSize * textureSize];
        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float bodyX = (x - 54f) / 36f;
                float bodyY = (y - 64f) / 25f;
                bool body = bodyX * bodyX + bodyY * bodyY <= 1f;
                bool tail = IsPointInTriangle(x, y, 81f, 64f, 116f, 91f, 116f, 37f);
                bool fin = IsPointInTriangle(x, y, 51f, 85f, 77f, 103f, 75f, 79f);
                bool eye = (x - 39f) * (x - 39f) + (y - 72f) * (y - 72f) <= 16f;
                bool pupil = (x - 39f) * (x - 39f) + (y - 72f) * (y - 72f) <= 5f;

                if (body || tail || fin)
                {
                    pixels[y * textureSize + x] = fin || tail ? finColor : bodyColor;
                }

                if (eye)
                {
                    pixels[y * textureSize + x] = Color.white;
                }

                if (pupil)
                {
                    pixels[y * textureSize + x] = new Color(0.08f, 0.12f, 0.16f);
                }
            }
        }

        fallbackFishTexture.SetPixels(pixels);
        fallbackFishTexture.Apply();
        return Sprite.Create(
            fallbackFishTexture,
            new Rect(0f, 0f, textureSize, textureSize),
            new Vector2(0.5f, 0.5f),
            textureSize);
    }

    private bool IsPointInTriangle(
        float pointX,
        float pointY,
        float ax,
        float ay,
        float bx,
        float by,
        float cx,
        float cy)
    {
        float first = (pointX - bx) * (ay - by) - (ax - bx) * (pointY - by);
        float second = (pointX - cx) * (by - cy) - (bx - cx) * (pointY - cy);
        float third = (pointX - ax) * (cy - ay) - (cx - ax) * (pointY - ay);
        bool hasNegative = first < 0f || second < 0f || third < 0f;
        bool hasPositive = first > 0f || second > 0f || third > 0f;
        return !(hasNegative && hasPositive);
    }

    private void OnDestroy()
    {
        if (circleTexture != null && circleSprite != null)
        {
            Destroy(circleSprite);
        }

        if (ringTexture != null && ringSprite != null)
        {
            Destroy(ringSprite);
        }

        if (fallbackFishSprite != null)
        {
            Destroy(fallbackFishSprite);
        }

        if (circleTexture != null)
        {
            Destroy(circleTexture);
        }

        if (ringTexture != null)
        {
            Destroy(ringTexture);
        }

        if (fallbackFishTexture != null)
        {
            Destroy(fallbackFishTexture);
        }

        if (canvas != null)
        {
            Destroy(canvas.gameObject);
        }
    }
}
