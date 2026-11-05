// using UnityEngine;
// using UnityEngine.UI;
// using TMPro; // Sử dụng thư viện TextMeshPro

// public class UIManager : MonoBehaviour
// {
//     [Header("UI Components")]
//     public TextMeshProUGUI levelText;     // Text hiển thị Level (Ví dụ: "Lv. 1")
//     public Slider expSlider;              // Thanh trượt biểu diễn kinh nghiệm
//     public TextMeshProUGUI expText;       // Text hiển thị chi tiết (Ví dụ: "45 / 100 XP")

//     [Header("Popup Unlock (Tùy chọn hiển thị)")]
//     public GameObject levelUpPopupPanel;// Panel thông báo lên cấp (nếu có)
//     public TextMeshProUGUI unlockDescText; // Text mô tả món đồ mở khóa trong Popup

//     private void Start()
//     {
//         // Đăng ký lắng nghe sự kiện từ ProgressionManager
//         if (ProgressionManager.Instance != null)
//         {
//             ProgressionManager.Instance.OnExpChanged += HandleExpChanged;
//             ProgressionManager.Instance.OnLevelUp += HandleLevelUp;

//             // Đồng bộ hiển thị ngay lập tức với dữ liệu hiện tại khi vừa vào game
//             int currentLevel = ProgressionManager.Instance.playerData.currentLevel;
//             levelText.text = $"Lv. {currentLevel}";
            
//             ProgressionManager.Instance.NotifyUI();
//         }

//         // Ẩn bảng popup lên cấp lúc đầu mới vào game
//         if (levelUpPopupPanel != null)
//         {
//             levelUpPopupPanel.SetActive(false);
//         }
//     }

//     private void OnDestroy()
//     {
//         // Hủy đăng ký sự kiện để tránh lỗi rò rỉ bộ nhớ
//         if (ProgressionManager.Instance != null)
//         {
//             ProgressionManager.Instance.OnExpChanged -= HandleExpChanged;
//             ProgressionManager.Instance.OnLevelUp -= HandleLevelUp;
//         }
//     }

//     // Hàm cập nhật Thanh Slider và Text XP khi lượng kinh nghiệm thay đổi
//     private void HandleExpChanged(int currentExp, int maxExp)
//     {
//         if (expSlider != null)
//         {
//             expSlider.minValue = 0;
//             expSlider.maxValue = maxExp;
//             expSlider.value = currentExp;
//         }

//         if (expText != null)
//         {
//             expText.text = $"{currentExp} / {maxExp} XP";
//         }
//     }

//     // Hàm xử lý hiển thị khi người chơi thăng cấp
//     private void HandleLevelUp(int newLevel, string unlockDesc)
//     {
//         // Cập nhật lại số Level trên màn hình
//         if (levelText != null)
//         {
//             levelText.text = $"Lv. {newLevel}";
//         }

//         // Nếu bạn có làm bảng Popup chúc mừng, hãy bật nó lên và gán nội dung mở khóa vào
//         if (levelUpPopupPanel != null && unlockDescText != null)
//         {
//             unlockDescText.text = $"Chúc mừng bạn đạt cấp {newLevel}!\nĐã mở khóa: {unlockDesc}";
//             levelUpPopupPanel.SetActive(true);
//         }
//     }

//     // Hàm gắn vào nút "Đóng" (Close Button) trên Popup Lên cấp (nếu có)
//     public void CloseLevelUpPopup()
//     {
//         if (levelUpPopupPanel != null)
//         {
//             levelUpPopupPanel.SetActive(false);
//         }
//     }
// }