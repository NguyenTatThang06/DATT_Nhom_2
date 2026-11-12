
using UnityEngine;

public class TreeMinigame : MonoBehaviour
{
    public SwipeMinigame swipeMinigame;
    public TreeCameraZoom cameraZoom;
    public GameObject closeButton;

    public void OpenMinigame()
    {
        gameObject.SetActive(true);

        if (cameraZoom != null)
        {
            cameraZoom.ZoomIn();
        }

        if (swipeMinigame != null)
        {
            swipeMinigame.ResetMinigame();
        }
    }


    public void CloseMinigame()
    {
        // Zoom camera trở lại
        if (swipeMinigame != null &&
            swipeMinigame.cameraZoom != null)
        {
            swipeMinigame.cameraZoom.ZoomOut();
        }

        // Đóng Scene minigame
        TreeMinigameSession.Close();
    }
}
