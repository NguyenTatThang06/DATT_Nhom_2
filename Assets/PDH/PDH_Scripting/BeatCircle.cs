using System;
using UnityEngine;
using UnityEngine.UI;

public class BeatCircle : MonoBehaviour
{
    public enum CircleState
    {
        Locked,
        Growing,
        Hit,
        Miss
    }

    [Header("Components")]
    [SerializeField] private Button button;

    [Header("Animation")]
    [SerializeField] private float normalScale = 1f;
    [SerializeField] private float activeScale = 1.5f;
    [SerializeField] private float growDuration = 0.5f;
    public float ActiveScale => activeScale;

    private CircleState currentState;
    private float growTimer;

    private Func<BeatCircle, bool> clickCallback;

    public void Initialize(Func<BeatCircle, bool> onClicked)
    {
        clickCallback = onClicked;

        currentState = CircleState.Locked;
        growTimer = 0f;

        transform.localScale = Vector3.one * normalScale;

        button.interactable = false;
    }

    // Chỉ được gọi khi bước vào Player phase
    public void Activate()
    {
        if (currentState != CircleState.Locked)
            return;

        currentState = CircleState.Growing;
        growTimer = 0f;

        transform.localScale = Vector3.one * normalScale;
        button.interactable = true;
    }

    private void Update()
    {
        if (currentState != CircleState.Growing)
            return;

        growTimer += Time.deltaTime;

        float progress = growDuration <= 0f
            ? 1f
            : Mathf.Clamp01(growTimer / growDuration);

        float scale = Mathf.Lerp(
            normalScale,
            activeScale,
            progress
        );

        transform.localScale = Vector3.one * scale;
    }

    public void OnClicked()
    {
        if (currentState != CircleState.Growing)
            return;

        // Manager kiểm tra click có đúng timing hay không.
        bool successful = clickCallback != null &&
                          clickCallback.Invoke(this);

        // Click quá sớm: giữ nguyên táo để người chơi thử lại.
        if (!successful)
            return;

        currentState = CircleState.Hit;
        button.interactable = false;

        Destroy(gameObject);
    }

    public void OnMiss()
    {
        if (currentState == CircleState.Hit ||
            currentState == CircleState.Miss)
            return;

        currentState = CircleState.Miss;
        button.interactable = false;

        Destroy(gameObject);
    }

    public void RemoveWithoutResult()
    {
        button.interactable = false;
        Destroy(gameObject);
    }
}
