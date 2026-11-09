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
        if (parentPen != null && parentPen.isStressed)
        {
            Debug.Log($"[StressIcon] Vào Minigame cứu chuồng {parentPen.penID}");

            // Gửi ID của CHUỒNG qua Minigame thay vì 1 con bò
            Minigame6Bridge.targetAnimalID = parentPen.penID;
            
            SceneManager.LoadScene("Mini Game 6"); 
        }
    }
}