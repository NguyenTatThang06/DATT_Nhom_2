using UnityEngine;
using UnityEngine.UI;

public class ToolButtonUI : MonoBehaviour
{
    [Header("Tool")]
    [SerializeField] private ToolType toolType;

    [Header("Selection Visual")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = new Color(1f, 0.85f, 0.3f, 1f);

    private Button button;
    private Image buttonImage;

    private void Awake()
    {
        button = GetComponent<Button>();
        buttonImage = GetComponent<Image>();

        if (button == null)
        {
            Debug.LogError(
                $"{gameObject.name}: ToolButtonUI cần nằm trên GameObject có Button component."
            );

            return;
        }

        if (buttonImage == null)
        {
            Debug.LogError(
                $"{gameObject.name}: Không tìm thấy Image component trên Button."
            );

            return;
        }

        button.onClick.AddListener(OnButtonClicked);
    }

    private void Update()
    {
        if (ToolManager.Instance == null)
            return;

        bool isSelected =
            ToolManager.Instance.CurrentTool == toolType;

        buttonImage.color =
            isSelected
                ? selectedColor
                : normalColor;
    }

    private void OnButtonClicked()
    {
        if (ToolManager.Instance == null)
        {
            Debug.LogError(
                "Không tìm thấy ToolManager trong Scene."
            );

            return;
        }

        ToolManager.Instance.SelectTool(toolType);

        Debug.Log(
            $"Button {gameObject.name} selected tool: {toolType}"
        );
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(OnButtonClicked);
        }
    }
}