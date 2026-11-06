using UnityEngine;

public class TreeMinigame : MonoBehaviour
{
    public GameObject chopButton;
    public PlayerController playerController;
    public SwipeMinigame swipeMinigame;
    public TreeCameraZoom cameraZoom;
    public TreeInteract treeInteract;
    public GameObject closeButton;
    public GameObject axe;

    public void OpenMinigame()
    {
        treeInteract.isChopping = true;

        gameObject.SetActive(true);
        chopButton.SetActive(false);

        playerController.enabled = false;

        // Hiện rìu
        if (axe != null)
        {
            axe.SetActive(true);
        }

        swipeMinigame.ResetMinigame();
    }
    
    public void CloseMinigame()
    {
        gameObject.SetActive(false);
        chopButton.SetActive(false);

        playerController.enabled = true;

        // Reset trạng thái đang chặt
        if (treeInteract != null)
        {
            treeInteract.isChopping = false;
        }

        // Ẩn rìu
        if (axe != null)
        {
            axe.SetActive(false);
        }

        if (cameraZoom != null)
        {
            cameraZoom.ZoomOut();
        }
    }
}