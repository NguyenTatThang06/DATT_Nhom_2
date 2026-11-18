using UnityEngine;

public class DemoAudioManager : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip woodenClick;

    public void PlayWoodenClick()
    {
        if (woodenClick == null || audioSource == null)
            return;

        audioSource.PlayOneShot(woodenClick);
    }
}
