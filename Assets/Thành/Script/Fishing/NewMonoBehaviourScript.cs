using UnityEngine;
using UnityEngine.InputSystem;

public class NewMonoBehaviourScript : MonoBehaviour
{
    private const int MaxMisses = 4;

    private enum GameState
    {
        WaitingForStart,
        Zooming,
        WaitingForTarget,
        TargetActive,
        ShowingResult,
        WaitingForNextBeat,
        ShowingReward,
        ShowingFailure,
        ReturningToStart
    }

    [Header("Camera")]
    [SerializeField] private Camera cameraToZoom;
    [Tooltip("Object clicked to start fishing. It must have an enabled Collider2D on itself or a child.")]
    [SerializeField] private GameObject waterAnimation;
    [Header("UI during fishing")]
    [SerializeField] private GameObject[] uiToHideDuringFishing;
    [SerializeField] private CameraController2D cameraControllerToPause;
    [SerializeField, Min(0.1f)] private float zoomSizeMultiplier = 0.55f;
    [SerializeField, Min(0.05f)] private float zoomDuration = 0.65f;

    [Header("Fishing melody")]
    [SerializeField, Min(0.5f)] private float melodyBeatDuration = 1.5f;
    [SerializeField, Range(0f, 1f)] private float melodyVolume = 0.5f;

    [Header("Fishing timing")]
    [SerializeField] private Vector2 targetSizeRange = new Vector2(130f, 230f);
    [SerializeField] private Vector2 fillDurationRange = new Vector2(0.5f, 1f);
    [SerializeField, Range(0.1f, 0.99f)] private float goodTimingThreshold = 0.8f;
    [SerializeField, Min(0.05f)] private float perfectWindow = 0.75f;
    [SerializeField] private Vector2 nextTargetDelayRange = new Vector2(0.35f, 0.8f);
    [SerializeField, Min(0.05f)] private float resultDuration = 0.2f;
    [SerializeField, Min(50f)] private float spawnRegionRadius = 420f;
    [Tooltip("Width and height multipliers for the target area; (1, 1) keeps it circular.")]
    [SerializeField] private Vector2 spawnRegionAspect = Vector2.one;

    [Header("Catch result")]
    [SerializeField] private Vector2Int requiredAttemptsRange = new Vector2Int(10, 15);
    [SerializeField, Range(0f, 100f)] private float rareScoreThreshold = 35f;
    [SerializeField, Range(0f, 100f)] private float epicScoreThreshold = 55f;
    [SerializeField, Range(0f, 100f)] private float legendScoreThreshold = 75f;
    [SerializeField, Min(0.1f)] private float rewardRevealDuration = 1f;

    [Header("Reward images by quality")]
    [Tooltip("Image used for COMMON rewards and as the fallback when a quality image is empty.")]
    [SerializeField] private Sprite rewardItemIcon;
    [Tooltip("Image used for RARE rewards.")]
    [SerializeField] private Sprite rareRewardItemIcon;
    [Tooltip("Image used for EPIC rewards.")]
    [SerializeField] private Sprite epicRewardItemIcon;
    [Tooltip("Image used for LEGEND rewards.")]
    [SerializeField] private Sprite legendRewardItemIcon;

    [Header("Inventory reward")]
    [SerializeField] private ItemData commonFishItemData;
    [SerializeField] private ItemData rareFishItemData;
    [SerializeField] private ItemData epicFishItemData;
    [SerializeField] private ItemData legendFishItemData;

    private GameState state = GameState.WaitingForStart;
    private FishingMinigameUI minigameUI;
    private FishingRewardSystem rewardSystem;
    private QuestEvent questEvent;
    private FishingMelodyPlayer melodyPlayer;
    private Vector3 originalCameraPosition;
    private Vector3 zoomFocusPosition;
    private Vector3 returnStartCameraPosition;
    private float originalOrthographicSize;
    private float originalFieldOfView;
    private float returnStartOrthographicSize;
    private float returnStartFieldOfView;
    private bool cameraControllerWasEnabled;
    private float zoomElapsed;
    private float targetElapsed;
    private float beatElapsed;
    private float activeMelodyBeatDuration;
    private float activeTargetDuration;
    private float activeResultDuration;
    private float resultElapsed;
    private float nextTargetDelay;
    private float activeTargetSize;
    private int requiredAttempts;
    private int attemptCount;
    private int missCount;
    private int goodCount;
    private int perfectCount;
    private int spawnedTargetCount;
    private float totalTargetDuration;
    private float totalSpawnDelay;
    private FishingPuddle activePuddle;
    private bool[] uiActiveStatesBeforeFishing;

    private void Awake()
    {
        if (cameraToZoom == null)
        {
            cameraToZoom = Camera.main;
        }

        minigameUI = gameObject.AddComponent<FishingMinigameUI>();
        minigameUI.Initialize(rewardItemIcon);

        questEvent = FindFirstObjectByType<QuestEvent>(FindObjectsInactive.Include);
        if (questEvent == null)
        {
            Debug.LogError("Fishing minigame could not find a QuestEvent in the scene.", this);
        }

        rewardSystem = gameObject.AddComponent<FishingRewardSystem>();
        rewardSystem.Initialize(
            minigameUI,
            rewardItemIcon,
            rareRewardItemIcon,
            epicRewardItemIcon,
            legendRewardItemIcon,
            fillDurationRange,
            nextTargetDelayRange,
            requiredAttemptsRange,
            rareScoreThreshold,
            epicScoreThreshold,
            legendScoreThreshold,
            rewardRevealDuration);

        melodyPlayer = gameObject.AddComponent<FishingMelodyPlayer>();
    }

    private void Update()
    {
        if (TryGetPointerPress(out Vector2 pointerPosition))
        {
            if (state == GameState.WaitingForStart && IsPointerOverWater(pointerPosition))
            {
                BeginFishing(pointerPosition);
            }
            else if (state == GameState.TargetActive)
            {
                HandleTargetPress(pointerPosition);
            }
            else if (state == GameState.ShowingReward)
            {
                DismissReward();
            }
            else if (state == GameState.ShowingFailure)
            {
                DismissFailure();
            }
        }

        switch (state)
        {
            case GameState.Zooming:
                UpdateZoom();
                break;
            case GameState.WaitingForTarget:
                nextTargetDelay -= Time.unscaledDeltaTime;
                if (nextTargetDelay <= 0f)
                {
                    ShowNextTarget();
                }
                break;
            case GameState.TargetActive:
                UpdateTarget();
                break;
            case GameState.ShowingResult:
                beatElapsed += Time.unscaledDeltaTime;
                resultElapsed += Time.unscaledDeltaTime;
                if (resultElapsed >= activeResultDuration)
                {
                    minigameUI.HideTarget();
                    if (attemptCount >= requiredAttempts)
                    {
                        ShowReward();
                    }
                    else if (beatElapsed >= activeMelodyBeatDuration)
                    {
                        ShowNextTarget();
                    }
                    else
                    {
                        state = GameState.WaitingForNextBeat;
                    }
                }
                break;
            case GameState.WaitingForNextBeat:
                beatElapsed += Time.unscaledDeltaTime;
                if (beatElapsed >= activeMelodyBeatDuration)
                {
                    ShowNextTarget();
                }
                break;
            case GameState.ShowingReward:
                rewardSystem.UpdateReveal(Time.unscaledDeltaTime);
                break;
            case GameState.ReturningToStart:
                UpdateReturnToStart();
                break;
        }
    }

    private bool IsPointerOverWater(Vector2 pointerPosition)
    {
        activePuddle = null;
        if (cameraToZoom == null)
        {
            return false;
        }

        Ray pointerRay = cameraToZoom.ScreenPointToRay(pointerPosition);
        RaycastHit2D[] hits = Physics2D.GetRayIntersectionAll(pointerRay);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null)
            {
                continue;
            }

            FishingPuddle puddle = hit.collider.GetComponentInParent<FishingPuddle>();
            if (puddle != null)
            {
                activePuddle = puddle;
                return true;
            }

            if (waterAnimation != null &&
                waterAnimation.activeInHierarchy &&
                (hit.collider.transform == waterAnimation.transform ||
                 hit.collider.transform.IsChildOf(waterAnimation.transform)))
            {
                return true;
            }
        }

        return false;
    }

    private void BeginFishing(Vector2 pointerPosition)
    {
        if (cameraToZoom == null)
        {
            Debug.LogError("Fishing minigame needs a Camera reference or a MainCamera-tagged camera.", this);
            return;
        }

        HideFishingUIs();

        if (waterAnimation != null)
        {
            waterAnimation.SetActive(true);
        }
        activePuddle?.SetBeingFished(true);

        if (cameraControllerToPause == null)
        {
            cameraControllerToPause = cameraToZoom.GetComponent<CameraController2D>();
        }

        if (cameraControllerToPause != null)
        {
            cameraControllerWasEnabled = cameraControllerToPause.enabled;
            cameraControllerToPause.enabled = false;
        }

        originalCameraPosition = cameraToZoom.transform.position;
        zoomFocusPosition = GetWorldPosition(pointerPosition, originalCameraPosition);
        originalOrthographicSize = cameraToZoom.orthographicSize;
        originalFieldOfView = cameraToZoom.fieldOfView;
        zoomElapsed = 0f;
        int notesReduction = Shop.EquippedRodData != null
            ? Mathf.Max(0, Shop.EquippedRodData.MusicNotesReduction)
            : 0;
        int minimumAttempts = Mathf.Max(
            1,
            Mathf.Min(requiredAttemptsRange.x, requiredAttemptsRange.y) - notesReduction);
        int maximumAttempts = Mathf.Max(
            minimumAttempts,
            Mathf.Max(requiredAttemptsRange.x, requiredAttemptsRange.y) - notesReduction);
        requiredAttempts = Random.Range(minimumAttempts, maximumAttempts + 1);
        activeMelodyBeatDuration = activePuddle != null
            ? activePuddle.MelodyBeatDuration
            : melodyBeatDuration;
        melodyPlayer.PrepareMelody(requiredAttempts, activeMelodyBeatDuration * 1.05f, melodyVolume);
        attemptCount = 0;
        missCount = 0;
        goodCount = 0;
        perfectCount = 0;
        spawnedTargetCount = 0;
        totalTargetDuration = 0f;
        totalSpawnDelay = 0f;
        minigameUI.SetProgress(0, requiredAttempts);
        minigameUI.SetProgressVisible(true);
        minigameUI.SetInstruction(string.Empty);
        state = GameState.Zooming;
    }

    private void UpdateZoom()
    {
        zoomElapsed += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(zoomElapsed / zoomDuration);
        float easedProgress = Mathf.SmoothStep(0f, 1f, progress);
        Vector3 focusOffset = zoomFocusPosition - originalCameraPosition;
        cameraToZoom.transform.position = originalCameraPosition +
                                         new Vector3(focusOffset.x, focusOffset.y, 0f) * easedProgress;

        if (cameraToZoom.orthographic)
        {
            cameraToZoom.orthographicSize = Mathf.Lerp(
                originalOrthographicSize,
                originalOrthographicSize * zoomSizeMultiplier,
                easedProgress);
        }
        else
        {
            cameraToZoom.fieldOfView = Mathf.Lerp(
                originalFieldOfView,
                originalFieldOfView * zoomSizeMultiplier,
                easedProgress);
        }

        if (progress >= 1f)
        {
            minigameUI.ShowSpawnRegion(GetEffectiveSpawnRegionSize());
            nextTargetDelay = RandomRange(nextTargetDelayRange);
            state = GameState.WaitingForTarget;
        }
    }

    private void ShowNextTarget()
    {
        beatElapsed = 0f;
        Vector2 regionSize = GetEffectiveSpawnRegionSize();
        float minSize = Mathf.Max(40f, Mathf.Min(targetSizeRange.x, targetSizeRange.y));
        float maxRegionSize = Mathf.Min(regionSize.x, regionSize.y);
        float maxSize = Mathf.Min(Mathf.Max(minSize, Mathf.Max(targetSizeRange.x, targetSizeRange.y)), maxRegionSize);
        minSize = Mathf.Min(minSize, maxSize);
        activeTargetSize = Random.Range(minSize, maxSize);
        activeTargetDuration = Mathf.Min(
            Mathf.Max(0.1f, RandomRange(fillDurationRange)),
            activeMelodyBeatDuration * 0.65f);
        targetElapsed = 0f;
        totalTargetDuration += activeTargetDuration;
        totalSpawnDelay += Mathf.Max(0f, activeMelodyBeatDuration - activeTargetDuration);
        spawnedTargetCount++;

        Vector2 targetCenterRadii = Vector2.Max(Vector2.zero, (regionSize - Vector2.one * activeTargetSize) * 0.5f);
        Vector2 targetPosition = Vector2.Scale(Random.insideUnitCircle, targetCenterRadii);
        minigameUI.ShowTarget(activeTargetSize, targetPosition);
        melodyPlayer.PlayNextNote();
        state = GameState.TargetActive;
    }

    private void UpdateTarget()
    {
        targetElapsed += Time.unscaledDeltaTime;
        beatElapsed += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(targetElapsed / activeTargetDuration);
        minigameUI.SetTargetFill(progress, activeTargetSize);

        if (targetElapsed >= activeTargetDuration)
        {
            float blink = Mathf.PingPong(Time.unscaledTime * 8f, 1f);
            minigameUI.ShowTargetReady(blink);
            float activePerfectWindow = Mathf.Min(
                perfectWindow,
                Mathf.Max(0f, activeMelodyBeatDuration - activeTargetDuration));
            if (targetElapsed >= activeTargetDuration + activePerfectWindow)
            {
                ShowResult("MISS", new Color(1f, 0.3f, 0.25f));
            }
        }
    }

    private void HandleTargetPress(Vector2 pointerPosition)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                minigameUI.CanvasRect, pointerPosition, null, out Vector2 localPosition))
        {
            ShowResult("MISS", new Color(1f, 0.3f, 0.25f));
            return;
        }

        float distanceFromCenter = Vector2.Distance(localPosition, minigameUI.TargetRect.anchoredPosition);
        if (distanceFromCenter > activeTargetSize * 0.5f)
        {
            ShowResult("MISS", new Color(1f, 0.3f, 0.25f));
            return;
        }

        float progress = targetElapsed / activeTargetDuration;
        if (progress < goodTimingThreshold)
        {
            ShowResult("MISS", new Color(1f, 0.3f, 0.25f));
        }
        else if (progress >= 1f)
        {
            ShowResult("PERFECT", new Color(1f, 0.85f, 0.25f));
        }
        else
        {
            ShowResult("GOOD", new Color(0.35f, 1f, 0.55f));
        }
    }

    private void ShowResult(string message, Color color)
    {
        if (state != GameState.TargetActive)
        {
            return;
        }

        attemptCount++;
        if (message == "GOOD")
        {
            goodCount++;
        }
        else if (message == "PERFECT")
        {
            perfectCount++;
        }
        else if (message == "MISS")
        {
            missCount++;
        }

        minigameUI.SetProgress(attemptCount, requiredAttempts);
        if (missCount >= MaxMisses)
        {
            ShowFailure();
            return;
        }

        minigameUI.ShowResult(message, color);
        resultElapsed = 0f;
        activeResultDuration = Mathf.Min(
            resultDuration,
            Mathf.Max(0.05f, activeMelodyBeatDuration - beatElapsed));
        state = GameState.ShowingResult;
    }

    private void ShowReward()
    {
        FishingPuddle.Rarity caughtRarity = activePuddle != null
            ? activePuddle.Grade
            : FishingPuddle.Rarity.Common;
        ItemData caughtFishItemData = GetFishItemData(caughtRarity);

        if (caughtFishItemData == null)
        {
            Debug.LogError($"Assign an ItemData for {caughtRarity} fish on the fishing minigame component.", this);
        }
        else if (InventoryManager.Instance == null)
        {
            Debug.LogError("Fishing reward could not be added because no InventoryManager exists in the scene.", this);
        }
        else if (!InventoryManager.Instance.AddItem(caughtFishItemData, 1))
        {
            Debug.LogWarning("The caught fish could not be added to the inventory.", this);
        }

        questEvent?.RegisterSuccessfulCatch(caughtRarity);
        rewardSystem.ShowReward(
            attemptCount,
            goodCount,
            perfectCount,
            spawnedTargetCount,
            totalTargetDuration,
            totalSpawnDelay,
            requiredAttempts,
            activePuddle != null ? activePuddle.Grade.ToString().ToUpperInvariant() : null);
        minigameUI.HideSpawnRegion();
        if (waterAnimation != null)
        {
            waterAnimation.SetActive(false);
        }
        if (activePuddle != null)
        {
            Destroy(activePuddle.gameObject);
            activePuddle = null;
        }
        state = GameState.ShowingReward;
    }

    private ItemData GetFishItemData(FishingPuddle.Rarity rarity)
    {
        switch (rarity)
        {
            case FishingPuddle.Rarity.Rare:
                return rareFishItemData;
            case FishingPuddle.Rarity.Epic:
                return epicFishItemData;
            case FishingPuddle.Rarity.Legend:
                return legendFishItemData;
            default:
                return commonFishItemData;
        }
    }

    private void ShowFailure()
    {
        melodyPlayer.StopMelody();
        minigameUI.ShowFailure();
        if (waterAnimation != null)
        {
            waterAnimation.SetActive(false);
        }

        if (activePuddle != null)
        {
            Destroy(activePuddle.gameObject);
            activePuddle = null;
        }

        state = GameState.ShowingFailure;
    }

    private void DismissReward()
    {
        rewardSystem.HideReward();
        minigameUI.SetProgressVisible(false);
        minigameUI.HideTarget();
        BeginReturnToStart();
    }

    private void DismissFailure()
    {
        minigameUI.HideFailure();
        BeginReturnToStart();
    }

    private void BeginReturnToStart()
    {
        //minigameUI.SetInstruction("Chạm vào mặt nước để bắt đầu");
        activePuddle?.SetBeingFished(false);
        activePuddle = null;
        returnStartCameraPosition = cameraToZoom.transform.position;
        returnStartOrthographicSize = cameraToZoom.orthographicSize;
        returnStartFieldOfView = cameraToZoom.fieldOfView;
        zoomElapsed = 0f;
        state = GameState.ReturningToStart;
    }

    private void UpdateReturnToStart()
    {
        zoomElapsed += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(zoomElapsed / zoomDuration);
        float easedProgress = Mathf.SmoothStep(0f, 1f, progress);
        cameraToZoom.transform.position = Vector3.Lerp(
            returnStartCameraPosition,
            originalCameraPosition,
            easedProgress);

        if (cameraToZoom.orthographic)
        {
            cameraToZoom.orthographicSize = Mathf.Lerp(
                returnStartOrthographicSize,
                originalOrthographicSize,
                easedProgress);
        }
        else
        {
            cameraToZoom.fieldOfView = Mathf.Lerp(
                returnStartFieldOfView,
                originalFieldOfView,
                easedProgress);
        }

        if (progress >= 1f)
        {
            if (cameraControllerToPause != null && cameraControllerWasEnabled)
            {
                cameraControllerToPause.enabled = true;
            }

            state = GameState.WaitingForStart;
            RestoreFishingUIs();
        }
    }

    private void HideFishingUIs()
    {
        int uiCount = uiToHideDuringFishing == null ? 0 : uiToHideDuringFishing.Length;
        uiActiveStatesBeforeFishing = new bool[uiCount];

        for (int i = 0; i < uiCount; i++)
        {
            GameObject ui = uiToHideDuringFishing[i];
            if (ui != null)
            {
                uiActiveStatesBeforeFishing[i] = ui.activeSelf;
            }
        }

        for (int i = 0; i < uiCount; i++)
        {
            if (uiToHideDuringFishing[i] != null)
            {
                uiToHideDuringFishing[i].SetActive(false);
            }
        }
    }

    private void RestoreFishingUIs()
    {
        if (uiActiveStatesBeforeFishing == null || uiToHideDuringFishing == null)
        {
            return;
        }

        int count = Mathf.Min(uiToHideDuringFishing.Length, uiActiveStatesBeforeFishing.Length);
        for (int i = 0; i < count; i++)
        {
            GameObject ui = uiToHideDuringFishing[i];
            if (ui != null)
            {
                ui.SetActive(uiActiveStatesBeforeFishing[i]);
            }
        }

        uiActiveStatesBeforeFishing = null;
    }

    private Vector2 GetEffectiveSpawnRegionSize()
    {
        Vector2 canvasSize = minigameUI.CanvasRect.rect.size;
        float halfWidth = Mathf.Max(20f, canvasSize.x * 0.5f - 12f);
        float halfHeight = Mathf.Max(20f, canvasSize.y * 0.5f - 12f);
        float width = Mathf.Min(spawnRegionRadius * 2f * Mathf.Max(0.1f, spawnRegionAspect.x), halfWidth * 2f);
        float height = Mathf.Min(spawnRegionRadius * 2f * Mathf.Max(0.1f, spawnRegionAspect.y), halfHeight * 2f);
        return new Vector2(width, height);
    }

    private Vector3 GetWorldPosition(Vector2 screenPosition, Vector3 fallbackPosition)
    {
        float planeZ = activePuddle != null
            ? activePuddle.transform.position.z
            : waterAnimation != null
                ? waterAnimation.transform.position.z
                : fallbackPosition.z;
        Ray ray = cameraToZoom.ScreenPointToRay(screenPosition);
        Plane plane = new Plane(Vector3.forward, new Vector3(0f, 0f, planeZ));
        if (plane.Raycast(ray, out float distance))
        {
            Vector3 worldPosition = ray.GetPoint(distance);
            return new Vector3(worldPosition.x, worldPosition.y, fallbackPosition.z);
        }

        return fallbackPosition;
    }

    private bool TryGetPointerPress(out Vector2 pointerPosition)
    {
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pointerPosition = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pointerPosition = Mouse.current.position.ReadValue();
            return true;
        }

        pointerPosition = default;
        return false;
    }

    private float RandomRange(Vector2 range)
    {
        return Random.Range(Mathf.Min(range.x, range.y), Mathf.Max(range.x, range.y));
    }
}
