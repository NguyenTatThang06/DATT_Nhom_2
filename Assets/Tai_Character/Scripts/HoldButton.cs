using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;

public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private float holdTime = 1f;
    [SerializeField] private Button button;
    [SerializeField] private float pressedScale = 0.9f;

    private Vector3 normalScale;
    private Coroutine holdCoroutine;

    private void Awake()
    {
        if (button == null)
            button = GetComponent<Button>();

        normalScale = transform.localScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        Debug.Log("🟢 HOLD BUTTON: POINTER DOWN");

        transform.localScale = normalScale * pressedScale;
        holdCoroutine = StartCoroutine(HoldRoutine());
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Debug.Log("🔴 HOLD BUTTON: POINTER UP");

        transform.localScale = normalScale;

        if (holdCoroutine != null)
        {
            StopCoroutine(holdCoroutine);
            holdCoroutine = null;
        }
    }

    private IEnumerator HoldRoutine()
    {
        yield return new WaitForSeconds(holdTime);

        Debug.Log("🟡 HOLD BUTTON: ONCLICK INVOKE");

        button.onClick.Invoke();
        holdCoroutine = null;
    }
}