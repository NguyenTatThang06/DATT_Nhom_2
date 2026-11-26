using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Owned by the persistent PlayerDataManager. Only displays in explicitly safe scenes.
public sealed class LevelUpPopup : MonoBehaviour
{
    private readonly Queue<(int oldLevel, int newLevel)> pending = new();
    private PlayerDataManager manager;
    private string account;
    private GameObject overlay;
    private TMP_Text details;

    internal void Initialize(PlayerDataManager owner)
    {
        manager = owner;
        account = owner.PlayerID;
        owner.OnLevelUp += Enqueue;
        owner.OnPlayerDataChanged += OnPlayerChanged;
        SceneManager.activeSceneChanged += OnSceneChanged;
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Hiện thông báo chờ khi giao diện Farm trở lại trạng thái trống.
        LevelHud.FarmPanelStateChanged += Refresh;
    }

    private void OnDestroy()
    {
        if (!ReferenceEquals(manager, null))
        {
            manager.OnLevelUp -= Enqueue;
            manager.OnPlayerDataChanged -= OnPlayerChanged;
        }
        SceneManager.activeSceneChanged -= OnSceneChanged;
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Hủy đăng ký khi PlayerDataManager bị hủy.
        LevelHud.FarmPanelStateChanged -= Refresh;
    }

    private void OnSceneChanged(Scene previous, Scene next) => Refresh();

    private void OnPlayerChanged()
    {
        if (account != manager.PlayerID)
        {
            account = manager.PlayerID;
            pending.Clear();
        }
        Refresh();
    }

    private void Enqueue(int oldLevel, int newLevel)
    {
        pending.Enqueue((oldLevel, newLevel));
        Refresh();
    }

    private void Continue()
    {
        if (pending.Count > 0) pending.Dequeue();
        Refresh();
    }

    private void Refresh()
    {
        var config = LevelSystemSettings.Current;
        bool canDisplay = pending.Count > 0 && manager != null && manager.IsLoaded &&
            // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
            // Chờ đóng hết panel Farm trước khi hiện Level Up.
            config != null && config.AllowsPopup(SceneManager.GetActiveScene().path) && !LevelHud.IsLevelUpBlocked;
        if (!canDisplay)
        {
            if (overlay != null) overlay.SetActive(false);
            return;
        }

        if (overlay == null) Build(config);
        var notice = pending.Peek();
        details.text = $"Lv. {notice.oldLevel}  >  Lv. {notice.newLevel}\n" +
            (notice.newLevel - notice.oldLevel > 1 ? $"+{notice.newLevel - notice.oldLevel} levels" : "+1 level");
        overlay.SetActive(true);
    }

    private void Build(LevelSystemSettings config)
    {
        overlay = new GameObject("Level Up Popup", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        overlay.SetActive(false);
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Dùng modal blocker hiện có để HUD và input Farm không nhận bấm xuyên popup.
        overlay.AddComponent<ModalUIBlocker>();
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Đưa Level Up Popup lên trên Modal Backdrop chung.
        canvas.overrideSorting = true;
        canvas.sortingOrder = 1000;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1;

        var shade = MakeImage("Backdrop", overlay.transform, null, new Color(0.1f, 0.15f, 0.1f, 0.72f));
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.sizeDelta = Vector2.zero;
        shade.raycastTarget = true;

        var card = MakeImage("Level Up card", shade.transform, config.PopupPanel, new Color(1f, 0.96f, 0.84f));
        Place(card.rectTransform, 0, 0, 750, 454);
        var heading = MakeText("Title", card.transform, config.PopupFont, 64, new Color(0.18f, 0.31f, 0.19f), "LEVEL UP!");
        Place(heading.rectTransform, 0, 133, 680, 90);
        details = MakeText("Progress", card.transform, config.PopupFont, 40, new Color(0.26f, 0.15f, 0.08f), string.Empty);
        Place(details.rectTransform, 0, 8, 670, 133);

        var action = MakeImage("Continue", card.transform, config.ContinueButton, Color.white);
        Place(action.rectTransform, 0, -134, 320, 94);
        action.raycastTarget = true;
        var button = action.gameObject.AddComponent<Button>();
        button.targetGraphic = action;
        button.onClick.AddListener(Continue);
        var label = MakeText("Label", action.transform, config.PopupFont, 36, new Color(0.22f, 0.14f, 0.08f), "Continue");
        Place(label.rectTransform, 0, 6, 290, 70);
    }

    private static Image MakeImage(string name, Transform parent, Sprite sprite, Color tint)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        var image = obj.GetComponent<Image>();
        image.sprite = sprite;
        image.type = sprite == null ? Image.Type.Simple : Image.Type.Sliced;
        image.color = tint;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text MakeText(string name, Transform parent, TMP_FontAsset font, float size, Color color, string content)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        var text = obj.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = content;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = size;
        text.color = color;
        text.raycastTarget = false;
        text.enableAutoSizing = true;
        text.fontSizeMin = size * 0.55f;
        text.fontSizeMax = size;
        return text;
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }
}
