using UnityEngine;

public class TreeMinigame : MonoBehaviour
{
    public GameObject chopButton;
    public PlayerController playerController;

    public void OpenMinigame()
    {
        gameObject.SetActive(true);
        chopButton.SetActive(false);

        playerController.enabled = false;
    }

    public void CloseMinigame()
    {
        gameObject.SetActive(false);
        chopButton.SetActive(true);

        playerController.enabled = true;
    }
}