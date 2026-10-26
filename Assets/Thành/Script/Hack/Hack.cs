using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class Hack : MonoBehaviour
{
    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(SetCurrenciesTo9999);
    }

    private void SetCurrenciesTo9999()
    {
        if (CoinManager.Instance == null)
        {
            Debug.LogError($"{name}: Không tìm thấy CoinManager trong scene.", this);
            return;
        }

        CoinManager.Instance.SetCurrencyBalances(9999, 9999);
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(SetCurrenciesTo9999);
        }
    }
}
