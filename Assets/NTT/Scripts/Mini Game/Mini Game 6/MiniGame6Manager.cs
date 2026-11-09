using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class MiniGame6Manager : MonoBehaviour
{
    [Header("Dữ liệu Bản Phổ (Kéo các MusicSheetData vào đây)")]
    public List<MusicSheetData> availableSheets;
    private MusicSheetData currentSheet;

    [Header("UI - Top Panel")]
    public Transform noteContainer; // Kéo GameObject chứa Layout Group (chứa nốt nhạc) vào
    public GameObject notePrefab;   // Prefab 1 nốt nhạc (UI Image chứa Text/TMP bên trong)
    public Slider timeSlider;       // Thanh đếm thời gian
    public GameObject[] lifeIcons;  // Kéo 3 cái icon trái tim vào đây

    [Header("UI - Summary Panel")]
    public GameObject summaryPanel; // Bảng tổng kết (ẩn lúc mới chơi)
    public TextMeshProUGUI resultText;         // Hiển thị chữ Thắng/Thua

    [Header("Âm thanh")]
    public AudioSource audioSource; // Gắn 1 AudioSource để phát nhạc lúc Win

    [Header("Tên Scene Nông Trại")]
    public string farmSceneName = "Farm_Scene"; // Đổi đúng tên Scene Nông Trại của bro

    private List<Image> spawnedNotes = new List<Image>();
    private int currentNoteIndex = 0;
    private int currentLives = 3;
    private float timeRemaining;
    private bool isGameActive = false;

    private void Start()
    {
        summaryPanel.SetActive(false);
        LoadRandomSheet();
    }

    private void LoadRandomSheet()
    {
        // Chọn ngẫu nhiên 1 bài nhạc
        if (availableSheets.Count == 0) return;
        currentSheet = availableSheets[Random.Range(0, availableSheets.Count)];
        
        // Setup Thời gian
        timeRemaining = currentSheet.timeLimit;
        if (timeSlider) timeSlider.maxValue = currentSheet.timeLimit;

        // Sinh các nốt nhạc lên UI
        foreach (Transform child in noteContainer) Destroy(child.gameObject);
        spawnedNotes.Clear();

        for (int i = 0; i < currentSheet.noteSequence.Length; i++)
        {
            GameObject noteObj = Instantiate(notePrefab, noteContainer);
            spawnedNotes.Add(noteObj.GetComponent<Image>());

            // HIỂN THỊ SỐ NỐT NHẠC LÊN PREFAB
            int noteValue = currentSheet.noteSequence[i];
            
            TextMeshProUGUI tmpText = noteObj.GetComponentInChildren<TextMeshProUGUI>();
            if (tmpText != null)
            {
                tmpText.text = noteValue.ToString();
            }
            else
            {
                Text legacyText = noteObj.GetComponentInChildren<Text>();
                if (legacyText != null)
                {
                    legacyText.text = noteValue.ToString();
                }
            }
        }
        
        ResetTurn();
        isGameActive = true;
    }

    private void Update()
    {
        if (!isGameActive) return;

        // Trừ thời gian
        timeRemaining -= Time.deltaTime;
        if (timeSlider) timeSlider.value = timeRemaining;

        if (timeRemaining <= 0)
        {
            TakeDamage("Hết giờ!");
        }
    }

    // ==========================================
    // HÀM NÀY GẮN VÀO 10 NÚT BẤM (0 TỚI 9)
    // ==========================================
    public void OnInputButtonPressed(int buttonID)
    {
        if (!isGameActive) return;

        // So sánh nút vừa bấm với nốt mẫu
        if (buttonID == currentSheet.noteSequence[currentNoteIndex])
        {
            // BẤM ĐÚNG
            spawnedNotes[currentNoteIndex].color = Color.green; // Nốt chuyển xanh lá
            currentNoteIndex++; // Chuyển sang chờ nốt tiếp theo

            // Nếu gõ xong nốt cuối cùng -> THẮNG
            if (currentNoteIndex >= currentSheet.noteSequence.Length)
            {
                StartCoroutine(WinSequenceCoroutine());
            }
        }
        else
        {
            // BẤM SAI
            TakeDamage("Bấm sai nốt!");
        }
    }

    private void TakeDamage(string reason)
    {
        Debug.Log($"[Minigame6] Trừ 1 mạng do: {reason}");
        currentLives--;
        UpdateLivesUI();

        if (currentLives <= 0)
        {
            LoseGame();
        }
        else
        {
            ResetTurn(); // Bắt gõ lại từ đầu
        }
    }

    private void ResetTurn()
    {
        currentNoteIndex = 0;
        timeRemaining = currentSheet.timeLimit; // Hồi lại thời gian
        
        // Trả màu các nốt về trắng
        foreach (var note in spawnedNotes) note.color = Color.white;
    }

    private void UpdateLivesUI()
    {
        for (int i = 0; i < lifeIcons.Length; i++)
        {
            lifeIcons[i].SetActive(i < currentLives);
        }
    }

    // ==========================================
    // ENDGAME FLOW (THẮNG / THUA)
    // ==========================================
    private IEnumerator WinSequenceCoroutine()
    {
        isGameActive = false; // KHÓA PHÍM, dừng Timer
        Minigame6Bridge.lastGame6Result = true; // Lưu kết quả thắng
        
        // Phát đoạn nhạc 10-15s đã cài trong ScriptableObject
        if (currentSheet.victoryMusic != null && audioSource != null)
        {
            audioSource.PlayOneShot(currentSheet.victoryMusic);
            Debug.Log("[Minigame6] Đang phát nhạc chiến thắng...");
            yield return new WaitForSeconds(currentSheet.victoryMusic.length);
        }
        else
        {
            yield return new WaitForSeconds(2f); // Dự phòng nếu quên gắn nhạc
        }

        ShowSummary("VƯỢT QUA STRESS!\nVật nuôi được tăng tốc sản xuất.");
    }

    private void LoseGame()
    {
        isGameActive = false; // KHÓA PHÍM
        Minigame6Bridge.lastGame6Result = false; // Lưu kết quả thua
        ShowSummary("THẤT BẠI!\nVật nuôi đang rơi vào trầm cảm...");
    }

    private void ShowSummary(string message)
    {
        summaryPanel.SetActive(true);
        if (resultText) resultText.text = message;
    }

    // Gắn vào nút "Quay Về" ở bảng Tổng Kết
    public void Btn_ReturnToFarm()
    {
        Minigame6Bridge.isReturningFromGame6 = true;
        SceneManager.LoadScene(farmSceneName);
    }
}