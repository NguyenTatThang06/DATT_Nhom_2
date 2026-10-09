using UnityEngine;

public class TreeInteract : MonoBehaviour
{
    [SerializeField] private GameObject chopButton;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("PLAYER ĐÃ VÀO VÙNG CHẶT CÂY");
            chopButton.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("PLAYER ĐÃ RA KHỎI VÙNG CHẶT CÂY");

            if (chopButton != null)
            {
                chopButton.SetActive(false);
            }
        }
    }
}