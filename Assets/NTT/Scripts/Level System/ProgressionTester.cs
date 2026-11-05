// using UnityEngine;
// using UnityEngine.InputSystem; 

// public class ProgressionTester : MonoBehaviour
// {
//     private void Start()
//     {
//         if (ProgressionManager.Instance != null)
//         {
//             ProgressionManager.Instance.OnLevelUp += HandleOnLevelUp;
//             ProgressionManager.Instance.OnExpChanged += HandleOnExpChanged;
//         }
//     }

//     private void OnDestroy()
//     {
//         if (ProgressionManager.Instance != null)
//         {
//             ProgressionManager.Instance.OnLevelUp -= HandleOnLevelUp;
//             ProgressionManager.Instance.OnExpChanged -= HandleOnExpChanged;
//         }
//     }

//     private void Update()
//     {
//         // Kiểm tra an toàn xem bàn phím đã kết nối chưa để tránh lỗi null
//         if (Keyboard.current == null) return;

//         // Nhấn phím SPACE để giả lập nhận 45 XP
//         if (Keyboard.current.spaceKey.wasPressedThisFrame)
//         {
//             if (ProgressionManager.Instance != null)
//             {
//                 ProgressionManager.Instance.AddExp(45);
//             }
//         }

//         // Nhấn phím R để RESET DỮ LIỆU về lại Level 1 ban đầu
//         if (Keyboard.current.rKey.wasPressedThisFrame)
//         {
//             if (ProgressionManager.Instance != null)
//             {
//                 ProgressionManager.Instance.ResetGameData();
//                 Debug.Log("🔄 Đã kích hoạt Reset qua phím R!");
//             }
//         }
//     }

//     private void HandleOnLevelUp(int newLevel, string unlockDesc)
//     {
//         Debug.Log($"[UI MOCKUP] 🔔 Popup thông báo: 'Chúc mừng bạn đạt Level {newLevel}!' | Mở khóa: {unlockDesc}");
//     }

//     private void HandleOnExpChanged(int currentExp, int maxExp)
//     {
//         float progress = (float)currentExp / maxExp * 100f;
//         Debug.Log($"[UI MOCKUP] 📊 Thanh XP Slider: {currentExp} / {maxExp} ({progress:F1}%)");
//     }
// }