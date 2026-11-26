
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LevelHud : MonoBehaviour
{
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text expText;
    [SerializeField] private Image expFill;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private GameObject profilePanel;
    [SerializeField] private GameObject[] blockingPanels = Array.Empty<GameObject>();

    // [LEVEL SYSTEM - ADDED - 26/11/2026]
    // Các panel chỉ trì hoãn Level Up Popup, không ẩn HUD.
    [SerializeField] private GameObject[] popupBlockingPanels = Array.Empty<GameObject>();

    private PlayerDataManager manager;
    private bool panelOpen;
    private bool popupBlocked;
    private static LevelHud farmHud;

    internal static event Action FarmPanelStateChanged;
    internal static bool IsFarmPanelOpen => farmHud != null && farmHud.HasBlockingPanel();

    // [LEVEL SYSTEM - ADDED - 26/11/2026]
    internal static bool IsLevelUpBlocked => farmHud != null &&
        (farmHud.HasBlockingPanel() || farmHud.HasPopupBlockingPanel());

    private void OnEnable()
    {
        farmHud = this;
        PlayerDataManager.InstanceChanged += Bind;
        ModalUIBlocker.ModalStateChanged += OnModalChanged;
        Bind();
        SyncVisibility();
    }

    private void OnDisable()
    {
        PlayerDataManager.InstanceChanged -= Bind;
        ModalUIBlocker.ModalStateChanged -= OnModalChanged;
        if (manager != null) manager.OnPlayerDataChanged -= Refresh;
        manager = null;
        if (farmHud == this) farmHud = null;
    }

    public void OpenProfile()
    {
        if (profilePanel == null || HasBlockingPanel() || ModalUIBlocker.IsModalOpen) return;
        profilePanel.SetActive(true);
        SyncVisibility();
    }

    // Existing panels use SetActive and have no shared open/close event.
    private void LateUpdate() => SyncVisibility();

    private void OnModalChanged(bool _) => SyncVisibility();

    private bool HasBlockingPanel()
    {
        foreach (var panel in blockingPanels)
            if (panel != null && panel.activeInHierarchy) return true;
        return false;
    }

    // [LEVEL SYSTEM - ADDED - 26/11/2026]
    // Kiểm tra riêng các panel cần trì hoãn Popup.
    private bool HasPopupBlockingPanel()
    {
        foreach (var panel in popupBlockingPanels)
            if (panel != null && panel.activeInHierarchy) return true;
        return false;
    }

    private void SyncVisibility()
    {
        bool blocked = HasBlockingPanel();
        bool visible = !blocked && !ModalUIBlocker.IsModalOpen;
        if (canvasGroup != null)
        {
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = canvasGroup.blocksRaycasts = visible;
        }

        // [LEVEL SYSTEM - MODIFIED - 26/11/2026]
        // Theo dõi độc lập trạng thái HUD và điều kiện hiện Popup.
        bool blockPopup = blocked || HasPopupBlockingPanel();
        if (blocked == panelOpen && blockPopup == popupBlocked) return;
        panelOpen = blocked;
        popupBlocked = blockPopup;
        FarmPanelStateChanged?.Invoke();
    }

    private void Bind()
    {
        if (manager != null) manager.OnPlayerDataChanged -= Refresh;
        manager = PlayerDataManager.Instance;
        if (manager != null) manager.OnPlayerDataChanged += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        bool ready = manager != null && manager.IsLoaded;
        if (expFill != null) expFill.fillAmount = ready ? manager.ExpProgress : 0f;
        if (levelText != null) levelText.text = ready ? $"Lv. {manager.Level}" : "Lv. --";
        if (expText != null) expText.text = ready ? $"{manager.EXP} / {manager.ExpToNextLevel} EXP" : "-- / 100 EXP";
    }
}
