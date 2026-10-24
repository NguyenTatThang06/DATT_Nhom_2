using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class SceneLoader : MonoBehaviour
{
    [Header("Loading Settings")]
    [SerializeField] private string loadingSceneName = "LoadingScene";

    // Ngăn việc yêu cầu chuyển Scene nhiều lần liên tiếp.
    private static bool isTransitioning;

    // Đăng ký sự kiện và đặt lại trạng thái khi bắt đầu Play.
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeState()
    {
        isTransitioning = false;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    /// <summary>
    /// Dùng cho Button OnClick hoặc gọi qua một component SceneLoader.
    /// </summary>
    public void LoadScene(string sceneName)
    {
        LoadSceneByName(sceneName, loadingSceneName);
    }

    /// <summary>
    /// Dùng trực tiếp từ code ở bất kỳ nơi nào.
    /// </summary>
    public static void LoadSceneByName(string sceneName)
    {
        LoadSceneByName(sceneName, "LoadingScene");
    }

    private static void LoadSceneByName(
        string sceneName,
        string loadingScene)
    {
        if (isTransitioning)
        {
            Debug.LogWarning(
                "SceneLoader: Đang chuyển Scene, bỏ qua yêu cầu mới."
            );
            return;
        }

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError(
                "SceneLoader: Tên Scene đích không được để trống."
            );
            return;
        }

        sceneName = sceneName.Trim();
        loadingScene = string.IsNullOrWhiteSpace(loadingScene)
            ? "LoadingScene"
            : loadingScene.Trim();

        if (sceneName == loadingScene)
        {
            Debug.LogError(
                "SceneLoader: Scene đích không được là LoadingScene."
            );
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(loadingScene))
        {
            Debug.LogError(
                $"SceneLoader: Không tìm thấy '{loadingScene}'. " +
                "Kiểm tra File > Build Profiles > Scene List."
            );
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                $"SceneLoader: Không tìm thấy Scene '{sceneName}'. " +
                "Kiểm tra tên Scene và Build Profiles > Scene List."
            );
            return;
        }

        // Ghi lại Scene đích để LoadingScene đọc được.
        LoadingScene.nextScene = sceneName;

        isTransitioning = true;

        Debug.Log(
            $"SceneLoader: Đang mở {loadingScene}, " +
            $"Scene đích là {sceneName}."
        );

        try
        {
            SceneManager.LoadScene(
                loadingScene,
                LoadSceneMode.Single
            );
        }
        catch (Exception exception)
        {
            isTransitioning = false;
            Debug.LogException(exception);
        }
    }

    private static void OnSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        // Không mở khóa khi vừa chuyển sang LoadingScene.
        // Chỉ mở khóa khi Scene đích đã được tải.
        if (scene.name != "LoadingScene")
        {
            isTransitioning = false;
        }
    }
}