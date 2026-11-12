using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class SwipeMinigame : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private Image directionImage;
    [SerializeField] private Transform progressParent;
    [SerializeField] private Image progressStepPrefab;

    [SerializeField] private Sprite progressImage1;
    [SerializeField] private Sprite progressImage2;

    private Image[] progressSteps;
    private Vector2 startPosition;

    private float minSwipeDistance = 100f;

    // 6 hướng, nhưng sẽ lặp lại cho 12 nhịp
    private string[] directions = { "↑", "→", "↓", "←", "↑", "→" };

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
        feedbackScript.Show(result);
    }

    public void InitializeFromSession()
    {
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
            return;
        }

        string playerDirection;

        if (Mathf.Abs(swipe.x) > Mathf.Abs(swipe.y))
        {
            playerDirection = swipe.x > 0 ? "→" : "←";
        }
        else
        {
            playerDirection = swipe.y > 0 ? "↑" : "↓";
        }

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
                    trunkAnimator.SetTrigger("Fall");

                    StartCoroutine(WaitForTrunkFall());
                }
            }
        }

        else
        {
            Debug.Log("SAI! PHẢI VUỐT " + correctDirection);

            ShowFeedback("MISS");
        }
    }


    private void CreateProgress()
    {
        // XÓA TOÀN BỘ progress cũ
        foreach (Transform child in progressParent)
        {
            Destroy(child.gameObject);
        }

        // TẠO ĐÚNG 12 VÒNG
        progressSteps = new Image[swipeTimes.Length];

        for (int i = 0; i < swipeTimes.Length; i++)
        {
            progressSteps[i] = Instantiate(
                progressStepPrefab,
                progressParent
            );

            // Phóng to progress lên 1.3 lần
            progressSteps[i].transform.localScale = Vector3.one * 1.3f;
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

            if (elapsed >= swipeTimes[beatIndex])
            {
                currentBeatTime = swipeTimes[beatIndex];

                string currentDirection =
                    directions[beatIndex % directions.Length];

                UpdateDirectionImage(currentDirection);
                directionImage.gameObject.SetActive(true);

                canSwipe = true;

                beatIndex++;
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
        // Dừng coroutine cũ
        StopAllCoroutines();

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
        audioSource.time = 0f;
        audioSource.Play();

        // Chạy lại nhịp
        StartCoroutine(BeatRoutine());
    }

    private void UpdateDirectionImage(string direction)
    {
        switch (direction)
        {
            case "→":
                directionImage.rectTransform.localRotation = Quaternion.Euler(0, 0, 0);
                break;

            case "↓":
                directionImage.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
                break;

            case "←":
                directionImage.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
                break;

            case "↑":
                directionImage.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
                break;
        }
    }

    private IEnumerator ShakeTree()
    {
        Quaternion originalRotation = tree.localRotation;

        tree.localRotation = Quaternion.Euler(0, 0, 5f);
        yield return new WaitForSeconds(0.05f);

        tree.localRotation = Quaternion.Euler(0, 0, -5f);
        yield return new WaitForSeconds(0.05f);

        tree.localRotation = Quaternion.Euler(0, 0, 3f);
        yield return new WaitForSeconds(0.05f);

        tree.localRotation = originalRotation;
    }


    private IEnumerator WaitForTrunkFall()
    {
        // Chờ Trunk ngã xong
        yield return new WaitForSeconds(1.2f);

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
        yield return new WaitForSeconds(5f);

        // Fade Trunk từ từ
        float fadeDuration = 2f;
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
}