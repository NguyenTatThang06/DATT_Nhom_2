using System.Collections.Generic;
using UnityEngine;

public class DrumManager : MonoBehaviour
{
    [Header("Drum Samples")]
    [SerializeField] private AudioClip kick;
    [SerializeField] private AudioClip snare;
    [SerializeField] private AudioClip closedHiHat;
    [SerializeField] private AudioClip openHiHat;

    [Header("Volume")]
    [Range(0f, 1f)] [SerializeField] private float kickVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float snareVolume = 0.9f;
    [Range(0f, 1f)] [SerializeField] private float closedHiHatVolume = 0.12f;
    [Range(0f, 1f)] [SerializeField] private float openHiHatVolume = 0.25f;

    private readonly List<AudioSource> sources = new();
    private readonly List<double> busyUntil = new();

    public void PlayAt(DrumType type, double dspTime)
    {
        AudioClip clip = GetClip(type);
        float volume = GetVolume(type);

        if (clip == null)
        {
            Debug.LogWarning("Missing drum clip: " + type);
            return;
        }

        double now = AudioSettings.dspTime;

        if (dspTime < now)
            dspTime = now;

        AudioSource source = GetAvailableSource(now);

        source.clip = clip;
        source.volume = volume;
        source.pitch = 1f;

        source.PlayScheduled(dspTime);

        int index = sources.IndexOf(source);
        busyUntil[index] = dspTime + clip.length + 0.05;
    }

    public void PlayImmediately(DrumType type)
    {
        PlayAt(type, AudioSettings.dspTime);
    }

    private AudioClip GetClip(DrumType type)
    {
        switch (type)
        {
            case DrumType.Kick: return kick;
            case DrumType.Snare: return snare;
            case DrumType.ClosedHiHat: return closedHiHat;
            case DrumType.OpenHiHat: return openHiHat;
            default: return null;
        }
    }

    private float GetVolume(DrumType type)
    {
        switch (type)
        {
            case DrumType.Kick: return kickVolume;
            case DrumType.Snare: return snareVolume;
            case DrumType.ClosedHiHat: return closedHiHatVolume;
            case DrumType.OpenHiHat: return openHiHatVolume;
            default: return 1f;
        }
    }

    private AudioSource GetAvailableSource(double now)
    {
        for (int i = 0; i < sources.Count; i++)
        {
            if (busyUntil[i] <= now)
                return sources[i];
        }

        GameObject audioObject =
            new GameObject("Drum Audio Source " + sources.Count);

        audioObject.transform.SetParent(transform);

        AudioSource newSource =
            audioObject.AddComponent<AudioSource>();

        newSource.playOnAwake = false;
        newSource.loop = false;
        newSource.spatialBlend = 0f;

        sources.Add(newSource);
        busyUntil.Add(0);

        return newSource;
    }
}
