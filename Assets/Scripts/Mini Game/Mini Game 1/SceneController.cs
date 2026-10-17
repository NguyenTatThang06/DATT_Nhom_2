using UnityEngine;
using UnityEngine.SceneManagement; // Thư viện bắt buộc phải có để chuyển Scene

public class SceneController : MonoBehaviour
{
    [Header("Tên của Scene chính (Farm/Lobby)")]
    [Tooltip("Ghi chính xác tên Scene muốn quay về (VD: MainFarmScene)")]
    public string mainSceneName = "MainFarmScene";

    // Hàm này sẽ được gọi khi bấm nút
    public void GoToMainScene()
    {
        // Kiểm tra xem đã nhập tên scene chưa
        if (!string.IsNullOrEmpty(mainSceneName))
        {
            // Tạm dừng thời gian nếu game đang pause (Time.timeScale = 0)
            Time.timeScale = 1f; 
            
            // Load lại Scene chính
            SceneManager.LoadScene(mainSceneName);
            Debug.Log("Đang quay về Scene chính: " + mainSceneName);
        }
        else
        {
            Debug.LogError("[LỖI] Chưa điền tên Main Scene trong script SceneController!");
        }
    }
}