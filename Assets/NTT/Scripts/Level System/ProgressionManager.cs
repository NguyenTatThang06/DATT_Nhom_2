// using UnityEngine;

// public class ProgressionManager : MonoBehaviour
// {
//     public static ProgressionManager Instance;

//     [Header("Cấu hình Database")]
//     public LevelDatabase levelDatabase; 

//     [Header("Dữ liệu người chơi hiện tại")]
//     public PlayerData playerData;

//     // --- SỰ KIỆN (EVENTS) ---
//     public delegate void ExpChangedHandler(int currentExp, int maxExp);
//     public event ExpChangedHandler OnExpChanged;

//     public delegate void LevelUpHandler(int newLevel, string unlockDesc);
//     public event LevelUpHandler OnLevelUp;

//     private void Awake()
//     {
//         if (Instance == null)
//         {
//             Instance = this;
//             DontDestroyOnLoad(gameObject);
//         }
//         else
//         {
//             Destroy(gameObject);
//             return;
//         }

//         LoadGameData();
//     }

//     private void Start()
//     {
//         UpdateMaxExpForCurrentLevel();
//         NotifyUI();
//     }

//     public void AddExp(int amount)
//     {
//         if (amount <= 0) return;

//         playerData.currentExp += amount;
//         Debug.Log($"[Progression] Nhận {amount} XP. Tổng XP: {playerData.currentExp}/{playerData.maxExpForNextLevel}");

//         CheckLevelUp();
//         NotifyUI();
//         SaveGameData();
//     }

//     private void CheckLevelUp()
//     {
//         LevelData currentLevelData = levelDatabase.GetLevelData(playerData.currentLevel);
        
//         while (currentLevelData != null && playerData.currentExp >= playerData.maxExpForNextLevel)
//         {
//             playerData.currentExp -= playerData.maxExpForNextLevel;
//             playerData.currentLevel++;

//             LevelData nextLevelData = levelDatabase.GetLevelData(playerData.currentLevel);
            
//             string unlockDesc = "";
//             if (nextLevelData != null)
//             {
//                 playerData.maxExpForNextLevel = nextLevelData.expRequiredToNextLevel;
//                 unlockDesc = nextLevelData.unlockDescription;
//             }
//             else
//             {
//                 playerData.maxExpForNextLevel = Mathf.RoundToInt(playerData.maxExpForNextLevel * 1.25f);
//                 unlockDesc = "Đã đạt cấp độ tối đa hiện tại của phiên bản game!";
//             }

//             Debug.Log($"🎉 LÊN CẤP! Level mới: {playerData.currentLevel}. Mở khóa: {unlockDesc}");
//             OnLevelUp?.Invoke(playerData.currentLevel, unlockDesc);

//             currentLevelData = nextLevelData;
//         }
//     }

//     private void UpdateMaxExpForCurrentLevel()
//     {
//         if (levelDatabase != null)
//         {
//             LevelData data = levelDatabase.GetLevelData(playerData.currentLevel);
//             if (data != null && data.expRequiredToNextLevel > 0)
//             {
//                 playerData.maxExpForNextLevel = data.expRequiredToNextLevel;
//             }
//         }
//     }

//     public void NotifyUI()
//     {
//         OnExpChanged?.Invoke(playerData.currentExp, playerData.maxExpForNextLevel);
//     }

//     // --- SAVE / LOAD LOCAL JSON ---
//     public void SaveGameData()
//     {
//         string json = JsonUtility.ToJson(playerData, true);
//         System.IO.File.WriteAllText(Application.persistentDataPath + "/player_save.json", json);
//     }

//     public void LoadGameData()
//     {
//         string path = Application.persistentDataPath + "/player_save.json";
//         if (System.IO.File.Exists(path))
//         {
//             string json = System.IO.File.ReadAllText(path);
//             playerData = JsonUtility.FromJson<PlayerData>(json);
//         }
//         else
//         {
//             playerData = new PlayerData();
//             SaveGameData();
//         }
//     }

//     // --- HÀM RESET DỮ LIỆU ĐÃ BỊ THIẾU TRƯỚC ĐÓ ---
//     public void ResetGameData()
//     {
//         string path = Application.persistentDataPath + "/player_save.json";
//         if (System.IO.File.Exists(path))
//         {
//             System.IO.File.Delete(path);
//             Debug.Log("🗑️ Đã xóa file save cũ trên ổ đĩa!");
//         }

//         playerData = new PlayerData();
//         SaveGameData();
//         UpdateMaxExpForCurrentLevel();
//         NotifyUI();
        
//         Debug.Log("🔄 Đã Reset game về Level 1 thành công!");
//     }

//     [ContextMenu("Reset Game Data (Xóa file save)")]
//     public void ResetGameDataFromInspector()
//     {
//         ResetGameData();
//     }
// }