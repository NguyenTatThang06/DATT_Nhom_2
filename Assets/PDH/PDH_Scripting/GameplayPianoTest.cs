
using UnityEngine;
using UnityEngine.InputSystem;

public class GameplayPianoTest : MonoBehaviour
{
    [Header("Piano Notes")]
    [SerializeField] private AudioClip G3;
    [SerializeField] private AudioClip As3;
    [SerializeField] private AudioClip D3;
    [SerializeField] private AudioClip Ds3;
    [SerializeField] private AudioClip Gs3;
    [SerializeField] private AudioClip C3;

    [Header("Settings")]
    [Range(0f, 1f)]
    [SerializeField] private float volume = 0.25f;

    private AudioSource pianoSource;

    private void Awake()
    {
        pianoSource = gameObject.AddComponent<AudioSource>();
        pianoSource.playOnAwake = false;
        pianoSource.loop = false;
        pianoSource.spatialBlend = 0f;
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame)
            PlayGm();

        if (Keyboard.current.digit2Key.wasPressedThisFrame)
            PlayEb();

        if (Keyboard.current.digit3Key.wasPressedThisFrame)
            PlayAb();
    }

    private void PlayGm()
    {
        PlayChord(G3, As3, D3);
    }

    private void PlayEb()
    {
        PlayChord(Ds3, G3, As3);
    }

    private void PlayAb()
    {
        PlayChord(Gs3, C3, Ds3);
    }

    private void PlayChord(AudioClip note1,
                           AudioClip note2,
                           AudioClip note3)
    {
        pianoSource.PlayOneShot(note1, volume);
        pianoSource.PlayOneShot(note2, volume);
        pianoSource.PlayOneShot(note3, volume);
    }
}
