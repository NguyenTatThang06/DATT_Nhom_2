
using UnityEngine;
using UnityEngine.UI;

public class MinigameModeSelectController : MonoBehaviour
{
    [Header("UI Buttons")]
    [SerializeField] private Button noteModeButton;
    [SerializeField] private Button pianoModeButton;
    [SerializeField] private Button backButton;

    [Header("Scene Names")]
    [SerializeField] private string noteModeSceneName = "RhythmGameScene";
    [SerializeField] private string pianoModeSceneName = "PianoRhythmGameScene";
    [SerializeField] private string farmSceneName = "NH2";

    private bool isLoadingScene;

    private void Awake()
    {
        if (noteModeButton == null ||
            pianoModeButton == null ||
            backButton == null)
        {
            Debug.LogError(
                "MinigameModeSelectController: " +
                "Hãy gán đủ 3 Button trong Inspector."
            );

            enabled = false;
            return;
        }

        noteModeButton.onClick.AddListener(SelectNoteMode);
        pianoModeButton.onClick.AddListener(SelectPianoMode);
        backButton.onClick.AddListener(ReturnToFarm);
    }

    public void SelectNoteMode()
    {
        LoadTargetScene(noteModeSceneName);
    }

    public void SelectPianoMode()
    {
        LoadTargetScene(pianoModeSceneName);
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

        isLoadingScene = true;
        SetButtonsInteractable(false);

        // Không tắt mưa khi mới vào màn hình chọn chế độ.
        SceneLoader.LoadSceneByName(sceneName);
    }

    private void SetButtonsInteractable(bool value)
    {
        if (noteModeButton != null)
            noteModeButton.interactable = value;

        if (pianoModeButton != null)
            pianoModeButton.interactable = value;

        if (backButton != null)
            backButton.interactable = value;
    }

    private void OnDestroy()
    {
        if (noteModeButton != null)
            noteModeButton.onClick.RemoveListener(SelectNoteMode);

        if (pianoModeButton != null)
            pianoModeButton.onClick.RemoveListener(SelectPianoMode);

        if (backButton != null)
            backButton.onClick.RemoveListener(ReturnToFarm);
    }
}
