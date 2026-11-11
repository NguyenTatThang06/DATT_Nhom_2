using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class MiniGame6Manager : MonoBehaviour
{
    [Header("Dữ liệu Bản Phổ")]
    public List<MusicSheetData> availableSheets;
    private MusicSheetData currentSheet;

    [Header("UI - Top Panel")]
    public Transform noteContainer;
    public GameObject notePrefab;
    public Slider timeSlider;
    public GameObject[] lifeIcons;

    [Header("UI - Summary Panel")]
    public GameObject summaryPanel;
    public TextMeshProUGUI resultText;

    // ================= THÊM MỚI PHẦN ÂM THANH =================
    [Header("Âm thanh & Hiệu ứng (SFX)")]
    [Tooltip("Kéo 2 AudioSource vào đây (1 cái phát nhạc Win, 1 cái phát tiếng bấm nốt)")]
    public AudioSource musicSource; 
    public AudioSource sfxSource;   

    [Header("Âm Thanh Gốc 2 Hàng (Tự Động Pitch 5 Nốt)")]
    [Tooltip("File âm thanh dùng cho Hàng 1 (Nút 0-4)")]
    public AudioClip row1Clip; 
    [Tooltip("File âm thanh dùng cho Hàng 2 (Nút 5-9)")]
    public AudioClip row2Clip; 

    [Tooltip("Âm thanh khi bấm sai nốt (Tè tò)")]
    public AudioClip wrongNoteSound;
    
    // Tần số Pitch chuẩn nhạc lý cho 5 nốt: Đồ (0), Rê (+2), Mi (+4), Pha (+5), Sol (+7 semitones)
    private readonly float[] notePitches = new float[] { 1.0f, 1.1225f, 1.2599f, 1.3348f, 1.4983f };
    // ==========================================================

    [Header("Tên Scene Nông Trại")]
    public string farmSceneName = "Farm_Scene";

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
        if (availableSheets.Count == 0) return;
        currentSheet = availableSheets[Random.Range(0, availableSheets.Count)];
        
        timeRemaining = currentSheet.timeLimit;
        if (timeSlider) timeSlider.maxValue = currentSheet.timeLimit;

        foreach (Transform child in noteContainer) Destroy(child.gameObject);
        spawnedNotes.Clear();

        for (int i = 0; i < currentSheet.noteSequence.Length; i++)
        {
            GameObject noteObj = Instantiate(notePrefab, noteContainer);
            spawnedNotes.Add(noteObj.GetComponent<Image>());

            int noteValue = currentSheet.noteSequence[i];
            
            TextMeshProUGUI tmpText = noteObj.GetComponentInChildren<TextMeshProUGUI>();
            if (tmpText != null) tmpText.text = noteValue.ToString();
        }
        
        ResetTurn();
        isGameActive = true;
    }

    private void Update()
    {
        if (!isGameActive) return;

        timeRemaining -= Time.deltaTime;
        if (timeSlider) timeSlider.value = timeRemaining;

        if (timeRemaining <= 0)
        {
            TakeDamage("Hết giờ!");
        }
    }

    // Hàm tự động tính toán và ép Pitch
    private void PlayPitchedSound(int buttonID)
    {
        if (sfxSource == null) return;

        // Phím 0-4 dùng clip Hàng 1, phím 5-9 dùng clip Hàng 2
        AudioClip baseClip = (buttonID < 5) ? row1Clip : row2Clip;
        int noteIndex = buttonID % 5; // Quy đổi vị trí phím về nốt từ 0 đến 4

        if (baseClip != null)
        {
            sfxSource.pitch = notePitches[noteIndex]; // Ép cao độ theo nốt nhạc
            sfxSource.PlayOneShot(baseClip);
        }
    }

    public void OnInputButtonPressed(int buttonID)
    {
        if (!isGameActive) return;

        // PHÁT ÂM THANH NỐT NHẠC
        PlayPitchedSound(buttonID);

        if (buttonID == currentSheet.noteSequence[currentNoteIndex])
        {
            spawnedNotes[currentNoteIndex].color = Color.green;
            currentNoteIndex++;

            if (currentNoteIndex >= currentSheet.noteSequence.Length)
            {
                StartCoroutine(WinSequenceCoroutine());
            }
        }
        else
        {
            // PHÁT ÂM THANH BẤM SAI
            if (sfxSource != null && wrongNoteSound != null)
            {
                sfxSource.pitch = 1.0f; // Trả pitch về mặc định trước khi phát tiếng sai
                sfxSource.PlayOneShot(wrongNoteSound);
            }
            TakeDamage("Bấm sai nốt!");
        }
    }

    private void TakeDamage(string reason)
    {
        currentLives--;
        UpdateLivesUI();

        if (currentLives <= 0) LoseGame();
        else ResetTurn();
    }

    private void ResetTurn()
    {
        currentNoteIndex = 0;
        timeRemaining = currentSheet.timeLimit;
        foreach (var note in spawnedNotes) note.color = Color.white;
    }

    private void UpdateLivesUI()
    {
        for (int i = 0; i < lifeIcons.Length; i++)
        {
            lifeIcons[i].SetActive(i < currentLives);
        }
    }

    private IEnumerator WinSequenceCoroutine()
    {
        isGameActive = false; 
        Minigame6Bridge.lastGame6Result = true; 
        
        if (currentSheet.victoryMusic != null && musicSource != null)
        {
            musicSource.PlayOneShot(currentSheet.victoryMusic);
            yield return new WaitForSeconds(currentSheet.victoryMusic.length);
        }
        else
        {
            yield return new WaitForSeconds(2f);
        }

        ShowSummary("VƯỢT QUA STRESS!\nVật nuôi được tăng tốc sản xuất.");
    }

    private void LoseGame()
    {
        isGameActive = false; 
        Minigame6Bridge.lastGame6Result = false; 
        ShowSummary("THẤT BẠI!\nVật nuôi đang rơi vào trầm cảm...");
    }

    private void ShowSummary(string message)
    {
        summaryPanel.SetActive(true);
        if (resultText) resultText.text = message;
    }

    public void Btn_ReturnToFarm()
    {
        Minigame6Bridge.isReturningFromGame6 = true;
        SceneManager.LoadScene(farmSceneName);
    }
}