
using UnityEngine;

public class MusicManager : MonoBehaviour
{
    private AudioSource musicSource;

    public double SongStartTime { get; private set; }

    private void Awake()
    {
        musicSource = GetComponent<AudioSource>();
    }

    public void StartMusic()
    {
        SongStartTime = AudioSettings.dspTime + 0.2;
        musicSource.PlayScheduled(SongStartTime);
    }

    public void StopMusic()
    {
        musicSource.Stop();
    }
}
