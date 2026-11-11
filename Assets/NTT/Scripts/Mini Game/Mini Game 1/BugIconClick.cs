using UnityEngine;
using UnityEngine.SceneManagement;

public class BugIconClick : MonoBehaviour
{
    private FarmPlot parentPlot;

    // Khởi tạo Icon và gán hình ảnh con bọ theo cây
    public void Setup(FarmPlot plot, Sprite bugSprite)
    {
        parentPlot = plot;
        
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && bugSprite != null)
        {
            sr.sprite = bugSprite;
        }
    }

    // Tự động kích hoạt khi người chơi CLICK TRỰC TIẾP vào Icon con bọ
    private void OnMouseDown()
    {
        if (parentPlot == null || !parentPlot.HasBugEvent) return;

        if (parentPlot.CurrentCropData != null && parentPlot.CurrentCropData.rhythmData != null)
        {
            // 1. Lưu Data bọ của cây này vào Bridge
            MinigameBridge.SelectedCropData = parentPlot.CurrentCropData.rhythmData;

            // 2. Xóa Icon bọ trên đất (Xóa bọ đi vì đã bấm vào rồi)
            parentPlot.ClearBugEvent();

            // 3. ÉP LƯU TRẠNG THÁI NÔNG TRẠI TRƯỚC KHI BAY SANG SCENE KHÁC
            if (FarmPlotManager.Instance != null) 
            {
                FarmPlotManager.Instance.SavePlotsToCloud();
            }

            // 4. Chuyển sang Scene Minigame (Điền đúng tên Scene Minigame của bro)
            SceneManager.LoadScene("Mini Game 1");
        }
    }
}