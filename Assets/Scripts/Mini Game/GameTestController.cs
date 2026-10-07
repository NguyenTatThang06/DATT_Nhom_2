using UnityEngine;
using System.Collections;
using TMPro; 

public class NoteSpawner : MonoBehaviour
{
    [Header("Gán các thành phần UI")]
    public GameObject noteTilePrefab; 
    public Transform[] lanes;         
    public TextMeshProUGUI countdownText; 
    
    [Header("Gán Nhạc")]
    public AudioSource audioSource;   

    [Header("Cấu hình Nhịp độ")]
    public float bpm = 120f;          
    public float spawnYPosition = 600f; 
    public float beatMultiplier = 1f; 

    private float secPerBeat;         
    private float nextSpawnTime;      
    private bool isGameActive = false; 

    void OnEnable() 
    {
        isGameActive = false;
        if (audioSource != null) 
        {
            audioSource.Stop(); 
        }
        StartCoroutine(CountdownRoutine());
    }

    IEnumerator CountdownRoutine()
    {
        if (countdownText != null) countdownText.gameObject.SetActive(false); 
        
        yield return new WaitForSeconds(2f); 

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
        secPerBeat = (60f / bpm) * beatMultiplier;
        nextSpawnTime = secPerBeat; 

        if (audioSource != null) audioSource.Play();
        isGameActive = true; 
    }

    void Update()
    {
        if (!isGameActive) return;

        if (audioSource != null && audioSource.isPlaying)
        {
            if (audioSource.time >= nextSpawnTime)
            {
                SpawnRandomNote();
                nextSpawnTime += secPerBeat;
            }
        }
    }

    void SpawnRandomNote()
    {
        if (lanes.Length == 0 || noteTilePrefab == null) return;
        int randomLaneIndex = Random.Range(0, lanes.Length);
        Transform selectedLane = lanes[randomLaneIndex];

        GameObject note = Instantiate(noteTilePrefab, selectedLane);
        RectTransform rect = note.GetComponent<RectTransform>();
        
        rect.localScale = Vector3.one;
        rect.anchoredPosition = new Vector2(0, spawnYPosition);

        NoteTile tileScript = note.GetComponent<NoteTile>();
        if (tileScript != null) tileScript.laneIndex = randomLaneIndex;
    }

    // --- HÀM MỚI: Gắn vào sự kiện OnClick của Nút Đóng (Close Button) ---
    public void CloseMiniGame()
    {
        // Tắt chính cái Panel này (Lệnh này sẽ tự động kích hoạt hàm OnDisable ở dưới)
        gameObject.SetActive(false);
    }

    void OnDisable()
    {
        if (audioSource != null) audioSource.Stop();
        isGameActive = false;
        
        // Ngắt bộ đếm ngược ngay lập tức
        StopAllCoroutines();

        // Dọn dẹp sạch sẽ nốt nhạc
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