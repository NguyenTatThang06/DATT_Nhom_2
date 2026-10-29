
using UnityEngine;

public class MissionMarkerBounce : MonoBehaviour
{
    [Header("Arrow Reference")]
    [SerializeField] private RectTransform arrow;

    [Header("Bounce Settings")]
    [Tooltip("Biên độ nhún của mũi tên theo đơn vị UI.")]
    [SerializeField, Min(0f)]
    private float bounceHeight = 10f;

    [Tooltip("Tốc độ nhún. Giá trị lớn hơn làm mũi tên chuyển động nhanh hơn.")]
    [SerializeField, Min(0.1f)]
    private float bounceSpeed = 3f;

    private Vector2 arrowStartPosition;

    private void Awake()
    {
        // Tự tìm MissionArrow nếu chưa gán trong Inspector.
        if (arrow == null)
        {
            Transform found = transform.Find("MissionArrow");

            if (found != null)
            {
                arrow = found as RectTransform;
            }
        }

        if (arrow == null)
        {
            Debug.LogError(
                "MissionMarkerBounce: Không tìm thấy MissionArrow. " +
                "Hãy gán đối tượng UI MissionArrow trong Inspector.",
                this
            );

            enabled = false;
            return;
        }

        // Lưu vị trí ban đầu của mũi tên trong Canvas.
        arrowStartPosition = arrow.anchoredPosition;
    }

    private void Update()
    {
        if (arrow == null)
            return;

        // Dao động quanh vị trí ban đầu, lên rồi xuống liên tục.
        float offset = Mathf.Sin(
            Time.unscaledTime * bounceSpeed
        ) * bounceHeight;

        arrow.anchoredPosition = arrowStartPosition
            + Vector2.up * offset;
    }

    private void OnDisable()
    {
        // Trả mũi tên về vị trí ban đầu khi tắt hiệu ứng.
        if (arrow != null)
        {
            arrow.anchoredPosition = arrowStartPosition;
        }
    }
}
