
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TreeMinigameSession
{
    public static TreeInteract CurrentTree { get; private set; }

    private static bool isLoading;
    private static bool isOpen;

public static void Open(TreeInteract target)
    {
        if (target == null || isLoading)
            return;

        // Luôn cập nhật cây đang được chọn
        CurrentTree = target;

        Scene scene = SceneManager.GetSceneByName("TreeMinigameScene");

        if (scene.isLoaded)
        {
            isOpen = true;
            Debug.Log("TreeMinigameScene đang tồn tại!");
            return;
        }

        isLoading = true;

        var operation = SceneManager.LoadSceneAsync(
            "TreeMinigameScene",
            LoadSceneMode.Additive
        );

        if (operation == null)
        {
            isLoading = false;
            CurrentTree = null;
            Debug.LogError("Không thể mở TreeMinigameScene!");
            return;
        }

        operation.completed += _ =>
        {
            isLoading = false;
            isOpen = true;
            Debug.Log("Đã mở TreeMinigameScene!");
        };
    }

    public static void Close()
    {
        Scene scene = SceneManager.GetSceneByName("TreeMinigameScene");

        if (!scene.isLoaded)
            return;

        var operation = SceneManager.UnloadSceneAsync(scene);

        if (operation != null)
        {
            operation.completed += _ =>
            {
                CurrentTree = null;
                isOpen = false;
                Debug.Log("Đã đóng TreeMinigameScene!");
            };
        }
    }
}
