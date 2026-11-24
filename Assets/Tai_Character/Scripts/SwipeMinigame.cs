o0iusing UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class SwipeMinigame : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private Image directionImage;
    [SerializeField] private Transform progressParent;
    [SerializeField] private Image progressStepPrefab;

    [Header("Arrow Positions")]
    [SerializeField] private RectTransform arrowTopLeft;
    [SerializeField] private RectTransform arrowTopRight;
    [SerializeField] private RectTransform arrowLeft;
    [SerializeField] private RectTransform arrowRight;
    [SerializeField] private RectTransform arrowBottomLeft;
    [SerializeField] private RectTransform arrowBottomRight;
    [SerializeField] private RectTransform arrowTarget;

    [Header("Arrow Effects")]
    [SerializeField] private float arrowMoveDuration = 0.22f;
    [SerializeField] private float missShakeStrength = 12f;
    [SerializeField] private float missShakeSpeed = 35f;

    private Coroutine arrowEffectRoutine;

    private Image currentArrow;
    private List<GameObject> spawnedArrows = new List<GameObject>();

    [SerializeField] private Sprite progressImage1;
    [SerializeField] private Sprite progressImage2;

    private Image[] progressSteps;
    private Vector2 startPosition;

    private float minSwipeDistance = 100f;

    // 6 hướng, nhưng sẽ lặp lại cho 12 nhịp
    private string[] directions = { "↖", "↗", "←", "→", "↙", "↘" };
    private int currentIndex = 0;
    private bool isCompleted = false;
    public TreeMinigame treeMinigame;
    public TreeInteract treeInteract;
    public TreeReward treeReward;

    public GameObject feedbackPrefab;
    public Transform feedbackSpawnPoint;
    public Transform feedbackParent;
    public Canvas feedbackCanvas;
    public AudioSource audioSource;
    public AudioSource chopSound;
    public Transform tree;
    public SpriteRenderer trunkRenderer;
    public Animator trunkAnimator;
    public GameObject patch;
    public GameObject fruits;
    public TreeCameraZoom cameraZoom;
    public ParticleSystem hitParticles;
    public ParticleSystem endParticles;
    // public Sword axeSword;

    // 12 nhịp
    private float[] swipeTimes =
    {
        0.5f,
        1.0f,
        1.5f,
        2.5f,
        3.0f,
        4.0f,
        4.5f,
        5.5f,
        6.0f,
        7.0f,
        8.0f,
        9.0f
    };

    private int beatIndex = 0;
    private float currentBeatTime = 0f;
    private bool canSwipe = false;

    [Header("Minigame Speed")]
    [SerializeField, Range(0.5f, 1f)]
    private float speedMultiplier = 0.8f;

    private bool isFalling = false;
    


    void ShowFeedback(string result)
    {
        GameObject feedback = Instantiate(
            feedbackPrefab,
            feedbackParent
        );

        Vector2 screenPosition = Camera.main.WorldToScreenPoint(
            feedbackSpawnPoint.position
        );

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            feedbackCanvas.transform as RectTransform,
            screenPosition,
            feedbackCanvas.worldCamera,
            out Vector2 localPosition
        );

        feedback.GetComponent<RectTransform>().localPosition = localPosition;

        SwipeFeedback feedbackScript = feedback.GetComponent<SwipeFeedback>();
        feedbackScript.Show(result, speedMultiplier);
    }

    public void InitializeFromSession()
    {
        ShuffleDirections();

        treeInteract = TreeMinigameSession.CurrentTree;

        if (treeInteract == null)
        {
            Debug.LogError("Không tìm thấy cây đang được chặt!");
            return;
        }

        // Lấy cây
        tree = treeInteract.transform;

        // Lấy các thành phần trên cây
        treeReward = treeInteract.GetComponent<TreeReward>();

        Transform trunk = FindChildRecursive(tree, "Trunk");
        if (trunk != null)
        {
            trunkRenderer = trunk.GetComponent<SpriteRenderer>();
            trunkAnimator = trunk.GetComponent<Animator>();
        }

        Transform patchTransform = FindChildRecursive(tree, "Patch");
        patch = patchTransform != null ? patchTransform.gameObject : null;

        Transform fruitsTransform = FindChildRecursive(tree, "Fruits");
        fruits = fruitsTransform != null ? fruitsTransform.gameObject : null;

        Transform hitTransform = FindChildRecursive(tree, "HitParticles");
        hitParticles = hitTransform != null
            ? hitTransform.GetComponent<ParticleSystem>()
            : null;

        Transform endTransform = FindChildRecursive(tree, "EndParticles");
        endParticles = endTransform != null
            ? endTransform.GetComponent<ParticleSystem>()
            : null;

        Transform feedbackPoint = FindChildRecursive(tree, "FeedbackSpawnPoint");
        if (feedbackPoint != null)
            feedbackSpawnPoint = feedbackPoint;

        // Tìm Camera Zoom
        cameraZoom = tree.GetComponentInChildren<TreeCameraZoom>(true);

        if (cameraZoom == null && Camera.main != null)
            cameraZoom = Camera.main.GetComponent<TreeCameraZoom>();

        if (cameraZoom == null)
            cameraZoom = FindFirstObjectByType<TreeCameraZoom>();

        if (cameraZoom != null)
        {
            cameraZoom.SetSpeedMultiplier(speedMultiplier);
        }

        // Kiểm tra các reference
        Debug.Log("Đã kết nối cây: " + tree.name);
        Debug.Log("TreeReward: " + (treeReward != null));
        Debug.Log("TrunkRenderer: " + (trunkRenderer != null));
        Debug.Log("TrunkAnimator: " + (trunkAnimator != null));
        Debug.Log("Patch: " + (patch != null));
        Debug.Log("Fruits: " + (fruits != null));
        Debug.Log("HitParticles: " + (hitParticles != null));
        Debug.Log("EndParticles: " + (endParticles != null));
        Debug.Log("CameraZoom: " + (cameraZoom != null));
    }

    private Transform FindChildRecursive(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName)
                return child;

            Transform result = FindChildRecursive(child, childName);

            if (result != null)
                return result;
        }

        return null;
    }

    private void Start()
    {
        Debug.Log("SWIPE MINIGAME STARTED");

        Debug.Log("CURRENT TREE: " +
            (TreeMinigameSession.CurrentTree != null
            ? TreeMinigameSession.CurrentTree.name
            : "NULL"));

    directionImage.gameObject.SetActive(false);
    directionImage.color = Color.white;

    InitializeFromSession();

        if (trunkAnimator != null)
            trunkAnimator.enabled = false;

        if (cameraZoom != null)
            cameraZoom.ZoomIn();

        ResetMinigame();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isCompleted) return;

        startPosition = eventData.position;
    }


    public void OnPointerUp(PointerEventData eventData)
    {
        if (isCompleted) return;

        if (!canSwipe) return;

        canSwipe = false;

        Vector2 swipe = eventData.position - startPosition;

        if (swipe.magnitude < minSwipeDistance)
        {
            Debug.Log("VUỐT QUÁ NGẮN");
            ShowFeedback("MISS");

            arrowEffectRoutine = StartCoroutine(
                ArrowMissEffect(GetMissDuration())
            );
            
            return;
        }

        float angle = Mathf.Atan2(swipe.y, swipe.x) * Mathf.Rad2Deg;

        if (angle < 0)
            angle += 360f;

        string playerDirection;

        // Phải
        if (angle <= 22.5f || angle >= 337.5f)
            playerDirection = "→";

        // Chéo trên phải
        else if (angle < 67.5f)
            playerDirection = "↗";

        // Chéo trên trái
        else if (angle < 112.5f)
        {
            ShowFeedback("MISS");

            arrowEffectRoutine = StartCoroutine(
                ArrowMissEffect(GetMissDuration())
            );

            return;
        }
        else if (angle < 157.5f)
            playerDirection = "↖";

        // Trái
        else if (angle < 202.5f)
            playerDirection = "←";

        // Chéo dưới trái
        else if (angle < 247.5f)
            playerDirection = "↙";

        // Chéo dưới phải
        else if (angle < 292.5f)
        {
            ShowFeedback("MISS");

            arrowEffectRoutine = StartCoroutine(
                ArrowMissEffect(GetMissDuration())
            );

            return;
        }
        else
            playerDirection = "↘";

        CheckDirection(playerDirection);
    }


    private void CheckDirection(string playerDirection)
    {
        string correctDirection =
            directions[(beatIndex - 1) % directions.Length];

        if (playerDirection == correctDirection)
        {
            Debug.Log("ĐÚNG! VUỐT " + playerDirection);

            ShowFeedback("PERFECT");

            arrowEffectRoutine = StartCoroutine(ArrowMoveToTarget());

            // // Slash khi PERFECT
            // if (axeSword != null)
            // {
            //     axeSword.PlaySlash();
            // }

            // HitParticles
            if (hitParticles != null)
            {
                hitParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                hitParticles.Play();
            }

            // Phát tiếng chặt cây
            chopSound.Play();

            // Rung cây
            StartCoroutine(ShakeTree());

            // Tăng progress
            currentIndex++;

            UpdateProgress();

            // Đủ 5 lần PERFECT
            if (currentIndex >= 5)
            {
                if (endParticles != null)
                {
                    endParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    endParticles.Play();
                }

                isCompleted = true;
                isFalling = true;

                Debug.Log("ĐỦ 5 PERFECT - TRUNK ĐANG ĐỔ!");

                if (patch != null)
                {
                    patch.SetActive(false);
                }

                if (fruits != null)
                {
                    fruits.SetActive(false);
                }

                if (trunkAnimator != null)
                {
                    trunkAnimator.enabled = true;
                    trunkAnimator.speed = speedMultiplier;
                    trunkAnimator.SetTrigger("Fall");

                    StartCoroutine(WaitForTrunkFall());
                }
            }
        }

        else
        {
            Debug.Log("SAI! PHẢI VUỐT " + correctDirection);

            ShowFeedback("MISS");

            // Mũi tên rung và chuyển đỏ
            arrowEffectRoutine = StartCoroutine(
                ArrowMissEffect(GetMissDuration())
            );
        }
    }



    private void CreateProgress()
    {
        // XÓA TOÀN BỘ progress cũ
        foreach (Transform child in progressParent)
        {
            Destroy(child.gameObject);
        }

        // Chỉ tạo 5 ô Progress
        progressSteps = new Image[5];

        for (int i = 0; i < 5; i++)
        {
            progressSteps[i] = Instantiate(
                progressStepPrefab,
                progressParent
            );

            progressSteps[i].transform.localScale = Vector3.one;
        }

        UpdateProgress();
    }



    private void UpdateProgress()
    {
        if (progressSteps == null) return;

        for (int i = 0; i < progressSteps.Length; i++)
        {
            if (i < currentIndex)
            {
                // Đã vuốt đúng → Image 2
                progressSteps[i].sprite = progressImage2;
            }
            else
            {
                // Chưa vuốt → Image 1
                progressSteps[i].sprite = progressImage1;
            }

            // Không đổi màu/scale nữa
            progressSteps[i].color = Color.white;
            progressSteps[i].transform.localScale = Vector3.one;
        }
    }


    private IEnumerator BeatRoutine()
    {
        float startTime = Time.time;

        while (!isCompleted && beatIndex < swipeTimes.Length)
        {
            float elapsed = Time.time - startTime;

            if (elapsed >= swipeTimes[beatIndex] / speedMultiplier)
            {
                currentBeatTime = swipeTimes[beatIndex] / speedMultiplier;

                // Chờ hết hiệu ứng mũi tên trước đó
                while (arrowEffectRoutine != null)
                {
                    yield return null;
                }

                // Nếu nhịp trước không được vuốt, tự xóa mũi tên
                if (currentArrow != null)
                {
                    spawnedArrows.Remove(currentArrow.gameObject);
                    Destroy(currentArrow.gameObject);
                    currentArrow = null;
                }

                string currentDirection =
                    directions[beatIndex % directions.Length];

                ShowDirection(currentDirection);

                canSwipe = true;

                beatIndex++;

                yield return new WaitUntil(() =>
                !canSwipe || Time.time - startTime >=
                currentBeatTime + GetMissDuration()
            );

            // Nếu hết nhịp mà chưa vuốt
            if (canSwipe && currentArrow != null)
            {
                canSwipe = false;

                spawnedArrows.Remove(currentArrow.gameObject);
                Destroy(currentArrow.gameObject);

                currentArrow = null;
            }
            }

            yield return null;
        }

        // Nếu đã đủ 5 PERFECT
        // thì FallTree() sẽ tự đóng minigame
        if (isFalling)
        {
            yield break;
        }

        // Chưa đủ 5 PERFECT
        // → chờ nhạc hết
        yield return new WaitUntil(() => !audioSource.isPlaying);

        if (cameraZoom != null)
        cameraZoom.ZoomOut();

        TreeMinigameSession.Close();
    }


    public void ResetMinigame()
    {
        // Xóa toàn bộ mũi tên đã tạo từ lượt trước
        foreach (GameObject arrow in spawnedArrows)
        {
            if (arrow != null)
            {
                Destroy(arrow);
            }
        }

        spawnedArrows.Clear();
        currentArrow = null;

        // Dừng coroutine cũ
        StopAllCoroutines();
        arrowEffectRoutine = null;

        // Reset toàn bộ trạng thái
        beatIndex = 0;
        currentBeatTime = 0f;
        canSwipe = false;
        isCompleted = false;
        isFalling = false;
        currentIndex = 0;

        // Hiện lại Trunk và reset alpha
        if (trunkRenderer != null)
        {
            trunkRenderer.gameObject.SetActive(true);

            Color color = trunkRenderer.color;
            color.a = 1f;
            trunkRenderer.color = color;
        }

        if (trunkAnimator != null)
        {
            trunkAnimator.enabled = false;
        }

        // tree.gameObject.SetActive(true);

        // Hiện lại progress khi bắt đầu Mini Game
        progressParent.gameObject.SetActive(true);
        CreateProgress();

        directionImage.gameObject.SetActive(false);

        // Chạy nhạc lại từ đầu
        audioSource.Stop();
        audioSource.pitch = speedMultiplier;
        audioSource.time = 0f;
        audioSource.Play();

        // Chạy lại nhịp
        StartCoroutine(BeatRoutine());
    }

    private void UpdateDirectionImage(string direction)
    {
        if (currentArrow == null) return;

        switch (direction)
        {
            case "→":
                currentArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 0);
                break;

            case "↗":
                currentArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                break;

            case "↖":
                currentArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 135);
                break;

            case "←":
                currentArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
                break;

            case "↙":
                currentArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 225);
                break;

            case "↘":
                currentArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 315);
                break;
        }
    }

    private IEnumerator ShakeTree()
    {
        Quaternion originalRotation = tree.localRotation;

        tree.localRotation = Quaternion.Euler(0, 0, 5f);
        yield return new WaitForSeconds(0.05f / speedMultiplier);

        tree.localRotation = Quaternion.Euler(0, 0, -5f);
        yield return new WaitForSeconds(0.05f / speedMultiplier);

        tree.localRotation = Quaternion.Euler(0, 0, 3f);
        yield return new WaitForSeconds(0.05f / speedMultiplier);

        tree.localRotation = originalRotation;
    }


    private IEnumerator WaitForTrunkFall()
    {
        // Chờ mũi tên PERFECT cuối cùng bay đến đích
        while (arrowEffectRoutine != null)
        {
            yield return null;
        }

        // Xóa các mũi tên MISS còn lại
        foreach (GameObject arrow in spawnedArrows)
        {
            if (arrow != null)
            {
                Destroy(arrow);
            }
        }

        spawnedArrows.Clear();
        currentArrow = null;

        // Chờ Trunk ngã xong
        yield return new WaitForSeconds(1.2f / speedMultiplier);
        // Zoom camera ra
        if (cameraZoom != null)
        {
            cameraZoom.ZoomOut();
        }

        if (treeMinigame != null && treeMinigame.closeButton != null)
        {
            treeMinigame.closeButton.SetActive(false);
        }

        // Tắt UI Mini Game
        directionImage.gameObject.SetActive(false);
        progressParent.gameObject.SetActive(false);

        // Đánh dấu cây đã chặt
        if (treeInteract != null)
        {
            treeInteract.TreeIsCutDown();
        }

        // Thả phần thưởng
        if (treeReward != null)
        {
            treeReward.DropRewards();
        }

        // Trunk nằm dưới đất 5 giây
        yield return new WaitForSeconds(5f / speedMultiplier);

        // Fade Trunk từ từ
        float fadeDuration = 2f / speedMultiplier;
        float time = 0f;

        Color startColor = trunkRenderer.color;

        while (time < fadeDuration)
        {
            time += Time.deltaTime;

            float alpha = Mathf.Lerp(1f, 0f, time / fadeDuration);

            trunkRenderer.color = new Color(
                startColor.r,
                startColor.g,
                startColor.b,
                alpha
            );

            yield return null;
        }

        Color finalColor = trunkRenderer.color;
        finalColor.a = 0f;
        trunkRenderer.color = finalColor;

        trunkRenderer.gameObject.SetActive(false);

        // Đóng Scene minigame sau khi hoàn tất
        TreeMinigameSession.Close();
    }

    private void ShuffleDirections()
    {
        for (int i = directions.Length - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            string temp = directions[i];
            directions[i] = directions[randomIndex];
            directions[randomIndex] = temp;
        }
    }

    private RectTransform GetArrowPosition(string direction)
    {
        switch (direction)
        {
            case "↘": return arrowTopLeft;
            case "↙": return arrowTopRight;
            case "→": return arrowLeft;
            case "←": return arrowRight;
            case "↗": return arrowBottomLeft;
            case "↖": return arrowBottomRight;
        }

        return null;
    }

    private void ShowDirection(string direction)
    {
        RectTransform spawnPoint = GetArrowPosition(direction);

        if (spawnPoint == null || arrowTarget == null)
        {
            Debug.LogError("Chưa gán đủ Arrow Position hoặc ArrowTarget!");
            return;
        }

        Image newArrow = Instantiate(
            directionImage,
            directionImage.transform.parent
        );

        newArrow.gameObject.SetActive(true);
        newArrow.raycastTarget = false;
        newArrow.gameObject.name = "SpawnedArrow";

        currentArrow = newArrow;
        spawnedArrows.Add(newArrow.gameObject);

        RectTransform arrowRect = newArrow.rectTransform;
        arrowRect.position = spawnPoint.position;
        arrowRect.localRotation = Quaternion.identity;

        newArrow.color = Color.white;

        UpdateDirectionImage(direction);
    }

    private IEnumerator ArrowMoveToTarget()
    {
        if (currentArrow == null)
        {
            arrowEffectRoutine = null;
            yield break;
        }

        Image arrowToMove = currentArrow;
        RectTransform arrowRect = arrowToMove.rectTransform;

        Vector3 startPosition = arrowRect.position;
        Vector3 targetPosition = arrowTarget.position;

        float time = 0f;
        float moveDuration = arrowMoveDuration / speedMultiplier;

        while (time < moveDuration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / moveDuration);

            arrowRect.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                t
            );

            yield return null;
        }

        // Đưa mũi tên đến đúng đích
        arrowRect.position = targetPosition;

        // Xóa mũi tên PERFECT sau khi bay đến đích
        spawnedArrows.Remove(arrowToMove.gameObject);
        Destroy(arrowToMove.gameObject);

        currentArrow = null;
        arrowEffectRoutine = null;
    }
    private IEnumerator ArrowMissEffect(float duration)
    {
        if (currentArrow == null)
        {
            arrowEffectRoutine = null;
            yield break;
        }

        Image missArrow = currentArrow;
        RectTransform arrowRect = missArrow.rectTransform;

        Vector2 originalPosition = arrowRect.anchoredPosition;
        Color originalColor = Color.white;

        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / duration);

            float shake = Mathf.Sin(
                time * missShakeSpeed * speedMultiplier
            ) * missShakeStrength * (1f - t);

            arrowRect.anchoredPosition = originalPosition
                + new Vector2(shake, 0f);

            missArrow.color = Color.Lerp(
                originalColor,
                Color.red,
                t
            );

            yield return null;
        }

        // Giữ màu đỏ sau khi rung
        arrowRect.anchoredPosition = originalPosition;
        missArrow.color = Color.red;

        // Xóa mũi tên MISS
        spawnedArrows.Remove(missArrow.gameObject);
        Destroy(missArrow.gameObject);

        currentArrow = null;
        arrowEffectRoutine = null;
    }

    private float GetMissDuration()
    {
        if (beatIndex < swipeTimes.Length)
        {
            float beatGap = swipeTimes[beatIndex] / speedMultiplier - currentBeatTime;

            return Mathf.Clamp(
                beatGap * 0.7f,
                0.18f / speedMultiplier,
                0.8f / speedMultiplier
            );
        }

        return 0.8f / speedMultiplier;
    }
}