using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class SinglePanelToggle : MonoBehaviour
{
    [Header("Target Panel")]
    [SerializeField] private GameObject targetPanel;

    [Header("Other Panels To Close")]
    [SerializeField] private GameObject[] otherPanels;

    [Header("Optional Sound")]
    [SerializeField] private AudioClip clickSound;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    private Button button;
    private AudioSource audioSource;

    private void Awake()
    {
        button = GetComponent<Button>();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        if (button != null)
        {
            button.onClick.AddListener(TogglePanel);
        }
    }

    private void TogglePanel()
    {
        if (clickSound != null)
        {
            audioSource.PlayOneShot(clickSound, volume);
        }

        if (targetPanel == null)
        {
            Debug.LogWarning($"{name}: Chưa gán targetPanel.");
            return;
        }

        bool shouldOpen = !targetPanel.activeSelf;

        foreach (GameObject panel in otherPanels)
        {
            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        if (shouldOpen)
        {
            targetPanel.SetActive(true);
        }
        else
        {
            targetPanel.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(TogglePanel);
        }
    }
}
