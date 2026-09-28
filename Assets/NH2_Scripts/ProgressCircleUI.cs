using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ProgressCircleUI : MonoBehaviour
{
    [SerializeField]
    private Image fillImage;

    [SerializeField]
    private Vector3 worldOffset =
        new Vector3(0f, 0.8f, 0f);

    private RectTransform rectTransform;

    private void Awake()
    {
        rectTransform =
            GetComponent<RectTransform>();

        if (fillImage == null)
        {
            fillImage =
                GetComponentInChildren<Image>();
        }

        if (fillImage != null)
        {
            fillImage.type =
                Image.Type.Filled;

            fillImage.fillMethod =
                Image.FillMethod.Radial360;

            fillImage.fillOrigin =
                (int)Image.Origin360.Top;

            fillImage.fillClockwise = true;

            fillImage.fillAmount = 0f;
        }
    }

    public IEnumerator Play(
        Vector3 worldPosition,
        Camera worldCamera,
        float duration,
        Color color,
        Action<float> onProgress = null)
    {
        if (fillImage == null)
            yield break;

        if (worldCamera == null)
            yield break;

        fillImage.color = color;
        fillImage.fillAmount = 0f;

        float elapsed = 0f;

        if (duration <= 0f)
        {
            UpdatePosition(
                worldPosition,
                worldCamera
            );

            fillImage.fillAmount = 1f;

            onProgress?.Invoke(1f);

            yield break;
        }

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress =
                Mathf.Clamp01(
                    elapsed / duration
                );

            UpdatePosition(
                worldPosition,
                worldCamera
            );

            fillImage.fillAmount =
                progress;

            onProgress?.Invoke(
                progress
            );

            yield return null;
        }

        fillImage.fillAmount = 1f;

        UpdatePosition(
            worldPosition,
            worldCamera
        );

        onProgress?.Invoke(1f);
    }

    private void UpdatePosition(
        Vector3 worldPosition,
        Camera worldCamera)
    {
        Vector3 screenPosition =
            worldCamera.WorldToScreenPoint(
                worldPosition + worldOffset
            );

        rectTransform.position =
            screenPosition;
    }
}