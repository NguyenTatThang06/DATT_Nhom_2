using UnityEngine;
using UnityEngine.UI;

public class SeedMenuUI : MonoBehaviour
{
    [Header("== LIÊN KẾT HỆ THỐNG ==")]
    public FarmPlotManager farmManager; // Kéo FarmPlotManager vào đây
    public GameObject seedPanel; // Cái Panel chứa các nút hạt giống

    void Start()
    {
        seedPanel.SetActive(false); // Ẩn lúc mới vào game
        
        // Lắng nghe xem người chơi đang chọn tool gì
        if (ToolManager.Instance != null)
        {
            ToolManager.Instance.OnToolChanged += HandleToolChanged;
        }
    }

    private void HandleToolChanged(ToolType tool)
    {
        // Nếu chọn Tool Seed (Gieo hạt), hiện Panel lên để chọn loại hạt
        if (tool == ToolType.Seed)
        {
            seedPanel.SetActive(true);
        }
        else
        {
            seedPanel.SetActive(false); 
        }
    }

    // Hàm này sẽ được gọi khi bấm vào từng nút hạt giống cụ thể (Lúa, Ngô...)
    public void OnSeedSelected(CropData chosenCrop)
    {
        if (farmManager != null)
        {
            // 1. Gán loại hạt vừa chọn vào FarmPlotManager
            farmManager.selectedCrop = chosenCrop;
            Debug.Log($"Đã chọn gieo hạt: {chosenCrop.name}");
        }

        // 2. Ẩn Panel đi sau khi chọn xong
        seedPanel.SetActive(false);
    }

    void OnDestroy()
    {
        if (ToolManager.Instance != null)
            ToolManager.Instance.OnToolChanged -= HandleToolChanged;
    }
}