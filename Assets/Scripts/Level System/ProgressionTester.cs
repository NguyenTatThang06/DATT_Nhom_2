using UnityEngine;
using UnityEngine.InputSystem; 

public class ProgressionTester : MonoBehaviour
{
    private void Start()
    {
        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.OnLevelUp += HandleOnLevelUp;
            ProgressionManager.Instance.OnExpChanged += HandleOnExpChanged;
        }
    }

    private void OnDestroy()
    {
        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.OnLevelUp -= HandleOnLevelUp;
            ProgressionManager.Instance.OnExpChanged -= HandleOnExpChanged;
        }
    }

    private void Update()
    {
        // Kiểm tra phím Space bằng New Input System
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.AddExp(45);
            }
        }
    }

    private void HandleOnLevelUp(int newLevel)
    {
        Debug.Log($"[UI MOCKUP] 🔔 Popup thông báo hiển thị: 'Chúc mừng bạn đã đạt Level {newLevel}! Mở khóa nhiều tính năng mới.'");
    }

    private void HandleOnExpChanged(int currentExp, int maxExp)
    {
        float progress = (float)currentExp / maxExp * 100f;
        Debug.Log($"[UI MOCKUP] 📊 Thanh XP Slider cập nhật: {currentExp} / {maxExp} ({progress:F1}%)");
    }
}