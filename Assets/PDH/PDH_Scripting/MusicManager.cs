
using UnityEngine;

public class MusicManager : MonoBehaviour
{
    private AudioSource musicSource;

    private void Awake()
    {
        musicSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        musicSource.Play();
    }
}
