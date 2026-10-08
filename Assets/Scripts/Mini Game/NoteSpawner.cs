using UnityEngine;
using UnityEngine.UI; 
using System.Collections;
using TMPro; 

public class NoteSpawner : MonoBehaviour
{
    [Header("Gán các thành phần UI")]
    public GameObject noteTilePrefab;       // Nốt bấm thường
    public GameObject swipeNotePrefab;      // Nốt vuốt
    public Transform[] lanes;         
    public TextMeshProUGUI countdownText; 
    public Slider progressBar;              // Thanh Slider
    
    [Header("Gán Nhạc")]
    public AudioSource audioSource;   

    [Header("Cấu hình Nhịp độ & Spawn")]
    public float bpm = 120f;          
    public float spawnYPosition = 600f; 
    public float beatMultiplier = 1f; 
    
    [Range(0f, 1f)]
    [Tooltip("Tỷ lệ xuất hiện nốt vuốt (0.2 = 20%)")]
    public float swipeChance = 0.2f;        

    private float secPerBeat;         
    private float nextSpawnTime;      
    private bool isGameActive = false; 

    void OnEnable() 
    {
        isGameActive = false;
        if (audioSource != null) audioSource.Stop(); 
        
        if (progressBar != null) progressBar.value = 0; 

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

    private int lastLaneIndex = -1; 

    void Update()
    {
        if (!isGameActive) return;

        if (audioSource != null && audioSource.isPlaying)
        {
            if (progressBar != null && audioSource.clip != null)
            {
                progressBar.value = audioSource.time / audioSource.clip.length;
            }

            // GỌI HÀM SINH NỐT (Thời gian chờ đẻ nốt kế tiếp đã được tính toán bên trong hàm này)
            if (audioSource.time >= nextSpawnTime)
            {
                SpawnRandomNote();
            }
        }
    }

    void SpawnRandomNote()
    {
        if (lanes.Length == 0) return;
        
        // 1. Chống trùng làn liên tiếp
        int randomLaneIndex = Random.Range(0, lanes.Length);
        while (randomLaneIndex == lastLaneIndex)
        {
            randomLaneIndex = Random.Range(0, lanes.Length);
        }
        lastLaneIndex = randomLaneIndex; 

        Transform selectedLane = lanes[randomLaneIndex];

        // 2. Random chọn nốt thường hoặc vuốt
        GameObject prefabToSpawn = noteTilePrefab; 
        if (swipeNotePrefab != null && Random.value < swipeChance)
        {
            prefabToSpawn = swipeNotePrefab; 
        }

        if (prefabToSpawn == null) return;

        // 3. Sinh nốt ra màn hình
        GameObject note = Instantiate(prefabToSpawn, selectedLane);
        RectTransform rect = note.GetComponent<RectTransform>();
        rect.localScale = Vector3.one;
        rect.anchoredPosition = new Vector2(0, spawnYPosition);

        // 4. KIỂM TRA TỐC ĐỘ RƠI THỰC TẾ & GÁN LÀN
        float currentFallSpeed = 600f; // Mặc định nếu không tìm thấy script
        
        SwipeNoteTile swipeScript = note.GetComponent<SwipeNoteTile>();
        if (swipeScript != null) 
        {
            swipeScript.laneIndex = randomLaneIndex;
            currentFallSpeed = swipeScript.fallSpeed;
        }
        else
        {
            NoteTile normalScript = note.GetComponent<NoteTile>();
            if (normalScript != null) 
            {
                normalScript.laneIndex = randomLaneIndex;
                currentFallSpeed = normalScript.fallSpeed; 
            }
        }

        // 5. CƠ CHẾ "NÍN ĐẺ" CHỜ NỐT DÀI
        // Tính thời gian để cái nốt vừa đẻ trôi qua hết
        float noteDuration = rect.rect.height / currentFallSpeed;
        
        // Khoảng trống an toàn giữa đuôi nốt cũ và đầu nốt mới
        float spacingGapTime = 0.1f; 

        // Lấy thời gian nào LÂU HƠN giữa nhịp bài hát và thời gian trôi của nốt
        float delayTime = Mathf.Max(secPerBeat, noteDuration + spacingGapTime);

        // Chốt mốc thời gian đẻ nốt kế tiếp
        nextSpawnTime = audioSource.time + delayTime;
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