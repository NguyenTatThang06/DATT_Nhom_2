using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class CloseShop : MonoBehaviour
{
    [SerializeField] private GameObject shopPanel;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(CloseShopPanel);
    }

    private void CloseShopPanel()
    {
        if (shopPanel == null)
        {
            Debug.LogError($"{name}: Chưa gán shopPanel trong Inspector.", this);
            return;
        }

        shopPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(CloseShopPanel);
        }
    }
}
