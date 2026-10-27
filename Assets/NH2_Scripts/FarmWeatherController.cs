
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using Random = UnityEngine.Random;

public class FarmWeatherController : MonoBehaviour
{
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

    [Header("Automatic Weather Cycle")]
    [SerializeField] private bool rainOnStart = false;

    [Min(0.1f)]
    [SerializeField] private float sunnyDurationMinutes = 3f;

    [Min(0.1f)]
    [SerializeField] private float rainyDurationMinutes = 2f;

    [Header("Automatic Day / Night Cycle")]
    [Tooltip("Bật để bắt đầu game vào ban đêm.")]
    [SerializeField] private bool nightOnStart = false;

    [Min(0.1f)]
    [SerializeField] private float dayDurationMinutes = 4f;

    [Min(0.1f)]
    [SerializeField] private float nightDurationMinutes = 3f;

    [Header("Lighting")]
    [Tooltip("Độ tối khi ban ngày có mưa.")]
    [Range(0f, 0.8f)]
    [SerializeField] private float darknessAlpha = 0.18f;

    [Tooltip("Độ tối khi ban đêm không mưa.")]
    [Range(0f, 0.8f)]
    [SerializeField] private float nightDarknessAlpha = 0.38f;

    [Tooltip("Độ tối khi ban đêm có mưa.")]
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

    // Weather cycle state.
    private static bool cycleInitialized;
    private static bool sessionIsRaining;
    private static double nextWeatherChangeAt;

    private static double sunnyDurationSeconds = 180d;
    private static double rainyDurationSeconds = 120d;

    // Day / night cycle state.
    private static bool dayNightCycleInitialized;
    private static bool sessionIsNight;
    private static double nextDayNightChangeAt;

    private static double dayDurationSeconds = 240d;
    private static double nightDurationSeconds = 180d;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionWeather()
    {
        cycleInitialized = false;
        sessionIsRaining = false;
        nextWeatherChangeAt = 0d;

        sunnyDurationSeconds = 180d;
        rainyDurationSeconds = 120d;

        dayNightCycleInitialized = false;
        sessionIsNight = false;
        nextDayNightChangeAt = 0d;

        dayDurationSeconds = 240d;
        nightDurationSeconds = 180d;
    }

    /// <summary>
    /// true = mưa, false = không mưa.
    /// Khi thay đổi bằng hàm này, chu kỳ thời tiết bắt đầu lại.
    /// </summary>
    public static void SetSessionRain(bool raining)
    {
        sessionIsRaining = raining;
        cycleInitialized = true;

        nextWeatherChangeAt = Time.timeAsDouble
            + GetCurrentWeatherDurationSeconds();

        Debug.Log(
            raining
                ? "Weather: Đã chuyển sang trời mưa."
                : "Weather: Đã chuyển sang trời không mưa."
        );
    }

    /// <summary>
    /// true = ban đêm, false = ban ngày.
    /// Dùng nếu sau này cần điều khiển ngày/đêm từ một Scene khác.
    /// </summary>
    public static void SetSessionNight(bool night)
    {
        sessionIsNight = night;
        dayNightCycleInitialized = true;

        nextDayNightChangeAt = Time.timeAsDouble
            + GetCurrentDayNightDurationSeconds();

        Debug.Log(
            night
                ? "TimeOfDay: Đã chuyển sang ban đêm."
                : "TimeOfDay: Đã chuyển sang ban ngày."
        );
    }

    private IEnumerator Start()
    {
        // Chờ UI cập nhật kích thước trước khi tạo giọt mưa.
        yield return null;
        Canvas.ForceUpdateCanvases();

        if (rainArea == null)
        {
            Debug.LogError(
                "FarmWeatherController: Chưa gán Rain Area."
            );
            yield break;
        }

        // Đọc thời lượng cấu hình từ Inspector.
        sunnyDurationSeconds =
            Math.Max(1d, sunnyDurationMinutes * 60d);

        rainyDurationSeconds =
            Math.Max(1d, rainyDurationMinutes * 60d);

        dayDurationSeconds =
            Math.Max(1d, dayDurationMinutes * 60d);

        nightDurationSeconds =
            Math.Max(1d, nightDurationMinutes * 60d);

        // Khởi tạo chu kỳ thời tiết nếu đây là lần đầu.
        if (!cycleInitialized)
        {
            sessionIsRaining = rainOnStart;
            cycleInitialized = true;

            nextWeatherChangeAt = Time.timeAsDouble
                + GetCurrentWeatherDurationSeconds();
        }
        else
        {
            AdvanceWeatherCycleIfNeeded();
        }

        // Khởi tạo chu kỳ ngày/đêm độc lập.
        if (!dayNightCycleInitialized)
        {
            sessionIsNight = nightOnStart;
            dayNightCycleInitialized = true;

            nextDayNightChangeAt = Time.timeAsDouble
                + GetCurrentDayNightDurationSeconds();
        }
        else
        {
            AdvanceDayNightCycleIfNeeded();
        }

        CreateRainDrops();

        isInitialized = true;

        ApplyWeatherVisuals(sessionIsRaining);
        ApplyDayNightVisuals(sessionIsNight);
        UpdateStatusPanels();
    }

    private void Update()
    {
        if (!isInitialized)
            return;

        // Cả hai chu kỳ hoạt động độc lập.
        AdvanceWeatherCycleIfNeeded();
        AdvanceDayNightCycleIfNeeded();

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

    private static double GetCurrentWeatherDurationSeconds()
    {
        return sessionIsRaining
            ? Math.Max(1d, rainyDurationSeconds)
            : Math.Max(1d, sunnyDurationSeconds);
    }

    private static double GetCurrentDayNightDurationSeconds()
    {
        return sessionIsNight
            ? Math.Max(1d, nightDurationSeconds)
            : Math.Max(1d, dayDurationSeconds);
    }

    private static void AdvanceWeatherCycleIfNeeded()
    {
        if (!cycleInitialized || nextWeatherChangeAt <= 0d)
            return;

        double now = Time.timeAsDouble;
        int safetyCounter = 0;

        while (now >= nextWeatherChangeAt && safetyCounter < 1000)
        {
            sessionIsRaining = !sessionIsRaining;

            nextWeatherChangeAt +=
                GetCurrentWeatherDurationSeconds();

            safetyCounter++;
        }
    }

    private static void AdvanceDayNightCycleIfNeeded()
    {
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
            sessionIsNight = !sessionIsNight;

            nextDayNightChangeAt +=
                GetCurrentDayNightDurationSeconds();

            safetyCounter++;
        }
    }

    private void CreateRainDrops()
    {
        if (rainDropPrefab == null)
        {
            Debug.LogWarning(
                "FarmWeatherController: Chưa gán Rain Drop Prefab. " +
                "Mây và lớp phủ tối vẫn hoạt động."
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

        for (int i = 0; i < rainDrops.Count; i++)
        {
            RainDrop drop = rainDrops[i];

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
        UpdateStatusPanels();
    }

    private void ApplyDarknessOverlay()
    {
        if (darknessOverlay == null)
            return;

        float targetAlpha;

        if (sessionIsNight && sessionIsRaining)
        {
            // Ban đêm và mưa: trạng thái tối nhất.
            targetAlpha = nightRainDarknessAlpha;
        }
        else if (sessionIsNight)
        {
            // Ban đêm nhưng không mưa.
            targetAlpha = nightDarknessAlpha;
        }
        else if (sessionIsRaining)
        {
            // Ban ngày có mưa: giữ nguyên độ tối cũ.
            targetAlpha = darknessAlpha;
        }
        else
        {
            // Ban ngày, trời quang.
            targetAlpha = 0f;
        }

        Color color = darknessOverlay.color;
        color.a = targetAlpha;

        darknessOverlay.color = color;
        darknessOverlay.raycastTarget = false;
    }

    private void UpdateStatusPanels()
    {
        // Bảng thời tiết: nắng/mưa.
        if (sunIcon != null)
        {
            // Không hiển thị icon mặt trời vào ban đêm.
            sunIcon.gameObject.SetActive(
                !sessionIsRaining && !sessionIsNight
            );
        }

        if (rainCloudIcon != null)
        {
            rainCloudIcon.gameObject.SetActive(sessionIsRaining);
        }

        if (weatherNameText != null)
        {
            if (sessionIsRaining)
            {
                weatherNameText.text = "Trời mưa";
            }
            else if (sessionIsNight)
            {
                weatherNameText.text = "Trời quang";
            }
            else
            {
                weatherNameText.text = "Trời nắng";
            }
        }

        if (weatherTimerText != null)
        {
            double remaining = Math.Max(
                0d,
                nextWeatherChangeAt - Time.timeAsDouble
            );

            int totalSeconds = (int)Math.Ceiling(remaining);
            string timeString = FormatTime(totalSeconds);

            weatherTimerText.text = sessionIsRaining
                ? $"Nắng sau {timeString}"
                : $"Mưa sau {timeString}";
        }

        // Bảng thời gian trong ngày: ban ngày/ban đêm.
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
            double remaining = Math.Max(
                0d,
                nextDayNightChangeAt - Time.timeAsDouble
            );

            int totalSeconds = (int)Math.Ceiling(remaining);
            string timeString = FormatTime(totalSeconds);

            timeOfDayTimerText.text = sessionIsNight
                ? $"Ban ngày sau {timeString}"
                : $"Ban đêm sau {timeString}";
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
        ApplyWeatherVisuals(true);
    }

    public void StopRain()
    {
        SetSessionRain(false);
        ApplyWeatherVisuals(false);
    }
}
