using UnityEngine;

public class MusicMiniGameUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Transform keyContainer;     // Kéo đối tượng KeyContainer vào đây
    [SerializeField] private GameObject noteButtonPrefab; // Kéo Prefab NoteButtonPrefab vào đây

    private string[] noteNames = { "Do", "Re", "Mi", "Fa", "Sol", "La", "Si" };

    private void Start()
    {
        GenerateInstrumentUI();
    }

    private void GenerateInstrumentUI()
    {
        if (keyContainer == null || noteButtonPrefab == null) return;

        // Xóa cũ nếu có
        foreach (Transform child in keyContainer)
        {
            Destroy(child.gameObject);
        }

        // Sinh ra 7 nút nốt nhạc từ Do đến Si
        for (int i = 0; i < 7; i++)
        {
            GameObject buttonObj = Instantiate(noteButtonPrefab, keyContainer);
            NoteButtonUI noteUI = buttonObj.GetComponent<NoteButtonUI>();
            
            if (noteUI != null)
            {
                noteUI.SetupNote(i, noteNames[i]);
            }
        }
    }
}