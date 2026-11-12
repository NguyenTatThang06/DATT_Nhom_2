using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class OpenShop : MonoBehaviour
{
    [SerializeField] private GameObject panelToOpen;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(OpenPanel);
    }

    private void OpenPanel()
    {
        if (panelToOpen == null)
        {
            Debug.LogError($"{name}: Chưa gán panelToOpen trong Inspector.", this);
            return;
        }

        panelToOpen.SetActive(true);
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(OpenPanel);
        }
    }
}
