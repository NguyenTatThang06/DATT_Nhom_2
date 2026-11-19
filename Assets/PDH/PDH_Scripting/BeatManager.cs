using UnityEngine;
using UnityEngine.InputSystem;

public class BeatManager : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioSource backingTrack;

    [Header("Gameplay")]
    [SerializeField] private CircleSpawner circleSpawner;

    [Header("Beat Timeline")]
    [SerializeField] private float activationLeadTime = 0.5f;

    // Thời điểm từng beat tính từ lúc nhạc bắt đầu.
    // Các giá trị phải được sắp xếp tăng dần.
    // [SerializeField] private float[] beatTimes =
    // {
    //     0.186f, 0.792f, 1.398f, 2.004f, 2.610f,
    //     3.216f, 3.822f, 4.428f, 5.034f, 5.640f,
    //     6.246f, 6.852f, 7.458f, 8.065f, 8.671f,
    //     9.277f, 9.883f, 10.489f, 11.095f, 11.701f,
    //     12.307f, 12.913f, 13.519f, 14.125f, 14.731f,
    //     15.337f, 15.943f, 16.549f, 17.155f, 17.762f
    // };
    private float[] beatTimes =
    {
        0.186f, 0.792f, 1.398f, 2.004f, 2.610f,
        3.216f, 3.822f, 4.428f, 5.034f, 5.641f,
        6.247f, 6.853f, 7.459f, 8.065f, 8.671f,
        9.277f, 9.883f, 10.489f, 11.095f, 11.701f,
        12.307f, 12.913f, 13.519f, 14.125f, 14.731f,
        15.338f, 15.944f, 16.550f, 17.156f, 17.762f,
        18.368f, 18.974f, 19.580f, 20.186f, 20.792f,
        21.398f, 22.004f, 22.610f, 23.216f, 23.822f,
        24.428f, 25.034f, 25.641f, 26.247f, 26.853f,
        27.459f, 28.065f, 28.671f, 29.277f, 29.883f,
        30.489f, 31.095f, 31.701f, 32.307f, 32.913f,
        33.519f, 34.125f, 34.731f, 35.338f, 35.944f,
        36.550f, 37.156f, 37.762f, 38.368f, 38.974f,
        39.580f, 40.186f, 40.792f, 41.398f, 42.004f,
        42.610f, 43.216f, 43.822f, 44.428f, 45.034f,
        45.641f, 46.247f, 46.853f, 47.459f, 48.065f,
        48.671f, 49.277f, 49.883f, 50.489f, 51.095f,
        51.701f, 52.307f, 52.913f, 53.519f, 54.125f,
        54.731f, 55.338f, 55.944f, 56.550f, 57.156f,
        57.762f, 58.368f, 58.974f, 59.580f, 60.186f
    };

    private double musicStartDspTime;

    private int beatIndex = 0;

    private bool musicStarted;
    private bool circleActivated;

    private void Start()
    {
        if (backingTrack == null || circleSpawner == null)
        {
            Debug.LogError("BeatManager is missing references!");
            return;
        }

        if (beatTimes == null || beatTimes.Length == 0)
        {
            Debug.LogError("Beat Timeline is empty!");
            return;
        }

        // Kiểm tra các mốc beat có đúng thứ tự không.
        for (int i = 1; i < beatTimes.Length; i++)
        {
            if (beatTimes[i] <= beatTimes[i - 1])
            {
                Debug.LogError("Beat Times must be in ascending order!");
                return;
            }
        }

        circleSpawner.SpawnCircles();

        musicStartDspTime = AudioSettings.dspTime + 0.2;

        backingTrack.PlayScheduled(musicStartDspTime);

        musicStarted = true;

        Debug.Log("Beat Timeline Started!");
    }

    private void Update()
    {
        // SPACE = HIT
        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            circleSpawner.TryHitActiveCircle();
        }

        if (!musicStarted || beatIndex >= beatTimes.Length)
            return;
        
        if (!musicStarted || beatIndex >= beatTimes.Length)
            return;

        double currentTime = AudioSettings.dspTime;

        double currentBeatTime =
            musicStartDspTime + beatTimes[beatIndex];

        // Tính thời điểm kích hoạt circle.
        double activationTime =
            currentBeatTime - activationLeadTime;

        // Không cho lượt mới bắt đầu trước deadline của lượt trước.
        if (beatIndex > 0)
        {
            double previousBeatTime =
                musicStartDspTime + beatTimes[beatIndex - 1];

            activationTime = System.Math.Max(
                activationTime,
                previousBeatTime
            );
        }

        // Kích hoạt circle.
        if (!circleActivated && currentTime >= activationTime)
        {
            circleActivated = circleSpawner.ActivateRandomCircle();

            if (circleActivated)
            {
                Debug.Log("Beat " + (beatIndex + 1) + " activated successfully!");
            }
            else
            {
                Debug.LogWarning(
                    "Beat " + (beatIndex + 1) +
                    " FAILED TO ACTIVATE!"
                );
            }
        }

        // Đến deadline: nếu chưa click thì tính Miss.
        if (currentTime >= currentBeatTime)
        {
            if (circleActivated)
            {
                circleSpawner.MissActiveCircle();
            }
            else
            {
                Debug.LogWarning(
                    "Beat " + (beatIndex + 1) +
                    " reached deadline without an active circle!"
                );
            }

            Debug.Log("Beat " + (beatIndex + 1) + " deadline!");

            beatIndex++;

            circleActivated = false;

            if (beatIndex >= beatTimes.Length)
            {
                Debug.Log("Beat Timeline Completed!");
            }
        }
    }
}
