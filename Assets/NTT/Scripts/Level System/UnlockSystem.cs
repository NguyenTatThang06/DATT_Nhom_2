// using UnityEngine;

// public class UnlockSystem : MonoBehaviour
// {
//     private void Start()
//     {
//         if (ProgressionManager.Instance != null)
//         {
//             ProgressionManager.Instance.OnLevelUp += HandleLevelUpUnlock;
//         }
//     }

//     private void OnDestroy()
//     {
//         if (ProgressionManager.Instance != null)
//         {
//             ProgressionManager.Instance.OnLevelUp -= HandleLevelUpUnlock;
//         }
//     }

//     /// <summary>
//     /// Hàm này được tự động gọi mỗi khi người chơi thăng cấp
//     /// </summary>
//     private void HandleLevelUpUnlock(int newLevel, string unlockDescription)
//     {
//         Debug.Log($"[UnlockSystem] Xử lý mở khóa nội dung cho Level {newLevel}");
//         Debug.Log($"[UI Popup] Hiển thị bảng chúc mừng: '{unlockDescription}'");

//         // Tùy theo cấp độ, bạn có thể kích hoạt các logic tương ứng tại đây:
//         switch (newLevel)
//         {
//             case 2:
//                 // Ví dụ: Gọi hàm mở rộng 2 ô đất trồng
//                 // FarmingPlotManager.Instance.UnlockNewPlots(2);
//                 break;
//             case 3:
//                 // Ví dụ: Kích hoạt chuồng gà
//                 // LivestockManager.Instance.UnlockChickenCoop();
//                 break;
//             case 5:
//                 // Ví dụ: Mở khóa máy xay bột
//                 // MachineManager.Instance.UnlockMachine("Mill");
//                 break;
//             default:
//                 break;
//         }
//     }
// }