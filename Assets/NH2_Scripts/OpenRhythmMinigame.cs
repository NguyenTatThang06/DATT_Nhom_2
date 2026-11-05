
using UnityEngine;
using UnityEngine.SceneManagement;

public class OpenRhythmMinigame : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string sceneName = "RhythmGameScene";

    public void OpenScene()
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("Chưa nhập tên Scene minigame!");
            return;
        }

        Debug.Log("Đang mở minigame: " + sceneName);

        SceneManager.LoadSceneAsync(sceneName);
    }
}
