
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(AudioSource))]
public class GlobalMusicManager : MonoBehaviour
{
    [Serializable]
    public class SceneMusicPlaylist
    {
        [Header("Scene Name")]
        public string sceneName;

        [Header("Music Tracks")]
        public List<AudioClip> tracks = new List<AudioClip>();

        // Danh sách thứ tự phát nhạc đã được xáo trộn.
        [NonSerialized]
        private List<int> shuffleBag;

        // Bài đã phát gần nhất trong playlist này.
        [NonSerialized]
        private int lastPlayedIndex = -1;

        public AudioClip GetNextTrack()
        {
            if (tracks == null || tracks.Count == 0)
                return null;

            // Chỉ lấy các clip hợp lệ.
            List<int> validIndexes = new List<int>();

            for (int i = 0; i < tracks.Count; i++)
            {
                if (tracks[i] != null)
                {
                    validIndexes.Add(i);
                }
            }

            if (validIndexes.Count == 0)
                return null;

            // Khi đã phát hết một vòng, tạo vòng xáo trộn mới.
            if (shuffleBag == null || shuffleBag.Count == 0)
            {
                shuffleBag = new List<int>();

                for (int i = 0; i < validIndexes.Count; i++)
                {
                    int index = validIndexes[i];

                    // Tránh chọn lại bài vừa phát ở đầu vòng mới.
                    if (validIndexes.Count > 1 &&
                        index == lastPlayedIndex)
                    {
                        continue;
                    }

                    shuffleBag.Add(index);
                }

                // Xáo trộn bằng Fisher-Yates.
                for (int i = shuffleBag.Count - 1; i > 0; i--)
                {
                    int randomIndex = UnityEngine.Random.Range(0, i + 1);

                    int temp = shuffleBag[i];
                    shuffleBag[i] = shuffleBag[randomIndex];
                    shuffleBag[randomIndex] = temp;
                }
            }

            if (shuffleBag.Count == 0)
                return null;

            int nextIndex = shuffleBag[0];

            shuffleBag.RemoveAt(0);

            lastPlayedIndex = nextIndex;

            return tracks[nextIndex];
        }
    }

    private static GlobalMusicManager instance;

    [Header("Music Settings")]
    [SerializeField]
    private List<SceneMusicPlaylist> scenePlaylists =
        new List<SceneMusicPlaylist>();

    [Range(0f, 1f)]
    [SerializeField]
    private float musicVolume = 0.25f;

    [Header("Audio Source")]
    [SerializeField]
    private AudioSource audioSource;

    private SceneMusicPlaylist activePlaylist;

    private string activeSceneName;

    private bool isMusicEnabled = true;

    private bool missingAudioSourceWarningShown;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        instance = null;
    }

    private void Awake()
    {
        // Chỉ duy trì một Music Manager trong toàn bộ game.
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        DontDestroyOnLoad(gameObject);

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (audioSource == null)
        {
            Debug.LogError(
                "GlobalMusicManager: Không tìm thấy AudioSource.",
                this
            );

            return;
        }

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.dopplerLevel = 0f;
        audioSource.volume = musicVolume;
        audioSource.priority = 0;

        // Theo dõi sự kiện chuyển Scene.
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        // Đảm bảo nhạc của Scene khởi đầu được phát.
        // Tránh phát hai lần nếu sceneLoaded đã được gọi trước đó.
        if (string.IsNullOrEmpty(activeSceneName))
        {
            ApplySceneMusic(SceneManager.GetActiveScene().name);
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (instance == this)
        {
            instance = null;
        }
    }

    private void Update()
    {
        if (!isMusicEnabled || activePlaylist == null)
            return;

        if (audioSource == null)
            return;

        // Khi bài hiện tại phát xong, tự chọn bài tiếp theo.
        if (audioSource.clip != null && !audioSource.isPlaying)
        {
            PlayNextTrack();
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Chỉ xử lý khi Scene vừa tải thực sự là Scene đang active.
        Scene activeScene = SceneManager.GetActiveScene();

        if (scene.handle != activeScene.handle)
            return;

        ApplySceneMusic(scene.name);
    }

    private void ApplySceneMusic(string sceneName)
    {
        activeSceneName = sceneName;

        activePlaylist = FindPlaylist(sceneName);

        // Scene không có playlist: dừng nhạc nền chung.
        if (activePlaylist == null)
        {
            StopMusic();
            return;
        }

        if (!isMusicEnabled)
            return;

        // Mỗi lần vào Scene được cho phép, chọn bài tiếp theo.
        PlayNextTrack();
    }

    private SceneMusicPlaylist FindPlaylist(string sceneName)
    {
        if (scenePlaylists == null)
            return null;

        foreach (SceneMusicPlaylist playlist in scenePlaylists)
        {
            if (playlist == null ||
                string.IsNullOrWhiteSpace(playlist.sceneName))
            {
                continue;
            }

            if (string.Equals(
                playlist.sceneName.Trim(),
                sceneName,
                StringComparison.Ordinal))
            {
                return playlist;
            }
        }

        return null;
    }

    private void PlayNextTrack()
    {
        if (!isMusicEnabled ||
            activePlaylist == null ||
            audioSource == null)
        {
            return;
        }

        AudioClip nextClip = activePlaylist.GetNextTrack();

        if (nextClip == null)
        {
            StopMusic();
            return;
        }

        audioSource.Stop();

        audioSource.clip = nextClip;
        audioSource.loop = false;
        audioSource.volume = musicVolume;

        audioSource.Play();

        Debug.Log(
            "GlobalMusicManager: Đang phát nhạc - " + nextClip.name
        );
    }

    private void StopMusic()
    {
        if (audioSource == null)
            return;

        audioSource.Stop();
        audioSource.clip = null;
    }

    // Có thể gọi từ nút Play nếu nút đó bắt đầu lượt chơi
    // nhưng không chuyển sang Scene khác.
    public void PlayNewTrackForCurrentScene()
    {
        string currentScene = SceneManager.GetActiveScene().name;

        if (activeSceneName != currentScene)
        {
            ApplySceneMusic(currentScene);
            return;
        }

        if (activePlaylist == null)
        {
            Debug.LogWarning(
                "GlobalMusicManager: Scene hiện tại chưa được cấu hình playlist.",
                this
            );

            return;
        }

        PlayNextTrack();
    }

    // Dùng khi muốn tắt nhạc nền chung.
    public void DisableMusic()
    {
        isMusicEnabled = false;
        StopMusic();
    }

    // Bật lại nhạc nền chung.
    public void EnableMusic()
    {
        isMusicEnabled = true;

        string currentScene = SceneManager.GetActiveScene().name;

        ApplySceneMusic(currentScene);
    }

    // Thay đổi âm lượng khi cần.
    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);

        if (audioSource != null)
        {
            audioSource.volume = musicVolume;
        }
    }
}
