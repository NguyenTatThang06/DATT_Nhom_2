
using UnityEngine;

public class FarmWeatherAudioController : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource dayBirdsSource;
    [SerializeField] private AudioSource nightCricketsSource;
    [SerializeField] private AudioSource rainSource;

    [Header("Target Volumes")]
    [Range(0f, 1f)]
    [SerializeField] private float dayBirdsVolume = 0.35f;

    [Range(0f, 1f)]
    [SerializeField] private float nightCricketsVolume = 0.30f;

    [Range(0f, 1f)]
    [SerializeField] private float rainVolume = 0.45f;

    [Tooltip("Âm lượng côn trùng khi ban đêm có mưa.")]
    [Range(0f, 1f)]
    [SerializeField] private float nightInsectsUnderRainVolume = 0.10f;

    [Header("Fade Settings")]
    [Min(0.01f)]
    [SerializeField] private float fadeSpeed = 0.8f;

    private void Awake()
    {
        PrepareAudioSource(dayBirdsSource, "Day Birds");
        PrepareAudioSource(nightCricketsSource, "Night Crickets");
        PrepareAudioSource(rainSource, "Rain");
    }

    private void OnEnable()
    {
        StartAudioSource(dayBirdsSource);
        StartAudioSource(nightCricketsSource);
        StartAudioSource(rainSource);
    }

    private void Update()
    {
        // Chờ hệ thống thời tiết khởi tạo xong.
        if (!FarmWeatherController.IsWeatherStateReady)
            return;

        bool isRaining =
            FarmWeatherController.IsCurrentlyRaining;

        bool isNight =
            FarmWeatherController.IsCurrentlyNight;

        float targetDayVolume = 0f;
        float targetNightVolume = 0f;
        float targetRainVolume = 0f;

        if (isRaining)
        {
            // Trời mưa: mưa là âm thanh chính.
            targetRainVolume = rainVolume;

            // Nếu đang là ban đêm, giữ tiếng côn trùng nhỏ
            // phía sau tiếng mưa.
            if (isNight)
            {
                targetNightVolume =
                    nightInsectsUnderRainVolume;
            }
        }
        else if (isNight)
        {
            // Ban đêm, không mưa.
            targetNightVolume = nightCricketsVolume;
        }
        else
        {
            // Ban ngày, không mưa.
            targetDayVolume = dayBirdsVolume;
        }

        // Chuyển âm lượng mượt mà thay vì bật/tắt đột ngột.
        FadeAudioSource(dayBirdsSource, targetDayVolume);
        FadeAudioSource(nightCricketsSource, targetNightVolume);
        FadeAudioSource(rainSource, targetRainVolume);
    }

    private void PrepareAudioSource(
        AudioSource source,
        string sourceName)
    {
        if (source == null)
        {
            Debug.LogWarning(
                $"FarmWeatherAudioController: " +
                $"Chưa gán AudioSource {sourceName}.",
                this
            );

            return;
        }

        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        source.volume = 0f;

        if (source.clip == null)
        {
            Debug.LogWarning(
                $"FarmWeatherAudioController: " +
                $"AudioSource {sourceName} chưa có AudioClip.",
                this
            );
        }
    }

    private void StartAudioSource(AudioSource source)
    {
        if (source == null || source.clip == null)
            return;

        if (!source.isPlaying)
        {
            source.volume = 0f;
            source.Play();
        }
    }

    private void FadeAudioSource(
        AudioSource source,
        float targetVolume)
    {
        if (source == null || source.clip == null)
            return;

        source.volume = Mathf.MoveTowards(
            source.volume,
            targetVolume,
            fadeSpeed * Time.unscaledDeltaTime
        );
    }

    private void OnDisable()
    {
        StopAudioSource(dayBirdsSource);
        StopAudioSource(nightCricketsSource);
        StopAudioSource(rainSource);
    }

    private void StopAudioSource(AudioSource source)
    {
        if (source == null)
            return;

        source.Stop();
        source.volume = 0f;
    }
}
