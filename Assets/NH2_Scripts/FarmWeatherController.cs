
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Random = UnityEngine.Random;

public class FarmWeatherController : MonoBehaviour
{
[Header("Lighting")]

[Header("Street Lights")]
[SerializeField] private GameObject[] streetLightEffects;

[SerializeField] private bool streetLightsOnDuringRain = true;


    private enum RainForecastType
    {
        None,
        Light,
        Medium,
        AllDay
    }

    [Header("Weather UI")]
    [SerializeField] private RectTransform rainArea;
    [SerializeField] private Image darknessOverlay;
    [SerializeField] private Image[] cloudImages;
    [SerializeField] private Image rainDropPrefab;

    [Header("Weather Indicator UI")]
    [SerializeField] private Image sunIcon;
    [SerializeField] private Image rainCloudIcon;
    [SerializeField] private TMP_Text weatherNameText;
    [SerializeField] private TMP_Text weatherTimerText;

    [Header("Day / Night Indicator UI")]
    [SerializeField] private Image dayIcon;
    [SerializeField] private Image nightIcon;
    [SerializeField] private TMP_Text timeOfDayText;
    [SerializeField] private TMP_Text timeOfDayTimerText;

    [Header("Day / Night Cycle")]
    [Tooltip("Tắt để bắt đầu game vào ban ngày.")]
    [SerializeField] private bool nightOnStart = false;

    [Min(0.1f)]
    [SerializeField] private float dayDurationMinutes = 4f;

    [Min(0.1f)]
    [SerializeField] private float nightDurationMinutes = 4f;

    [Header("Random Weather Forecast")]
    [Range(0, 100)]
    [SerializeField] private int rainChancePercent = 60;

    [Tooltip("Các trọng số tương đối khi game đã quyết định có mưa.")]
    [Min(0)]
    [SerializeField] private int lightRainWeight = 50;

    [Min(0)]
    [SerializeField] private int mediumRainWeight = 35;

    [Min(0)]
    [SerializeField] private int allDayRainWeight = 15;

    [Header("Light Rain Duration")]
    [Min(0.1f)]
    [SerializeField] private float lightRainMinMinutes = 0.5f;

    [Min(0.1f)]
    [SerializeField] private float lightRainMaxMinutes = 1.5f;

    [Header("Medium Rain Duration")]
    [Min(0.1f)]
    [SerializeField] private float mediumRainMinMinutes = 2f;

    [Min(0.1f)]
    [SerializeField] private float mediumRainMaxMinutes = 4f;

    [Header("Rain Start Timing")]
    [Range(0f, 0.9f)]
    [SerializeField] private float minRainStartDelayFraction = 0.1f;

    [Range(0.1f, 0.95f)]
    [SerializeField] private float maxRainStartDelayFraction = 0.25f;

    [Header("Lighting")]
    [Range(0f, 0.8f)]
    [SerializeField] private float darknessAlpha = 0.18f;

    [Range(0f, 0.8f)]
    [SerializeField] private float nightDarknessAlpha = 0.38f;

    [Range(0f, 0.8f)]
    [SerializeField] private float nightRainDarknessAlpha = 0.50f;

    [Header("Rain Appearance")]
    [Min(0)]
    [SerializeField] private int rainDropCount = 100;

    [Header("Rain Movement")]
    [SerializeField] private Vector2 fallSpeedRange =
        new Vector2(650f, 1100f);

    [SerializeField] private Vector2 dropWidthRange =
        new Vector2(2f, 5f);

    [SerializeField] private Vector2 dropHeightRange =
        new Vector2(18f, 34f);

    [SerializeField] private float horizontalDrift = -55f;

    private class RainDrop
    {
        public Image image;
        public float speed;
    }

    private readonly List<RainDrop> rainDrops =
        new List<RainDrop>();

    private bool isRaining;
    private bool isNight;
    private bool isInitialized;

    // Controller hiện tại trong Scene nông trại.
    private static FarmWeatherController activeInstance;

    // Chu kỳ ngày / đêm.
    private static bool dayNightCycleInitialized;
    private static bool sessionIsNight;
    private static double nextDayNightChangeAt;

    private static double dayDurationSeconds = 240d;
    private static double nightDurationSeconds = 240d;

    // Các thuộc tính chỉ đọc để hệ thống âm thanh truy cập.
public static bool IsWeatherStateReady =>
    weatherCycleInitialized && dayNightCycleInitialized;

public static bool IsCurrentlyRaining =>
    sessionIsRaining;

public static bool IsCurrentlyNight =>
    sessionIsNight;

    // Dự báo thời tiết.
    private static bool weatherCycleInitialized;
    private static bool sessionIsRaining;
    private static bool allDayRainActive;
    private static bool forcedClearUntilNextPeriod;

    private static RainForecastType currentForecastType =
        RainForecastType.None;

    private static double rainStartsAt;
    private static double rainEndsAt;

    private static bool weatherClockPaused;
private static double weatherClockPausedAt;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeState()
    {
        activeInstance = null;

        dayNightCycleInitialized = false;
        sessionIsNight = false;
        nextDayNightChangeAt = 0d;

        dayDurationSeconds = 240d;
        nightDurationSeconds = 240d;

        weatherCycleInitialized = false;
        sessionIsRaining = false;
        allDayRainActive = false;
        forcedClearUntilNextPeriod = false;

        currentForecastType = RainForecastType.None;
        rainStartsAt = 0d;
        rainEndsAt = 0d;

        weatherClockPaused = false;
weatherClockPausedAt = 0d;

    }

    /// <summary>
    /// false: kết thúc mưa ngay và giữ trời quang
    /// đến khi bắt đầu buổi ngày/đêm tiếp theo.
    /// true: bắt đầu mưa ngay, tối đa đến hết buổi hiện tại.
    /// </summary>
    public static void SetSessionRain(bool raining)
    {
        double now = Time.timeAsDouble;

        weatherCycleInitialized = true;
        allDayRainActive = false;

        if (raining)
        {
            forcedClearUntilNextPeriod = false;
            currentForecastType = RainForecastType.Medium;

            sessionIsRaining = true;
            rainStartsAt = now;

            rainEndsAt = nextDayNightChangeAt > now
                ? nextDayNightChangeAt
                : now + 60d;
        }
        else
        {
            forcedClearUntilNextPeriod = true;
            currentForecastType = RainForecastType.None;

            sessionIsRaining = false;
            rainStartsAt = 0d;
            rainEndsAt = 0d;
        }

        if (activeInstance != null)
        {
            activeInstance.ApplyWeatherVisuals(sessionIsRaining);
            activeInstance.UpdateStatusPanels();
        }
    }

    /// <summary>
    /// Dành cho chức năng khác nếu sau này cần ép ban ngày/ban đêm.
    /// Việc ép chuyển giai đoạn sẽ tạo dự báo mới.
    /// </summary>
    public static void SetSessionNight(bool night)
    {
        sessionIsNight = night;
        dayNightCycleInitialized = true;

        double now = Time.timeAsDouble;

        nextDayNightChangeAt = now
            + GetCurrentDayNightDurationSeconds();

        if (activeInstance != null)
        {
            activeInstance.BeginNewPeriodForecast(now);
            activeInstance.ApplyDayNightVisuals(sessionIsNight);
            activeInstance.ApplyWeatherVisuals(sessionIsRaining);
            activeInstance.UpdateStatusPanels();
        }
    }

    
public static void PauseWeatherClock()
{
    if (weatherClockPaused)
        return;

    weatherClockPaused = true;
    weatherClockPausedAt = Time.timeAsDouble;

    Debug.Log("Weather: Đã tạm dừng đồng hồ ngày/đêm và dự báo mưa.");
}

public static void ResumeWeatherClock()
{
    if (!weatherClockPaused)
        return;

    double now = Time.timeAsDouble;
    double pausedDuration = Math.Max(
        0d,
        now - weatherClockPausedAt
    );

    // Giữ nguyên thời gian còn lại của chu kỳ ngày/đêm.
    if (nextDayNightChangeAt > 0d)
        nextDayNightChangeAt += pausedDuration;

    // Giữ nguyên thời điểm bắt đầu và kết thúc mưa dự báo.
    if (rainStartsAt > 0d)
        rainStartsAt += pausedDuration;

    if (rainEndsAt > 0d)
        rainEndsAt += pausedDuration;

    weatherClockPaused = false;
    weatherClockPausedAt = 0d;

    Debug.Log("Weather: Tiếp tục đồng hồ ngày/đêm và dự báo mưa.");
}


    private IEnumerator Start()
    {
        activeInstance = this;

        yield return null;
        Canvas.ForceUpdateCanvases();

        if (rainArea == null)
        {
            Debug.LogError(
                "FarmWeatherController: Chưa gán Rain Area."
            );
            yield break;
        }

        dayDurationSeconds =
            Math.Max(1d, dayDurationMinutes * 60d);

        nightDurationSeconds =
            Math.Max(1d, nightDurationMinutes * 60d);
        
        ResumeWeatherClock();

        double now = Time.timeAsDouble;

        if (!dayNightCycleInitialized)
        {
            sessionIsNight = nightOnStart;
            dayNightCycleInitialized = true;

            nextDayNightChangeAt = now
                + GetCurrentDayNightDurationSeconds();
        }
        else
        {
            AdvanceDayNightCycleIfNeeded();
        }

        if (!weatherCycleInitialized)
        {
            BeginNewPeriodForecast(now);
        }
        else
        {
            UpdateRainForecastState(Time.timeAsDouble);
        }

        CreateRainDrops();

        isInitialized = true;

        ApplyWeatherVisuals(sessionIsRaining);
        ApplyDayNightVisuals(sessionIsNight);
        UpdateStatusPanels();
    }

    private void Update()
    {
        if (!isInitialized || weatherClockPaused)
    return;

        AdvanceDayNightCycleIfNeeded();

        UpdateRainForecastState(Time.timeAsDouble);

        if (isRaining != sessionIsRaining)
        {
            ApplyWeatherVisuals(sessionIsRaining);
        }

        if (isNight != sessionIsNight)
        {
            ApplyDayNightVisuals(sessionIsNight);
        }

        if (isRaining)
        {
            UpdateRainDrops();
        }

        UpdateStatusPanels();
    }

    private static double GetCurrentDayNightDurationSeconds()
    {
        return sessionIsNight
            ? Math.Max(1d, nightDurationSeconds)
            : Math.Max(1d, dayDurationSeconds);
    }

private void AdvanceDayNightCycleIfNeeded()    {
        if (!dayNightCycleInitialized ||
            nextDayNightChangeAt <= 0d)
        {
            return;
        }

        double now = Time.timeAsDouble;
        int safetyCounter = 0;

        while (now >= nextDayNightChangeAt &&
               safetyCounter < 1000)
        {
            double boundaryTime = nextDayNightChangeAt;
            bool wasNight = sessionIsNight;

            sessionIsNight = !sessionIsNight;

            nextDayNightChangeAt = boundaryTime
                + GetCurrentDayNightDurationSeconds();

            if (allDayRainActive)
            {
                // Mưa đặc biệt kết thúc khi trời sáng trở lại.
                if (wasNight && !sessionIsNight)
                {
                    allDayRainActive = false;
                    sessionIsRaining = false;

                    currentForecastType =
                        RainForecastType.None;

                    forcedClearUntilNextPeriod = true;

                    rainStartsAt = 0d;
                    rainEndsAt = 0d;
                }

                // Nếu chuyển từ ngày sang đêm,
                // mưa đặc biệt vẫn tiếp tục.
            }
            else
            {
                BeginNewPeriodForecast(boundaryTime);
            }

            safetyCounter++;
        }
    }

    private void BeginNewPeriodForecast(double periodStartTime)
    {
        weatherCycleInitialized = true;

        forcedClearUntilNextPeriod = false;
        allDayRainActive = false;

        currentForecastType = RainForecastType.None;
        sessionIsRaining = false;

        rainStartsAt = 0d;
        rainEndsAt = 0d;

        int chance = Mathf.Clamp(rainChancePercent, 0, 100);

        // Không mưa trong buổi này.
        if (Random.Range(0, 100) >= chance)
        {
            return;
        }

        currentForecastType = ChooseRainForecast();

        // Mưa đặc biệt: bắt đầu ngay và kéo dài đến bình minh.
        if (currentForecastType == RainForecastType.AllDay)
        {
            allDayRainActive = true;
            sessionIsRaining = true;

            rainStartsAt = periodStartTime;
            rainEndsAt = 0d;

            return;
        }

        // Mưa nhẹ và mưa vừa có thời điểm bắt đầu ngẫu nhiên.
        double periodEndTime = nextDayNightChangeAt;

        double periodDuration = Math.Max(
            0.1d,
            periodEndTime - periodStartTime
        );

        float minDelay = Mathf.Clamp(
            minRainStartDelayFraction,
            0f,
            0.9f
        );

        float maxDelay = Mathf.Clamp(
            maxRainStartDelayFraction,
            minDelay,
            0.95f
        );

        float delayFraction = Random.Range(
            minDelay,
            maxDelay
        );

        rainStartsAt = periodStartTime
            + periodDuration * delayFraction;

        double availableSeconds =
            periodEndTime - rainStartsAt;

        if (availableSeconds <= 0d)
        {
            currentForecastType = RainForecastType.None;
            return;
        }

        float minMinutes;
        float maxMinutes;

        if (currentForecastType == RainForecastType.Light)
        {
            minMinutes = Mathf.Max(0.1f, lightRainMinMinutes);
            maxMinutes = Mathf.Max(minMinutes, lightRainMaxMinutes);
        }
        else
        {
            minMinutes = Mathf.Max(0.1f, mediumRainMinMinutes);
            maxMinutes = Mathf.Max(minMinutes, mediumRainMaxMinutes);
        }

        double durationSeconds =
            Random.Range(minMinutes, maxMinutes) * 60d;

        // Mưa thường không bao giờ kéo dài sang buổi tiếp theo.
        durationSeconds = Math.Min(
            durationSeconds,
            availableSeconds
        );

        rainEndsAt = rainStartsAt + durationSeconds;
    }

    private RainForecastType ChooseRainForecast()
    {
        int light = Mathf.Max(0, lightRainWeight);
        int medium = Mathf.Max(0, mediumRainWeight);
        int allDay = Mathf.Max(0, allDayRainWeight);

        int total = light + medium + allDay;

        if (total <= 0)
        {
            return RainForecastType.Medium;
        }

        int roll = Random.Range(0, total);

        if (roll < light)
        {
            return RainForecastType.Light;
        }

        roll -= light;

        if (roll < medium)
        {
            return RainForecastType.Medium;
        }

        return RainForecastType.AllDay;
    }

    private static void UpdateRainForecastState(double now)
    {
        if (!weatherCycleInitialized)
            return;

        if (allDayRainActive)
        {
            sessionIsRaining = true;
            return;
        }

        if (forcedClearUntilNextPeriod ||
            currentForecastType == RainForecastType.None)
        {
            sessionIsRaining = false;
            return;
        }

        if (now < rainStartsAt)
        {
            sessionIsRaining = false;
            return;
        }

        if (now < rainEndsAt)
        {
            sessionIsRaining = true;
            return;
        }

        // Mưa thường đã kết thúc.
        // Trời quang trở lại đến hết buổi hiện tại.
        sessionIsRaining = false;
        currentForecastType = RainForecastType.None;

        rainStartsAt = 0d;
        rainEndsAt = 0d;
    }

    private void CreateRainDrops()
    {
        if (rainDropPrefab == null)
        {
            Debug.LogWarning(
                "FarmWeatherController: Chưa gán Rain Drop Prefab."
            );
            return;
        }

        Rect bounds = rainArea.rect;

        for (int i = 0; i < rainDropCount; i++)
        {
            Image dropImage = Instantiate(
                rainDropPrefab,
                rainArea,
                false
            );

            RectTransform rect = dropImage.rectTransform;

            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localScale = Vector3.one;

            rect.sizeDelta = new Vector2(
                Random.Range(dropWidthRange.x, dropWidthRange.y),
                Random.Range(dropHeightRange.x, dropHeightRange.y)
            );

            rect.localRotation = Quaternion.Euler(
                0f, 0f, -15f
            );

            rect.anchoredPosition = new Vector2(
                Random.Range(bounds.xMin, bounds.xMax),
                Random.Range(bounds.yMin, bounds.yMax)
            );

            dropImage.raycastTarget = false;
            dropImage.gameObject.SetActive(false);

            rainDrops.Add(new RainDrop
            {
                image = dropImage,
                speed = Random.Range(
                    fallSpeedRange.x,
                    fallSpeedRange.y
                )
            });
        }
    }

    private void UpdateRainDrops()
    {
        Rect bounds = rainArea.rect;

        foreach (RainDrop drop in rainDrops)
        {
            if (drop.image == null)
                continue;

            RectTransform rect = drop.image.rectTransform;
            Vector2 pos = rect.anchoredPosition;

            pos.x += horizontalDrift * Time.deltaTime;
            pos.y -= drop.speed * Time.deltaTime;

            if (pos.y < bounds.yMin - 50f)
            {
                pos.y = bounds.yMax + Random.Range(0f, 120f);
                pos.x = Random.Range(bounds.xMin, bounds.xMax);
            }

            if (pos.x < bounds.xMin - 50f)
            {
                pos.x = bounds.xMax + 20f;
            }
            else if (pos.x > bounds.xMax + 50f)
            {
                pos.x = bounds.xMin - 20f;
            }

            rect.anchoredPosition = pos;
        }
    }

    private void ApplyWeatherVisuals(bool raining)
    {
        isRaining = raining;

        if (cloudImages != null)
        {
            foreach (Image cloud in cloudImages)
            {
                if (cloud == null)
                    continue;

                cloud.raycastTarget = false;
                cloud.gameObject.SetActive(raining);
            }
        }

        foreach (RainDrop drop in rainDrops)
        {
            if (drop.image != null)
            {
                drop.image.gameObject.SetActive(raining);
            }
        }

        ApplyDarknessOverlay();
UpdateStreetLightEffects();
UpdateStatusPanels();
    }

    private void ApplyDayNightVisuals(bool night)
    {
        isNight = night;

        if (dayIcon != null)
        {
            dayIcon.gameObject.SetActive(!night);
        }

        if (nightIcon != null)
        {
            nightIcon.gameObject.SetActive(night);
        }

        ApplyDarknessOverlay();
UpdateStreetLightEffects();
UpdateStatusPanels();
    }

    private void ApplyDarknessOverlay()
    {
        if (darknessOverlay == null)
            return;

        float targetAlpha;

        if (isNight && isRaining)
        {
            targetAlpha = nightRainDarknessAlpha;
        }
        else if (isNight)
        {
            targetAlpha = nightDarknessAlpha;
        }
        else if (isRaining)
        {
            targetAlpha = darknessAlpha;
        }
        else
        {
            targetAlpha = 0f;
        }

        Color color = darknessOverlay.color;
        color.a = targetAlpha;

        darknessOverlay.color = color;
        darknessOverlay.raycastTarget = false;
    }

    private void UpdateStatusPanels()
    {
        double now = Time.timeAsDouble;

        bool rainExpected =
            !allDayRainActive &&
            !forcedClearUntilNextPeriod &&
            (currentForecastType == RainForecastType.Light ||
             currentForecastType == RainForecastType.Medium) &&
            now < rainStartsAt;

        // Bảng thời tiết.
        if (sunIcon != null)
        {
            sunIcon.gameObject.SetActive(
                !sessionIsNight &&
                !sessionIsRaining &&
                !rainExpected
            );
        }

        if (rainCloudIcon != null)
        {
            rainCloudIcon.gameObject.SetActive(
                sessionIsRaining || rainExpected
            );
        }

        if (weatherNameText != null)
        {
            if (allDayRainActive)
            {
                weatherNameText.text = sessionIsNight
                    ? "Mưa đến sáng"
                    : "Mưa cả ngày";
            }
            else if (sessionIsRaining)
            {
                weatherNameText.text = "Trời mưa";
            }
            else
            {
                weatherNameText.text = sessionIsNight
                    ? "Đêm quang đãng"
                    : "Trong lành";
            }
        }

        if (weatherTimerText != null)
        {
            if (allDayRainActive)
            {
                // Mưa đặc biệt không hiển thị thời gian kết thúc.
                weatherTimerText.text = "";
            }
            else if (rainExpected)
            {
                int seconds = (int)Math.Ceiling(
                    Math.Max(0d, rainStartsAt - now)
                );

                weatherTimerText.text =
                    $"Mưa sau: {FormatTime(seconds)}";
            }
            else if (sessionIsRaining &&
                     currentForecastType != RainForecastType.None)
            {
                int seconds = (int)Math.Ceiling(
                    Math.Max(0d, rainEndsAt - now)
                );

                weatherTimerText.text =
                    $"Tạnh sau: {FormatTime(seconds)}";
            }
            else
            {
                // Không có dự báo mưa: ẩn đồng hồ mưa.
                weatherTimerText.text = "";
            }
        }

        // Bảng ngày / đêm.
        if (dayIcon != null)
        {
            dayIcon.gameObject.SetActive(!sessionIsNight);
        }

        if (nightIcon != null)
        {
            nightIcon.gameObject.SetActive(sessionIsNight);
        }

        if (timeOfDayText != null)
        {
            timeOfDayText.text = sessionIsNight
                ? "Ban đêm"
                : "Ban ngày";
        }

        if (timeOfDayTimerText != null)
        {
            int seconds = (int)Math.Ceiling(
                Math.Max(
                    0d,
                    nextDayNightChangeAt - now
                )
            );

            timeOfDayTimerText.text = sessionIsNight
                ? $"Ban ngày sau {FormatTime(seconds)}"
                : $"Ban đêm sau {FormatTime(seconds)}";
        }
    }

    private static string FormatTime(int totalSeconds)
    {
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        return $"{minutes:00}:{seconds:00}";
    }

    public void StartRain()
    {
        SetSessionRain(true);
    }

    public void StopRain()
    {
        SetSessionRain(false);
    }

    private void OnDestroy()
    {
        if (activeInstance == this)
        {
            activeInstance = null;
        }
    }

    private void UpdateStreetLightEffects()
{
    // Ban đêm luôn bật đèn.
    // Ban ngày bật đèn nếu đang mưa và tùy chọn được bật.
    bool shouldTurnOn =
        sessionIsNight ||
        (streetLightsOnDuringRain && sessionIsRaining);

    if (streetLightEffects == null)
        return;

    foreach (GameObject lightEffect in streetLightEffects)
    {
        if (lightEffect == null)
            continue;

        if (lightEffect.activeSelf != shouldTurnOn)
        {
            lightEffect.SetActive(shouldTurnOn);
        }
    }
}

}
