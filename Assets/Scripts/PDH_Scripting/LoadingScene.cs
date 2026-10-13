using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class LoadingScene : MonoBehaviour
{
    public static string nextScene;

    [SerializeField] private Slider loadingBar;
    [SerializeField] private TMP_Text loadingText;

    private void Start()
    {
        StartCoroutine(LoadScene());
    }

    private IEnumerator LoadScene()
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync(nextScene);

        operation.allowSceneActivation = false;

        // =========================
        // PHẦN 0% → 70%
        // LOAD THỰC TẾ
        // =========================

        while (operation.progress < 0.9f)
        {
            float progress = operation.progress / 0.9f;

            progress = Mathf.Clamp01(progress * 0.7f);

            UpdateLoading(progress);

            yield return null;
        }

        // Đã load thực tế tới mức Unity cho phép
        UpdateLoading(0.7f);

        // =========================
        // PHẦN 70% → 100%
        // LOAD GIẢ LẬP
        // =========================

        float fakeProgress = 0.7f;

        while (fakeProgress < 1f)
        {
            fakeProgress += Time.deltaTime * 0.175f;

            fakeProgress = Mathf.Clamp01(fakeProgress);

            UpdateLoading(fakeProgress);

            yield return null;
        }

        // =========================
        // HOÀN TẤT
        // =========================

        operation.allowSceneActivation = true;
    }

    private void UpdateLoading(float progress)
    {
        loadingBar.value = progress;

        int percent = Mathf.RoundToInt(progress * 100f);

        loadingText.text = "Loading... " + percent + "%";
    }
}