using UnityEngine;

public class MinigameLauncher : MonoBehaviour
{
    [Header("== LIÊN KẾT MINIGAME ==")]
    public GameObject minigamePanel; // Kéo Panel chứa Minigame vào đây
    public NoteSpawner noteSpawner;  // Kéo Object có NoteSpawner vào đây

    // Bật Singleton để dễ gọi từ mọi nơi mà không cần kéo thả lằng nhằng
    public static MinigameLauncher Instance;

    void Awake()
    {
        if (Instance == null) Instance = this;
    }

    // Hàm này sẽ được gọi khi bro bấm nút trồng 1 cây bất kỳ
    public void LaunchMinigame(CropMinigameData seedData)
    {
        if (noteSpawner != null)
        {
            // 1. Bơm Data của cây vừa chọn vào NoteSpawner
            noteSpawner.currentCropData = seedData;
            Debug.Log($"[LAUNCHER] Đã nạp Data cây: {seedData.cropName}");
        }

        if (minigamePanel != null)
        {
            // 2. Mở Minigame lên
            minigamePanel.SetActive(true);
        }
    }
}