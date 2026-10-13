using UnityEngine;
using UnityEngine.UI;

public class exclamationmark : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0f)] private float bobHeight = 0.2f;
    [SerializeField, Min(0f)] private float bobFrequency = 2f;

    [Header("Blink")]
    [SerializeField, Min(0f)] private float blinkFrequency = 3f;
    [SerializeField, Min(0f)] private float dimBrightness = 0.5f;
    [SerializeField, Min(0f)] private float brightBrightness = 1.5f;

    private SpriteRenderer spriteRenderer;
    private Graphic uiGraphic;
    private Vector3 initialLocalPosition;
    private Color initialColor;

    private void Awake()
    {
        initialLocalPosition = transform.localPosition;
        spriteRenderer = GetComponent<SpriteRenderer>();
        uiGraphic = GetComponent<Graphic>();

        if (spriteRenderer != null)
        {
            initialColor = spriteRenderer.color;
        }
        else if (uiGraphic != null)
        {
            initialColor = uiGraphic.color;
        }
        else
        {
            Debug.LogWarning("Exclamation mark needs a SpriteRenderer or UI Graphic to blink.", this);
        }
    }

    private void Update()
    {
        float time = Time.unscaledTime;
        float verticalOffset = Mathf.Sin(time * bobFrequency * Mathf.PI * 2f) * bobHeight;
        transform.localPosition = initialLocalPosition + Vector3.up * verticalOffset;

        float pulse = (Mathf.Sin(time * blinkFrequency * Mathf.PI * 2f) + 1f) * 0.5f;
        float brightness = Mathf.Lerp(dimBrightness, brightBrightness, pulse);
        Color blinkingColor = initialColor * brightness;
        blinkingColor.a = initialColor.a;

        if (spriteRenderer != null)
        {
            spriteRenderer.color = blinkingColor;
        }
        else if (uiGraphic != null)
        {
            uiGraphic.color = blinkingColor;
        }
    }
}
