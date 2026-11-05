// using System.Collections.Generic;
// using UnityEngine;

// [CreateAssetMenu(fileName = "LevelDatabase", menuName = "MelodyFarm/Level Database")]
// public class LevelDatabase : ScriptableObject
// {
//     [Header("Danh sách cấu hình các Level trong game")]
//     public List<LevelData> levels = new List<LevelData>();

//     /// <summary>
//     /// Lấy thông tin cấu hình của một level cụ thể
//     /// </summary>
//     public LevelData GetLevelData(int targetLevel)
//     {
//         // Vì Level bắt đầu từ 1, index trong list bắt đầu từ 0 (Level 1 nằm ở index 0)
//         int index = targetLevel - 1;
//         if (index >= 0 && index < levels.Count)
//         {
//             return levels[index];
//         }
//         return null; // Trả về null nếu vượt quá mức Max Level được tạo cấu hình
//     }
// }