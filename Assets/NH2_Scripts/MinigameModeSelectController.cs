
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class MinigameModeSelectController : MonoBehaviour
{
    // Một mục bao gồm Button và tên Scene sẽ được mở khi nhấn Button.
    [Serializable]
    private class ModeSceneEntry
    {
        [SerializeField] private Button button;
        [SerializeField] private string sceneName;

        public Button Button => button;
        public string SceneName => sceneName;
    }

    [Header("Mode Buttons")]
    [SerializeField]
    private List<ModeSceneEntry> modeSceneEntries =
        new List<ModeSceneEntry>();

    [Header("Back Button")]
    [SerializeField] private Button backButton;
    [SerializeField] private string farmSceneName = "NH2";

    private bool isLoadingScene;

    // Lưu Listener để có thể gỡ đúng Listener khi đối tượng bị hủy.
    private readonly Dictionary<Button, UnityAction> registeredListeners =
        new Dictionary<Button, UnityAction>();

    private void Awake()
    {
        RegisterModeButtons();

        if (backButton != null)
        {
            backButton.onClick.AddListener(ReturnToFarm);
        }
        else
        {
            Debug.LogWarning(
                "MinigameModeSelectController: Chưa gán Back Button."
            );
        }
    }

    private void RegisterModeButtons()
    {
        if (modeSceneEntries == null || modeSceneEntries.Count == 0)
        {
            Debug.LogWarning(
                "MinigameModeSelectController: " +
                "Danh sách Mode Scene Entries đang trống."
            );
            return;
        }

        // Tránh một Button bị đăng ký nhiều lần.
        HashSet<Button> usedButtons = new HashSet<Button>();

        // Không cho dùng Back Button làm nút chọn chế độ.
        if (backButton != null)
        {
            usedButtons.Add(backButton);
        }

        for (int i = 0; i < modeSceneEntries.Count; i++)
        {
            ModeSceneEntry entry = modeSceneEntries[i];

            if (entry == null)
            {
                Debug.LogError(
                    $"Mode Scene Entries Element {i} đang bị trống."
                );
                continue;
            }

            Button targetButton = entry.Button;

            if (targetButton == null)
            {
                Debug.LogError(
                    $"Element {i}: Chưa gán Button trong Inspector."
                );
                continue;
            }

            if (!usedButtons.Add(targetButton))
            {
                Debug.LogError(
                    $"Element {i}: Button '{targetButton.name}' " +
                    "đang bị gán trùng hoặc trùng với Back Button."
                );
                continue;
            }

            if (string.IsNullOrWhiteSpace(entry.SceneName))
            {
                Debug.LogError(
                    $"Element {i}: Scene Name đang trống."
                );
                continue;
            }

            // Sao chép tên Scene vào biến riêng cho Listener.
            string targetSceneName = entry.SceneName.Trim();

            UnityAction listener = () =>
                LoadTargetScene(targetSceneName);

            targetButton.onClick.AddListener(listener);

            registeredListeners.Add(targetButton, listener);
        }
    }

    public void ReturnToFarm()
    {
        LoadTargetScene(farmSceneName);
    }

    private void LoadTargetScene(string sceneName)
    {
        if (isLoadingScene)
            return;

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError(
                "MinigameModeSelectController: Scene Name đang trống."
            );
            return;
        }

        string targetSceneName = sceneName.Trim();

        isLoadingScene = true;

        // Khóa tất cả các nút để tránh nhấn nhiều lần.
        SetButtonsInteractable(false);

        try
        {
            // Giữ nguyên cách chuyển Scene của hệ thống hiện tại.
            SceneLoader.LoadSceneByName(targetSceneName);

            Debug.Log(
                $"MinigameModeSelectController: Đang chuyển đến Scene " +
                $"'{targetSceneName}'."
            );
        }
        catch (Exception exception)
        {
            // Nếu xảy ra lỗi, cho phép người chơi nhấn lại.
            isLoadingScene = false;
            SetButtonsInteractable(true);

            Debug.LogError(
                "MinigameModeSelectController: " +
                $"Không thể tải Scene '{targetSceneName}'."
            );

            Debug.LogException(exception);
        }
    }

    private void SetButtonsInteractable(bool value)
    {
        foreach (KeyValuePair<Button, UnityAction> item
                 in registeredListeners)
        {
            if (item.Key != null)
            {
                item.Key.interactable = value;
            }
        }

        if (backButton != null)
        {
            backButton.interactable = value;
        }
    }

    private void OnDestroy()
    {
        // Gỡ toàn bộ Listener đã đăng ký.
        foreach (KeyValuePair<Button, UnityAction> item
                 in registeredListeners)
        {
            if (item.Key != null)
            {
                item.Key.onClick.RemoveListener(item.Value);
            }
        }

        registeredListeners.Clear();

        if (backButton != null)
        {
            backButton.onClick.RemoveListener(ReturnToFarm);
        }
    }
}
