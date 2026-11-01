using UnityEngine;

public class TreeMinigame : MonoBehaviour
{
    public GameObject chopButton;
    public PlayerController playerController;
    public SwipeMinigame swipeMinigame;
    public TreeCameraZoom cameraZoom;
    public TreeInteract treeInteract;
    public GameObject closeButton;

    public void OpenMinigame()
    {
        treeInteract.isChopping = true;

        gameObject.SetActive(true);
        chopButton.SetActive(false);

        playerController.enabled = false;

        swipeMinigame.ResetMinigame();
    }

    public void CloseMinigame()
    {
        gameObject.SetActive(false);
        chopButton.SetActive(false);

        playerController.enabled = true;

        if (cameraZoom != null)
        {
            cameraZoom.ZoomOut();
        }
    }
}