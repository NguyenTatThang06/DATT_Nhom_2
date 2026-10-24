
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FarmWeatherController : MonoBehaviour
{
    [Header("Weather UI")]
    [SerializeField] private RectTransform rainArea;
    [SerializeField] private Image darknessOverlay;
    [SerializeField] private Image[] cloudImages;
    [SerializeField] private Image rainDropPrefab;

    [Header("Weather Settings")]
    [SerializeField] private bool rainOnStart = true;

    [Range(0f, 0.4f)]
    [SerializeField] private float darknessAlpha = 0.18f;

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

    // Trạng thái này tồn tại khi chuyển qua lại giữa các Scene
    // trong cùng một phiên chạy game.
    private static bool hasSessionOverride;
    private static bool sessionRainEnabled;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionWeather()
    {
        hasSessionOverride = false;
        sessionRainEnabled = false;
    }

    public static void SetSessionRain(bool enabled)
    {
        hasSessionOverride = true;
        sessionRainEnabled = enabled;
    }

    private IEnumerator Start()
    {
        // Đợi Canvas cập nhật kích thước trước khi tạo giọt mưa.
        yield return null;
        Canvas.ForceUpdateCanvases();

        if (rainArea == null)
        {
            Debug.LogError(
                "FarmWeatherController: Chưa gán Rain Area."
            );
            yield break;
        }

        CreateRainDrops();

        bool shouldRain = hasSessionOverride
            ? sessionRainEnabled
            : rainOnStart;

        SetRainEnabled(shouldRain);
    }

    private void Update()
    {
        if (!isRaining || rainArea == null)
            return;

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

            // Khi giọt mưa đi khỏi cạnh dưới,
            // đưa nó trở lại phía trên màn hình.
            if (pos.y < bounds.yMin - 50f)
            {
                pos.y = bounds.yMax + Random.Range(0f, 120f);
                pos.x = Random.Range(bounds.xMin, bounds.xMax);
            }

            // Giữ giọt mưa trong vùng nhìn thấy.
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

    private void CreateRainDrops()
    {
        if (rainDropPrefab == null)
        {
            Debug.LogWarning(
                "FarmWeatherController: Chưa gán Rain Drop Prefab. " +
                "Mây và lớp tối vẫn có thể hoạt động."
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
                Random.Range(
                    dropWidthRange.x,
                    dropWidthRange.y
                ),
                Random.Range(
                    dropHeightRange.x,
                    dropHeightRange.y
                )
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

    public void StartRain()
    {
        SetSessionRain(true);
        SetRainEnabled(true);
    }

    public void StopRain()
    {
        SetSessionRain(false);
        SetRainEnabled(false);
    }

    private void SetRainEnabled(bool enabled)
    {
        isRaining = enabled;

        if (darknessOverlay != null)
        {
            Color color = darknessOverlay.color;
            color.a = isRaining ? darknessAlpha : 0f;
            darknessOverlay.color = color;

            darknessOverlay.raycastTarget = false;
        }

        if (cloudImages != null)
        {
            foreach (Image cloud in cloudImages)
            {
                if (cloud == null)
                    continue;

                cloud.raycastTarget = false;
                cloud.gameObject.SetActive(isRaining);
            }
        }

        foreach (RainDrop drop in rainDrops)
        {
            if (drop.image != null)
            {
                drop.image.gameObject.SetActive(isRaining);
            }
        }
    }
}
