using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ClosePanel : MonoBehaviour
{
    [SerializeField] private GameObject targetPanel;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(CloseTargetPanel);
    }

    private void CloseTargetPanel()
    {
        if (targetPanel == null)
        {
            Debug.LogError($"{name}: Chưa gán targetPanel trong Inspector.", this);
            return;
        }

        targetPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(CloseTargetPanel);
        }
    }
}
