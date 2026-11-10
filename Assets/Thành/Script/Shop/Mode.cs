using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class Mode : MonoBehaviour
{
    [System.Serializable]
    private class ButtonPanel
    {
        public Button button;
        public GameObject panel;
    }

    [SerializeField] private ButtonPanel[] buttonPanels;

    private UnityAction[] clickHandlers;

    private void Awake()
    {
        if (buttonPanels == null || buttonPanels.Length == 0)
        {
            Debug.LogError($"{name}: Thêm ít nhất một cặp Button và Panel trong Inspector.", this);
            enabled = false;
            return;
        }

        clickHandlers = new UnityAction[buttonPanels.Length];
        HashSet<Button> registeredButtons = new HashSet<Button>();
        GameObject initiallyActivePanel = null;

        for (int i = 0; i < buttonPanels.Length; i++)
        {
            ButtonPanel entry = buttonPanels[i];
            if (entry == null || entry.button == null || entry.panel == null)
            {
                Debug.LogError($"{name}: Cặp Button/Panel tại vị trí {i} chưa được gán đầy đủ.", this);
                continue;
            }

            if (!registeredButtons.Add(entry.button))
            {
                Debug.LogError($"{name}: Button '{entry.button.name}' được gán nhiều lần.", this);
                continue;
            }

            if (entry.panel.activeSelf && initiallyActivePanel == null)
            {
                initiallyActivePanel = entry.panel;
            }

            GameObject targetPanel = entry.panel;
            clickHandlers[i] = () => ShowOnlyPanel(targetPanel);
            entry.button.onClick.AddListener(clickHandlers[i]);
        }

        HashSet<GameObject> processedPanels = new HashSet<GameObject>();
        foreach (ButtonPanel entry in buttonPanels)
        {
            if (entry == null || entry.panel == null || !processedPanels.Add(entry.panel))
            {
                continue;
            }

            entry.panel.SetActive(entry.panel == initiallyActivePanel);
        }
    }

    private void ShowOnlyPanel(GameObject selectedPanel)
    {
        HashSet<GameObject> processedPanels = new HashSet<GameObject>();
        foreach (ButtonPanel entry in buttonPanels)
        {
            if (entry == null || entry.panel == null || !processedPanels.Add(entry.panel))
            {
                continue;
            }

            entry.panel.SetActive(entry.panel == selectedPanel);
        }
    }

    private void OnDestroy()
    {
        if (buttonPanels == null || clickHandlers == null)
        {
            return;
        }

        for (int i = 0; i < buttonPanels.Length && i < clickHandlers.Length; i++)
        {
            if (buttonPanels[i] != null && buttonPanels[i].button != null && clickHandlers[i] != null)
            {
                buttonPanels[i].button.onClick.RemoveListener(clickHandlers[i]);
            }
        }
    }
}
