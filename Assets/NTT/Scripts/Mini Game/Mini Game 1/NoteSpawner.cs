using UnityEngine;
using UnityEngine.UI; 
using System.Collections;
using System.Collections.Generic;
using TMPro; 

public class NoteSpawner : MonoBehaviour
{
    [Header("== DỮ LIỆU BÀI NHẠC (JSON BEATMAP) ==")]
    public SongData currentSong; 
    [Header("== DỮ LIỆU CÂY ĐANG TRỒNG ==")]
    public CropMinigameData currentCropData;

    [Header("Gán các thành phần UI")]
    public GameObject noteTilePrefab;       
    public GameObject swipeNotePrefab;      
    public Transform[] lanes;         
    public TextMeshProUGUI countdownText; 
    public Slider progressBar;              
    
    [Header("Audio Source")]
    public AudioSource audioSource;   

    [Header("Cấu hình Spawn")]
    public float spawnYPosition = 600f; 
    public float fallSpeed = 600f; 

    private bool isGameActive = false; 
    private List<SongNoteData> pendingNotes = new List<SongNoteData>(); 
    private float musicStartTime; 

    // TẠO POOL CHỨA NỐT TÁI SỬ DỤNG (CHỐNG LAG)
    private List<GameObject> shortNotePool = new List<GameObject>();
    private List<GameObject> longNotePool = new List<GameObject>();

    void Awake()
    {
        // ÉP CHẠY MƯỢT 60 FPS TRÊN MOBILE (BẮT BUỘC)
        Application.targetFrameRate = 60;
    }

    void OnEnable() 
    {
        if (MinigameBridge.SelectedCropData != null)
        {
            currentCropData = MinigameBridge.SelectedCropData;
        }

        isGameActive = false;
        if (audioSource != null) audioSource.Stop(); 
        if (progressBar != null) progressBar.value = 0; 
        
        DeactivateAllNotes();
        LoadBeatmapData();
        StartCoroutine(CountdownRoutine());
    }

    private void LoadBeatmapData()
    {
        if (currentSong == null) return;
        if (audioSource != null && currentSong.musicClip != null) audioSource.clip = currentSong.musicClip;

        pendingNotes.Clear();
        if (currentSong.noteChartJson != null)
        {
            SongBeatmapJsonData jsonData = JsonUtility.FromJson<SongBeatmapJsonData>(currentSong.noteChartJson.text);
            if (jsonData != null && jsonData.notes != null) pendingNotes.AddRange(jsonData.notes);
        }
        else
        {
            pendingNotes.AddRange(currentSong.notes);
        }
        pendingNotes.Sort((a, b) => a.hitTime.CompareTo(b.hitTime));
    }

    IEnumerator CountdownRoutine()
    {
        if (countdownText != null) countdownText.gameObject.SetActive(false); 
        yield return new WaitForSeconds(1f); 

        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(true); 
            countdownText.text = "3"; yield return new WaitForSeconds(1f); 
            countdownText.text = "2"; yield return new WaitForSeconds(1f);
            countdownText.text = "1"; yield return new WaitForSeconds(1f);
            countdownText.text = "Bắt đầu!"; yield return new WaitForSeconds(0.5f);
            countdownText.gameObject.SetActive(false); 
        }
        StartMusicAndSpawning();
    }

    void StartMusicAndSpawning()
    {
        if (audioSource != null) audioSource.Play();
        musicStartTime = Time.time;
        isGameActive = true; 
    }

    void Update()
    {
        if (!isGameActive || currentSong == null || audioSource == null) return;

        if (progressBar != null && audioSource.clip != null)
            progressBar.value = audioSource.time / audioSource.clip.length;

        float currentMusicTime = audioSource.time;
        float distanceToHitZone = Mathf.Abs(spawnYPosition - (-300f)); 
        float timeToFall = distanceToHitZone / fallSpeed;

        while (pendingNotes.Count > 0)
        {
            SongNoteData nextNote = pendingNotes[0];
            float requiredSpawnTime = nextNote.hitTime - timeToFall;

            if (currentMusicTime >= requiredSpawnTime)
            {
                SpawnNoteFromData(nextNote);
                pendingNotes.RemoveAt(0); 
            }
            else break; 
        }

        if (!audioSource.isPlaying && pendingNotes.Count == 0 && isGameActive)
        {
            isGameActive = false;
            if (RhythmInputManager.Instance != null) RhythmInputManager.Instance.EvaluateAndApplyBuff();
            Invoke("CloseMiniGame", 2f);
        }
    }

    // THUẬT TOÁN TÁI SỬ DỤNG NỐT NHẠC
    private GameObject GetPooledNote(bool isLongNote, Transform parent)
    {
        List<GameObject> pool = isLongNote ? longNotePool : shortNotePool;
        GameObject prefab = isLongNote ? swipeNotePrefab : noteTilePrefab;

        foreach (GameObject note in pool)
        {
            if (note != null && !note.activeInHierarchy)
            {
                note.transform.SetParent(parent);
                note.SetActive(true);
                return note;
            }
        }

        GameObject newNote = Instantiate(prefab, parent);
        pool.Add(newNote);
        return newNote;
    }

    private void SpawnNoteFromData(SongNoteData data)
    {
        if (data.lane < 0 || data.lane >= lanes.Length) return;
        Transform selectedLane = lanes[data.lane];

        GameObject note = GetPooledNote(data.isLongNote, selectedLane);
        RectTransform rect = note.GetComponent<RectTransform>();
        rect.localScale = Vector3.one;
        rect.anchoredPosition = new Vector2(0, spawnYPosition);

        if (data.isLongNote)
        {
            SwipeNoteTile swipeScript = note.GetComponent<SwipeNoteTile>();
            if (swipeScript != null)
            {
                swipeScript.laneIndex = data.lane;
                swipeScript.fallSpeed = fallSpeed; 
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, fallSpeed * data.duration);

                // ==========================================
                // ĐÃ SỬA: NẠP ICON CON SÂU DÀI VÀO NOTE TILE
                // ==========================================
                if (currentCropData != null && currentCropData.longNoteIcons != null && currentCropData.longNoteIcons.Length > 0)
                {
                    // Lấy hình ảnh con sâu dài ở vị trí số 0 (hoặc Random nếu bro có nhiều hình)
                    swipeScript.Setup(currentCropData.longNoteIcons[0]);
                }
            }
        }
        else
        {
            NoteTile normalScript = note.GetComponent<NoteTile>();
            if (normalScript != null)
            {
                normalScript.laneIndex = data.lane;
                normalScript.fallSpeed = fallSpeed; 
                if (currentCropData != null) normalScript.SetupIcon(currentCropData.shortNoteIcons);
            }
        }
    }

    private void DeactivateAllNotes()
    {
        foreach (GameObject note in shortNotePool) if (note != null) note.SetActive(false);
        foreach (GameObject note in longNotePool) if (note != null) note.SetActive(false);
    }

    public void CloseMiniGame()
    {
        // Load lại Scene Nông trại (Điền đúng tên Scene Farm của bro)
        UnityEngine.SceneManagement.SceneManager.LoadScene("NH2");
    }

    void OnDisable()
    {
        if (audioSource != null) audioSource.Stop();
        isGameActive = false;
        StopAllCoroutines();
        DeactivateAllNotes(); // Chỉ giấu đi, tuyệt đối không Destroy
    }
}