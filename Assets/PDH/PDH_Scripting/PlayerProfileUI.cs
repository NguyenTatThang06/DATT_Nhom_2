
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerProfileUI : MonoBehaviour
{
    [Header("PLAYER INFO")]
    [SerializeField] private TMP_Text playerIDText;
    [SerializeField] private TMP_Text usernameText;

    [Header("PLAYER PROGRESS")]
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text expText;
    [SerializeField] private TMP_Text appleText;
    [SerializeField] private Slider expSlider;

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Hiển thị số EXP hiện tại trên thanh tiến độ.
    [SerializeField] private TMP_Text sliderText;

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Lưu Manager đang đăng ký sự kiện.
    private PlayerDataManager subscribedManager;

    // [LEVEL SYSTEM - MODIFIED - 24/11/2026]
    // Thay Start bằng OnEnable để cập nhật dữ liệu
    // mỗi khi người chơi mở lại Profile Panel.
    private void OnEnable()
    {
        // [LEVEL SYSTEM - ADDED - 26/11/2026]
        // Hồ sơ nhận sự kiện khi singleton xuất hiện hoặc thay đổi.
        PlayerDataManager.InstanceChanged += RefreshBinding;
        RefreshBinding();
    }

    // [LEVEL SYSTEM - MODIFIED - 24/11/2026]
    // Kiểm tra trường hợp Manager được tạo sau UI.
    // [LEVEL SYSTEM - MODIFIED - 26/11/2026]
    // Đăng ký theo vòng đời singleton thay vì Update mỗi frame.
    private void RefreshBinding()
    {
        BindManager();
        UpdatePlayerProfile();
    }

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Hủy đăng ký sự kiện khi đóng Profile.
    private void OnDisable()
    {
        // [LEVEL SYSTEM - ADDED - 26/11/2026]
        // Gỡ sự kiện khi Profile đóng.
        PlayerDataManager.InstanceChanged -= RefreshBinding;
        UnbindManager();
    }

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Đăng ký tự động cập nhật dữ liệu từ Manager.
    private void BindManager()
    {
        UnbindManager();

        subscribedManager =
            PlayerDataManager.Instance;

        if (subscribedManager == null)
            return;

        subscribedManager.OnPlayerDataChanged +=
            UpdatePlayerProfile;
    }

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Tránh đăng ký sự kiện trùng lặp.
    private void UnbindManager()
    {
        if (subscribedManager != null)
        {
            subscribedManager.OnPlayerDataChanged -=
                UpdatePlayerProfile;
        }

        subscribedManager = null;
    }

    // [LEVEL SYSTEM - MODIFIED - 24/11/2026]
    // Tự động cập nhật Level, EXP và Apple.
    // Chỉ hiển thị giá trị vì UI đã có Label riêng.
    // Cập nhật Slider theo ngưỡng 100 EXP.
    private void UpdatePlayerProfile()
    {
        PlayerDataManager manager =
            PlayerDataManager.Instance;

        if (manager == null)
        {
            ShowLoadingState();
            return;
        }

        if (playerIDText != null)
        {
            playerIDText.text =
                string.IsNullOrEmpty(manager.PlayerID)
                    ? "--"
                    : manager.PlayerID;
        }

        if (usernameText != null)
        {
            usernameText.text =
                string.IsNullOrEmpty(manager.Username)
                    ? "--"
                    : manager.Username;
        }

        if (!manager.IsLoaded)
        {
            ShowLoadingState();
            return;
        }

        if (levelText != null)
        {
            levelText.text =
                manager.Level.ToString();
        }

        if (expText != null)
        {
            expText.text =
                manager.EXP.ToString();
        }

        if (appleText != null)
        {
            appleText.text =
                manager.Apple.ToString();
        }

        if (expSlider != null)
        {
            expSlider.minValue = 0;

            expSlider.maxValue =
                manager.ExpToNextLevel;

            expSlider.wholeNumbers = true;
            expSlider.interactable = false;

            expSlider.SetValueWithoutNotify(
                manager.EXP
            );
        }

        if (sliderText != null)
        {
            sliderText.text =
                $"{manager.EXP}/{manager.ExpToNextLevel}";
        }
    }

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Hiển thị trạng thái khi chưa tải dữ liệu PlayFab.
    private void ShowLoadingState()
    {
        if (levelText != null)
            levelText.text = "--";

        if (expText != null)
            expText.text = "--";

        if (appleText != null)
            appleText.text = "--";

        if (sliderText != null)
            sliderText.text = "--/100";

        if (expSlider != null)
        {
            expSlider.minValue = 0;
            expSlider.maxValue = 100;

            expSlider.interactable = false;

            expSlider.SetValueWithoutNotify(0);
        }
    }

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Cho phép script khác yêu cầu cập nhật Profile.
    public void RefreshProfile()
    {
        UpdatePlayerProfile();
    }

    // [LEVEL SYSTEM - MODIFIED - 24/11/2026]
    // Giữ nguyên chức năng kiểm thử cộng 500 EXP.
    // UI tự cập nhật thông qua Event.
    public void AddExpTest()
    {
        AddExpTestAmount(500);
    }

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Cho phép kiểm thử lượng EXP tùy chọn.
    public void AddExpTestAmount(int amount)
    {
        PlayerDataManager manager =
            PlayerDataManager.Instance;

        if (manager == null || !manager.IsLoaded)
        {
            Debug.LogWarning(
                "PLAYER DATA NOT READY!"
            );

            return;
        }

        manager.AddExp(amount);
    }
}
