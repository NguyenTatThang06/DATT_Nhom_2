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
    public float fallSpeed = 600f; // Tốc độ rơi chung

    private bool isGameActive = false; 
    private List<SongNoteData> pendingNotes = new List<SongNoteData>(); 
    private float musicStartTime; 

    void OnEnable() 
    {
        isGameActive = false;
        if (audioSource != null) audioSource.Stop(); 
        if (progressBar != null) progressBar.value = 0; 
        
        LoadBeatmapData();
        StartCoroutine(CountdownRoutine());
    }

    private void LoadBeatmapData()
    {
        if (currentSong == null)
        {
            Debug.LogError("[LỖI] Chưa gán file SongData cho NoteSpawner!");
            return;
        }

        if (audioSource != null && currentSong.musicClip != null)
        {
            audioSource.clip = currentSong.musicClip;
        }

        pendingNotes.Clear();
        
        if (currentSong.noteChartJson != null)
        {
            SongBeatmapJsonData jsonData = JsonUtility.FromJson<SongBeatmapJsonData>(currentSong.noteChartJson.text);
            if (jsonData != null && jsonData.notes != null)
            {
                pendingNotes.AddRange(jsonData.notes);
            }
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
            countdownText.text = "3";
            yield return new WaitForSeconds(1f); 
            countdownText.text = "2";
            yield return new WaitForSeconds(1f);
            countdownText.text = "1";
            yield return new WaitForSeconds(1f);
            countdownText.text = "Bắt đầu!";
            yield return new WaitForSeconds(0.5f);
            countdownText.gameObject.SetActive(false); 
        }
        StartMusicAndSpawning();
    }

    void StartMusicAndSpawning()
    {
        if (audioSource != null) audioSource.Play();
        
        float audioOffset = 0.0f; 
        musicStartTime = Time.time + audioOffset;
        isGameActive = true; 
    }

    void Update()
    {
        if (!isGameActive || currentSong == null || audioSource == null) return;

        if (progressBar != null && audioSource.clip != null)
        {
            progressBar.value = audioSource.time / audioSource.clip.length;
        }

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
            else
            {
                break; 
            }
        }

        // KHI BÀI NHẠC KẾT THÚC -> TRAO BUFF CHO NÔNG TRẠI
        if (!audioSource.isPlaying && pendingNotes.Count == 0 && isGameActive)
        {
            isGameActive = false;

            if (RhythmInputManager.Instance != null)
            {
                RhythmInputManager.Instance.EvaluateAndApplyBuff();
            }

            Invoke("CloseMiniGame", 2f);
        }
    }

    private void SpawnNoteFromData(SongNoteData data)
    {
        if (data.lane < 0 || data.lane >= lanes.Length) return;
        Transform selectedLane = lanes[data.lane];

        GameObject prefabToSpawn = data.isLongNote ? swipeNotePrefab : noteTilePrefab;
        if (prefabToSpawn == null) return;

        GameObject note = Instantiate(prefabToSpawn, selectedLane);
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
                float noteHeight = fallSpeed * data.duration;
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, noteHeight);
            }
        }
        else
        {
            NoteTile normalScript = note.GetComponent<NoteTile>();
            if (normalScript != null)
            {
                normalScript.laneIndex = data.lane;
                normalScript.fallSpeed = fallSpeed; 

                // CHỖ NÀY ĐANG BỊ THIẾU: Cần truyền mảng Icon từ Data cây vào script của Nốt
                if (currentCropData != null)
                {
                    normalScript.SetupIcon(currentCropData.shortNoteIcons);
                }
            }
        }
    }

    public void CloseMiniGame()
    {
        gameObject.SetActive(false);
    }

    void OnDisable()
    {
        if (audioSource != null) audioSource.Stop();
        isGameActive = false;
        StopAllCoroutines();

        if (lanes != null)
        {
            foreach (Transform lane in lanes)
            {
                if (lane != null)
                {
                    for (int i = lane.childCount - 1; i >= 0; i--)
                    {
                        Transform child = lane.GetChild(i);
                        if (child != null) Destroy(child.gameObject);
                    }
                }
            }
        }
    }
}