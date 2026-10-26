using UnityEngine;

public class Panel : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private GameObject[] uiSlots;

    private void OnEnable()
    {
        if (panel == null)
        {
            Debug.LogWarning($"{name}: Chưa gán panel trong Inspector.", this);
            return;
        }

        SetPanelAboveSlots();
        panel.SetActive(true);
    }

    private void SetPanelAboveSlots()
    {
        if (uiSlots == null || uiSlots.Length == 0)
        {
            Debug.LogWarning($"{name}: Chưa chọn UI nào trong uiSlots.", this);
            return;
        }

        Canvas panelCanvas = panel.GetComponent<Canvas>();
        if (panelCanvas == null)
        {
            panelCanvas = panel.AddComponent<Canvas>();
        }

        if (panelCanvas.isRootCanvas)
        {
            Debug.LogError($"{name}: Panel cần nằm bên trong một Canvas, không thể là Canvas gốc.", this);
            return;
        }

        Canvas topCanvas = null;
        foreach (GameObject ui in uiSlots)
        {
            if (ui == null)
            {
                continue;
            }

            Canvas uiCanvas = ui.GetComponentInParent<Canvas>(true);
            if (uiCanvas == null)
            {
                Debug.LogWarning($"{name}: UI '{ui.name}' không nằm trong Canvas.", ui);
                continue;
            }

            Canvas sortCanvas = uiCanvas.rootCanvas;
            Transform current = ui.transform;
            while (current != null)
            {
                Canvas currentCanvas = current.GetComponent<Canvas>();
                if (currentCanvas != null && currentCanvas.overrideSorting)
                {
                    sortCanvas = currentCanvas;
                    break;
                }

                current = current.parent;
            }

            if (topCanvas == null ||
                SortingLayer.GetLayerValueFromID(sortCanvas.sortingLayerID) >
                SortingLayer.GetLayerValueFromID(topCanvas.sortingLayerID) ||
                (sortCanvas.sortingLayerID == topCanvas.sortingLayerID &&
                 sortCanvas.sortingOrder > topCanvas.sortingOrder))
            {
                topCanvas = sortCanvas;
            }
        }

        if (topCanvas == null)
        {
            Debug.LogWarning($"{name}: Không tìm thấy Canvas hợp lệ cho các UI đã chọn.", this);
            return;
        }

        if (topCanvas.sortingOrder == 32767)
        {
            Debug.LogWarning($"{name}: Sorting Order của UI đã đạt giới hạn, panel không thể hiển thị cao hơn.", this);
            return;
        }

        panelCanvas.overrideSorting = true;
        panelCanvas.sortingLayerID = topCanvas.sortingLayerID;
        panelCanvas.sortingOrder = topCanvas.sortingOrder + 1;
    }
}
