using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.UI;

public class MusicMiniGameUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Transform keyContainer;
    [SerializeField] private GameObject noteButtonPrefab;

    [Header("Icons & Phím Hiển Thị")]
    public Sprite[] noteIcons = new Sprite[7]; // Kéo 7 ảnh icon xanh ngọc (Do -> Si) vào đây
    public string[] keyDisplayNames = { "Q", "W", "E", "R", "T", "Y", "U" }; // Tên phím hiện ở ô vuông nhỏ

    [Header("Challenge Mode")]
    public SongData currentChallengeSong; // Bài nhạc thử thách hiện tại
    private int currentStepIndex = 0;     // Nốt đang cần bấm
    private bool isChallengeMode = false;

    [Header("Test Auto-Start Song")]
    public SongData testSong; // Kéo file SongData test vào đây nếu muốn tự chạy khi Play

    private string[] noteNames = { "do", "re", "mi", "fa", "sol", "la", "si" };
    private List<NoteButtonUI> spawnedNoteButtons = new List<NoteButtonUI>();

    // Mảng phím bấm trên bàn phím (Hỗ trợ cả hàng QWERTYU, ASDFGHJ, và dãy số 1234567)
    private readonly Key[] primaryKeys = { Key.Q, Key.W, Key.E, Key.R, Key.T, Key.Y, Key.U };
    private readonly Key[] secondaryKeys = { Key.A, Key.S, Key.D, Key.F, Key.G, Key.H, Key.J };
    private readonly Key[] numberKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7 };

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

        // Vòng lặp kiểm tra phím bấm cực sạch gọn
        for (int i = 0; i < 7; i++)
        {
            if (Keyboard.current[primaryKeys[i]].wasPressedThisFrame ||
                Keyboard.current[secondaryKeys[i]].wasPressedThisFrame ||
                Keyboard.current[numberKeys[i]].wasPressedThisFrame)
            {
                triggeredIndex = i;
                break;
            }
        }

        if (triggeredIndex >= 0 && triggeredIndex < spawnedNoteButtons.Count)
        {
            ProcessPlayerInput(triggeredIndex);
        }
    }

    // ================== LOGIC THỬ THÁCH ================== //

    public void StartChallenge(SongData song)
    {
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
    /// Hàm này xử lý khi người chơi bấm nút (bằng chuột hoặc bàn phím)
    /// </summary>
    public void ProcessPlayerInput(int noteIndex)
    {
        // 1. Phát âm thanh và hiệu ứng
        spawnedNoteButtons[noteIndex].PlayThisNote();

        // 2. Kiểm tra chuỗi bài nhạc trong chế độ thử thách
        if (isChallengeMode && currentChallengeSong != null)
        {
            if (noteIndex == currentChallengeSong.noteSequence[currentStepIndex])
            {
                // Bấm ĐÚNG nốt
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
                // Bấm SAI -> Reset lại nốt đầu tiên
                Debug.Log("❌ Bấm sai nốt! Thử lại từ đầu nhé.");
                currentStepIndex = 0;
                HighlightNextNote();
            }
        }
    }

    private void HighlightNextNote()
    {
        // Tắt highlight của toàn bộ nút
        for (int i = 0; i < spawnedNoteButtons.Count; i++)
        {
            spawnedNoteButtons[i].GetComponent<Image>().color = Color.white;
        }

        // Bật sáng nốt tiếp theo cần bấm (Xanh lá)
        if (isChallengeMode && currentStepIndex < currentChallengeSong.noteSequence.Count)
        {
            int nextNoteIndex = currentChallengeSong.noteSequence[currentStepIndex];
            spawnedNoteButtons[nextNoteIndex].GetComponent<Image>().color = new Color(0.5f, 1f, 0.5f);
        }
    }

    private void CompleteChallenge()
    {
        isChallengeMode = false;
        
        // Trả màu các nút về bình thường
        for (int i = 0; i < spawnedNoteButtons.Count; i++)
        {
            spawnedNoteButtons[i].GetComponent<Image>().color = Color.white;
        }

        Debug.Log($"🎉 Chúc mừng! Đã hoàn thành bản nhạc {currentChallengeSong.songName}");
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
                // Lấy Icon và Tên phím tương ứng
                Sprite icon = (noteIcons != null && i < noteIcons.Length) ? noteIcons[i] : null;
                string keyName = (keyDisplayNames != null && i < keyDisplayNames.Length) ? keyDisplayNames[i] : "";

                noteUI.SetupNote(i, noteNames[i], keyName, icon);
                
                // Gán sự kiện click chuột
                int capturedIndex = i; 
                buttonObj.GetComponent<Button>().onClick.RemoveAllListeners();
                buttonObj.GetComponent<Button>().onClick.AddListener(() => ProcessPlayerInput(capturedIndex));
                
                spawnedNoteButtons.Add(noteUI);
            }
        }
    }
}