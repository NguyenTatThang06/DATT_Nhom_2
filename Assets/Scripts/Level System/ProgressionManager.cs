using UnityEngine;

public class ProgressionManager : MonoBehaviour
{
    public static ProgressionManager Instance;

    [Header("Dữ liệu người chơi")]
    public PlayerData playerData;

    // --- CÁC SỰ KIỆN (EVENTS) ĐỂ SAU NÀY UI GẮN VÀO NGHE ---
    // 1. Sự kiện khi XP thay đổi (Truyền vào: XP hiện tại, XP tối đa của cấp đó)
    public delegate void ExpChangedHandler(int currentExp, int maxExp);
    public event ExpChangedHandler OnExpChanged;

    // 2. Sự kiện khi lên cấp (Truyền vào: Level mới)
    public delegate void LevelUpHandler(int newLevel);
    public event LevelUpHandler OnLevelUp;

    private void Awake()
    {
        // Đảm bảo chỉ có 1 ProgressionManager tồn tại trong game
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // Tải dữ liệu khi khởi động game
        LoadGameData();
    }

    private void Start()
    {
        // Gọi một lần đầu game để "nhá hàng" dữ liệu cũ cho các hệ thống (nếu có UI đăng ký sau)
        NotifyUI();
    }

    /// <summary>
    /// Hàm chính dùng để cộng Kinh nghiệm (XP) từ các hoạt động trong game (ví dụ: thu hoạch cây)
    /// </summary>
    public void AddExp(int amount)
    {
        if (amount <= 0) return;

        playerData.currentExp += amount;
        Debug.Log($"[Progression] Nhận được {amount} XP. Tổng XP hiện tại: {playerData.currentExp}/{playerData.maxExpForNextLevel}");

        // Kiểm tra xem có đủ điều kiện lên cấp không (dùng vòng lặp while đề phòng 1 lần nhận quá nhiều XP lên mấy cấp liền)
        CheckLevelUp();

        // Bắn sự kiện cập nhật XP
        NotifyUI();

        // Lưu game ngay sau khi thay đổi tiến trình
        SaveGameData();
    }

    private void CheckLevelUp()
    {
        while (playerData.currentExp >= playerData.maxExpForNextLevel)
        {
            playerData.currentExp -= playerData.maxExpForNextLevel;
            playerData.currentLevel++;

            // Tăng độ khó: Mỗi cấp tiếp theo yêu cầu số XP tăng thêm 25% (hoặc bạn có thể tùy chỉnh công thức)
            playerData.maxExpForNextLevel = Mathf.RoundToInt(playerData.maxExpForNextLevel * 1.25f);

            Debug.Log($"🎉 CHÚC MỪNG! Đã lên Level {playerData.currentLevel}!");

            // Bắn sự kiện lên cấp để các hệ thống khác (UnlockSystem, UI Popup Level Up) nhận diện
            OnLevelUp?.Invoke(playerData.currentLevel);
        }
    }

    /// <summary>
    /// Hàm ép buộc bắn lại sự kiện để UI cập nhật khi vừa mở game hoặc vừa gắn script UI vào
    /// </summary>
    public void NotifyUI()
    {
        OnExpChanged?.Invoke(playerData.currentExp, playerData.maxExpForNextLevel);
    }

    // --- HỆ THỐNG LƯU TRỮ CỤC BỘ (LOCAL SAVE/LOAD JSON) ---
    public void SaveGameData()
    {
        string json = JsonUtility.ToJson(playerData, true);
        System.IO.File.WriteAllText(Application.persistentDataPath + "/player_save.json", json);
        // Debug.Log("Đã lưu dữ liệu game vào: " + Application.persistentDataPath);
    }

    public void LoadGameData()
    {
        string path = Application.persistentDataPath + "/player_save.json";
        if (System.IO.File.Exists(path))
        {
            string json = System.IO.File.ReadAllText(path);
            playerData = JsonUtility.FromJson<PlayerData>(json);
            Debug.Log($"Đã tải dữ liệu thành công. Level hiện tại: {playerData.currentLevel}");
        }
        else
        {
            playerData = new PlayerData(); // Khởi tạo dữ liệu mặc định mới tinh
            SaveGameData();
            Debug.Log("Không tìm thấy file save cũ, đã tạo file save mới mặc định.");
        }
    }
}