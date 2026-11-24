using UnityEngine;
using UnityEngine.SceneManagement;

public class StressIconClick : MonoBehaviour
{
    public AnimalPenManager parentPen; // Kéo script của cái Chuồng vào đây

    private void Awake()
    {
        if (parentPen == null) parentPen = GetComponentInParent<AnimalPenManager>();
    }

    private void OnMouseDown()
{
    if (parentPen == null || !parentPen.CanStartMinigame())
        return;

    // Lưu trạng thái chuồng trước khi vào Minigame.
    Minigame6Bridge.CapturePen(parentPen);

    // Lưu tiến độ chuồng.
    if (AnimalManager.Instance != null)
        AnimalManager.Instance.SavePensToCloud();

    Debug.Log($"[StressIcon] Mở Minigame 6 cho chuồng {parentPen.penID}");

    SceneManager.LoadScene("Mini Game 6");
}
}