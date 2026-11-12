
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-1000)]
public class GlobalFontManager : MonoBehaviour
{
    private static GlobalFontManager instance;

    [Header("TEXTMESHPRO FONT")]
    [Tooltip("TMP Font Asset muốn áp dụng cho toàn bộ TextMeshPro.")]
    [SerializeField] private TMP_FontAsset targetTMPFont;

    [Header("LEGACY UI TEXT FONT")]
    [Tooltip("Font gốc TTF/OTF dùng cho UI Text cũ. Có thể để trống nếu không sử dụng.")]
    [SerializeField] private Font targetLegacyFont;

    [Header("FONT OPTIONS")]
    [SerializeField] private bool applyToTextMeshPro = true;

    [SerializeField] private bool applyToLegacyUI = true;

    [Header("DEBUG")]
    [SerializeField] private bool showApplyLog = false;

    private bool isInitialized;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        instance = null;
    }

    private void Awake()
    {
        // Chỉ duy trì một GlobalFontManager trong toàn bộ game.
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        // Giữ lại Font Manager khi chuyển Scene.
        DontDestroyOnLoad(gameObject);

        // Theo dõi việc chuyển Scene.
        SceneManager.sceneLoaded += OnSceneLoaded;

        isInitialized = true;
    }

    private void Start()
    {
        // Áp dụng Font cho Scene bắt đầu.
        StartCoroutine(ApplyAfterSceneLoaded());
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Đợi một frame để các UI được khởi tạo trước.
        StartCoroutine(ApplyAfterSceneLoaded());
    }

    private IEnumerator ApplyAfterSceneLoaded()
    {
        yield return null;

        ApplyToAllLoadedTexts();
    }

    // Áp dụng Font cho toàn bộ Text trong các Scene đã tải.
    public void ApplyToAllLoadedTexts()
    {
        int tmpCount = 0;
        int legacyCount = 0;

        // Xử lý TextMeshPro.
        if (applyToTextMeshPro && targetTMPFont != null)
        {
            TMP_Text[] tmpTexts = Object.FindObjectsByType<TMP_Text>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

            foreach (TMP_Text textComponent in tmpTexts)
            {
                if (textComponent == null)
                    continue;

                if (textComponent.font == targetTMPFont)
                    continue;

                // Chỉ thay đổi Font Asset.
                textComponent.font = targetTMPFont;

                tmpCount++;
            }
        }

        // Xử lý UI Text kiểu cũ.
        if (applyToLegacyUI && targetLegacyFont != null)
        {
            Text[] legacyTexts = Object.FindObjectsByType<Text>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

            foreach (Text textComponent in legacyTexts)
            {
                if (textComponent == null)
                    continue;

                if (textComponent.font == targetLegacyFont)
                    continue;

                // Chỉ thay đổi Font.
                textComponent.font = targetLegacyFont;

                legacyCount++;
            }
        }

        if (showApplyLog)
        {
            Debug.Log(
                "GlobalFontManager: Đã áp dụng Font cho " +
                tmpCount + " TextMeshPro và " +
                legacyCount + " UI Text."
            );
        }
    }

    // Dùng cho những Text được tạo mới trong lúc game đang chạy.
    public void ApplyFontToHierarchy(GameObject root)
    {
        if (root == null)
            return;

        if (applyToTextMeshPro && targetTMPFont != null)
        {
            TMP_Text[] tmpTexts =
                root.GetComponentsInChildren<TMP_Text>(true);

            foreach (TMP_Text textComponent in tmpTexts)
            {
                if (textComponent != null)
                    textComponent.font = targetTMPFont;
            }
        }

        if (applyToLegacyUI && targetLegacyFont != null)
        {
            Text[] legacyTexts =
                root.GetComponentsInChildren<Text>(true);

            foreach (Text textComponent in legacyTexts)
            {
                if (textComponent != null)
                    textComponent.font = targetLegacyFont;
            }
        }
    }

    private void OnDestroy()
    {
        if (isInitialized)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        if (instance == this)
        {
            instance = null;
        }
    }
}
