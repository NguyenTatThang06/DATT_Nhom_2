
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(AudioSource))]
public class GlobalTapSound : MonoBehaviour
{
    private static GlobalTapSound instance;

    [Header("Tap Sound")]
    [SerializeField] private AudioClip tapClip;

    [Range(0f, 1f)]
    [SerializeField] private float volume = 0.3f;

    [Header("Allowed Scenes")]
    [Tooltip("Chỉ những Scene có tên nằm trong danh sách này mới phát âm thanh click.")]
    [SerializeField] private List<string> allowedSceneNames =
        new List<string>();

    private AudioSource audioSource;
    private bool missingClipWarningShown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        instance = null;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        DontDestroyOnLoad(gameObject);

        audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.dopplerLevel = 0f;
        audioSource.volume = 1f;
    }

    private void Update()
    {
        // Chỉ xử lý âm thanh nếu Scene hiện tại nằm trong danh sách cho phép
        if (!IsCurrentSceneAllowed())
            return;

        bool hasNewTap = false;

        // Nhấn chuột trái
        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            hasNewTap = true;
        }

        // Nhấn con lăn chuột (Middle Mouse Button)
        if (Mouse.current != null &&
            Mouse.current.middleButton.wasPressedThisFrame)
        {
            hasNewTap = true;
        }

        // Chạm màn hình điện thoại
        if (Touchscreen.current != null)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                if (touch.press.wasPressedThisFrame)
                {
                    hasNewTap = true;
                    break;
                }
            }
        }

        if (hasNewTap)
        {
            PlayTapSound();
        }
    }

    private bool IsCurrentSceneAllowed()
    {
        string currentSceneName = SceneManager.GetActiveScene().name;

        if (string.IsNullOrWhiteSpace(currentSceneName))
            return false;

        if (allowedSceneNames == null ||
            allowedSceneNames.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < allowedSceneNames.Count; i++)
        {
            string allowedName = allowedSceneNames[i];

            if (string.IsNullOrWhiteSpace(allowedName))
                continue;

            if (string.Equals(
                currentSceneName,
                allowedName.Trim(),
                StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private void PlayTapSound()
    {
        if (tapClip == null)
        {
            if (!missingClipWarningShown)
            {
                Debug.LogWarning(
                    "GlobalTapSound: Chưa gán Tap Clip trong Inspector.",
                    this
                );

                missingClipWarningShown = true;
            }

            return;
        }

        if (audioSource == null)
            return;

        audioSource.PlayOneShot(tapClip, volume);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }
}
