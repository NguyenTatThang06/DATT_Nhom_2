using UnityEngine;

public class RhythmAudioManager : MonoBehaviour
{
    public static RhythmAudioManager Instance { get; private set; }

    [Header("== Nguồn phát (Audio Source) ==")]
    [Tooltip("Dùng để phát các hiệu ứng âm thanh ngắn (SFX)")]
    public AudioSource sfxSource;

    [Header("== Âm thanh UI (Menu) ==")]
    public AudioClip clickSound;

    [Header("== Âm thanh Nốt nhạc (Chuẩn bị sẵn) ==")]
    public AudioClip perfectHitSound;
    public AudioClip greatHitSound;
    public AudioClip coolHitSound;
    public AudioClip missSound;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Hàm phát tiếng click (Gọi khi bấm UI)
    public void PlayClickSound()
    {
        if (sfxSource != null && clickSound != null)
        {
            sfxSource.PlayOneShot(clickSound);
        }
    }

    // Hàm phát tiếng đập nốt (Sẽ được gọi từ RhythmInputManager)
    public void PlayHitSound(string judgment)
    {
        if (sfxSource == null) return;

        switch (judgment)
        {
            case "Perfect":
                if (perfectHitSound != null) sfxSource.PlayOneShot(perfectHitSound);
                break;
            case "Great":
                if (greatHitSound != null) sfxSource.PlayOneShot(greatHitSound);
                break;
            case "Cool":
                if (coolHitSound != null) sfxSource.PlayOneShot(coolHitSound);
                break;
            case "Miss":
                if (missSound != null) sfxSource.PlayOneShot(missSound);
                break;
        }
    }
}