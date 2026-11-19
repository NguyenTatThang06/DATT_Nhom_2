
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
    [SerializeField] private Image circleImage;

    [Header("Animation")]
    [SerializeField] private float normalScale = 1f;
    [SerializeField] private float activeScale = 1.5f;
    [SerializeField] private float growDuration = 0.5f;

    private CircleState currentState;
    private float growTimer;

    private CircleSpawner owner;

    private bool lateScaleChecked;

    public void Initialize(CircleSpawner spawner)
    {
        owner = spawner;

        currentState = CircleState.Locked;
        growTimer = 0f;

        transform.localScale = Vector3.one * normalScale;

        button.interactable = false;
    }

    public void Activate()
    {
        currentState = CircleState.Growing;
        growTimer = 0f;

        button.interactable = true;

        Debug.Log(
            $"[CIRCLE ACTIVATE] {gameObject.name} | " +
            $"State: {currentState} | " +
            $"Grow Duration: {growDuration} | " +
            $"Active: {gameObject.activeInHierarchy} | " +
            $"Enabled: {enabled}"
        );

        lateScaleChecked = false;
    }

    private void LateUpdate()
    {
        if (currentState != CircleState.Growing)
            return;

        if (lateScaleChecked || growTimer < growDuration * 0.8f)
            return;

        lateScaleChecked = true;

        Debug.Log(
            $"[LATE SCALE CHECK] {GetInstanceID()} | " +
            $"Scale: {transform.localScale}"
        );
    }

    private void Update()
    {
        if (currentState != CircleState.Growing)
        {
            return;
        }

        Debug.Log(
            $"[ANIMATION RUNNING] {gameObject.GetInstanceID()} | " +
            $"State: {currentState} | Timer: {growTimer:F3}"
        );

        growTimer += Time.deltaTime;

        float progress = Mathf.Clamp01(growTimer / growDuration);

        float scale = Mathf.Lerp(
            normalScale,
            activeScale,
            progress
        );

        //transform.localScale = Vector3.one * scale;

        RectTransform rect = GetComponent<RectTransform>();

        rect.localScale = Vector3.one * scale;

        Debug.Log(
            $"[VISUAL SCALE] {gameObject.GetInstanceID()} | " +
            $"Target: {scale:F2} | " +
            $"Actual: {rect.localScale.x:F2}"
        );

        if (progress >= 1f)
        {
            Debug.Log(
                $"[GROW COMPLETE] {gameObject.name} | " +
                $"Final Scale: {transform.localScale}"
            );
        }

        if (growTimer <= Time.deltaTime * 1.5f)
        {
            Debug.Log(
                $"[CIRCLE GROWING] {gameObject.name} | " +
                $"Progress: {progress:F2} | " +
                $"Scale: {scale:F2}"
            );
        }
    }

    // private void Update()
    // {
    //     float scale = 1f + Mathf.PingPong(Time.time, 2f);

    //     transform.localScale = Vector3.one * scale;
    // }

    public void OnClicked()
    {
        if (currentState != CircleState.Growing)
            return;

        currentState = CircleState.Hit;
        button.interactable = false;

        DemoAudioManager audioManager =
            FindFirstObjectByType<DemoAudioManager>();

        if (audioManager != null)
        {
            audioManager.PlayWoodenClick();
        }
        else
        {
            Debug.LogError("DemoAudioManager not found!");
        }

        owner.OnCircleHit(this);

        Destroy(gameObject);
    }

    public void OnMiss()
    {
        if (currentState != CircleState.Growing)
            return;

        currentState = CircleState.Miss;
        button.interactable = false;

        Destroy(gameObject);
    }
}
