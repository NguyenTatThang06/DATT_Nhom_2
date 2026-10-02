using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.UI;

public class MusicMiniGameUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Transform keyContainer;
    [SerializeField] private GameObject noteButtonPrefab;

    [Header("Challenge Mode")]
    public SongData currentChallengeSong; // Bài nhạc thử thách hiện tại
    private int currentStepIndex = 0;     // Nốt đang cần bấm
    private bool isChallengeMode = false;

    [Header("Test Auto-Start Song")]
    public SongData testSong; // Kéo file SongData (ví dụ: KhucCaGoiMua) vào đây trên Inspector

    private string[] noteNames = { "Do", "Re", "Mi", "Fa", "Sol", "La", "Si" };
    private List<NoteButtonUI> spawnedNoteButtons = new List<NoteButtonUI>();

    // Đổi chữ "Start" thành "Awake"
    private void Awake()
    {
        GenerateInstrumentUI();

        if (testSong != null)
        {
            StartChallenge(testSong);
        }
    }
    private void Update()
    {
        if (Keyboard.current == null) return;

        int triggeredIndex = -1;

        if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame) triggeredIndex = 0;
        else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame) triggeredIndex = 1;
        else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame) triggeredIndex = 2;
        else if (Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame) triggeredIndex = 3;
        else if (Keyboard.current.digit5Key.wasPressedThisFrame || Keyboard.current.gKey.wasPressedThisFrame) triggeredIndex = 4;
        else if (Keyboard.current.digit6Key.wasPressedThisFrame || Keyboard.current.hKey.wasPressedThisFrame) triggeredIndex = 5;
        else if (Keyboard.current.digit7Key.wasPressedThisFrame || Keyboard.current.jKey.wasPressedThisFrame) triggeredIndex = 6;

        if (triggeredIndex >= 0 && triggeredIndex < spawnedNoteButtons.Count)
        {
            // Thay vì gọi PlayThisNote trực tiếp, ta đưa qua hàm kiểm tra
            ProcessPlayerInput(triggeredIndex);
        }
    }

    // ================== LOGIC THỬ THÁCH ================== //

    public void StartChallenge(SongData song)
    {
        // THÊM DÒNG NÀY ĐỂ FIX LỖI:
        // Đảm bảo các nút nốt nhạc đã được sinh ra trước khi chạy thử thách
        if (spawnedNoteButtons.Count == 0)
        {
            GenerateInstrumentUI();
        }

        currentChallengeSong = song;
        currentStepIndex = 0;
        isChallengeMode = true;
        HighlightNextNote();
        Debug.Log($"Bắt đầu thử thách: {song.songName}");
    }

    /// <summary>
    /// Hàm này được gọi khi người chơi bấm phím (chuột hoặc bàn phím)
    /// </summary>
    public void ProcessPlayerInput(int noteIndex)
    {
        // 1. Vẫn phát âm thanh và hiệu ứng nốt bình thường
        spawnedNoteButtons[noteIndex].PlayThisNote();

        // 2. Kiểm tra chuỗi bài nhạc nếu đang trong chế độ thử thách
        if (isChallengeMode && currentChallengeSong != null)
        {
            if (noteIndex == currentChallengeSong.noteSequence[currentStepIndex])
            {
                // Bấm ĐÚNG nốt yêu cầu
                currentStepIndex++;

                if (currentStepIndex >= currentChallengeSong.noteSequence.Count)
                {
                    CompleteChallenge();
                }
                else
                {
                    HighlightNextNote();
                }
            }
            else
            {
                // Bấm SAI -> Reset lại từ đầu bài nhạc
                Debug.Log("❌ Bấm sai nốt! Thử lại từ đầu nhé.");
                currentStepIndex = 0;
                HighlightNextNote();
            }
        }
    }

    private void HighlightNextNote()
    {
        // Tắt highlight của toàn bộ các nốt
        for (int i = 0; i < spawnedNoteButtons.Count; i++)
        {
            spawnedNoteButtons[i].GetComponent<Image>().color = Color.white;
        }

        // Bật sáng nốt tiếp theo cần bấm (Ví dụ: Đổi màu xanh lá nhạt)
        if (isChallengeMode && currentStepIndex < currentChallengeSong.noteSequence.Count)
        {
            int nextNoteIndex = currentChallengeSong.noteSequence[currentStepIndex];
            spawnedNoteButtons[nextNoteIndex].GetComponent<Image>().color = new Color(0.5f, 1f, 0.5f);
        }
    }

    private void CompleteChallenge()
    {
        isChallengeMode = false;
        
        // Trả các nút về màu trắng
        for (int i = 0; i < spawnedNoteButtons.Count; i++)
            spawnedNoteButtons[i].GetComponent<Image>().color = Color.white;

        Debug.Log($"🎉 Chúc mừng! Đã hoàn thành bản nhạc {currentChallengeSong.songName}");
        
        // Tích hợp logic phần thưởng: Đổi thời tiết (Mưa), sinh ra vật phẩm, v.v...
        // FarmManager.Instance.ChangeWeather(WeatherType.Rain);
    }

    // ===================================================== //

    private void GenerateInstrumentUI()
    {
        if (keyContainer == null || noteButtonPrefab == null) return;
        foreach (Transform child in keyContainer) Destroy(child.gameObject);
        spawnedNoteButtons.Clear();

        for (int i = 0; i < 7; i++)
        {
            GameObject buttonObj = Instantiate(noteButtonPrefab, keyContainer);
            NoteButtonUI noteUI = buttonObj.GetComponent<NoteButtonUI>();
            if (noteUI != null)
            {
                noteUI.SetupNote(i, noteNames[i]);
                
                // Liên kết sự kiện OnClick của chuột với hệ thống kiểm tra mới
                int capturedIndex = i; 
                buttonObj.GetComponent<Button>().onClick.RemoveAllListeners();
                buttonObj.GetComponent<Button>().onClick.AddListener(() => ProcessPlayerInput(capturedIndex));
                
                spawnedNoteButtons.Add(noteUI);
            }
        }
    }
}