using System.Collections.Generic;
using UnityEngine;

public enum AudioVolumeType
{
    Music,
    Sfx
}

[RequireComponent(typeof(AudioSource))]
public class AudioVolumeChannel : MonoBehaviour
{
    [SerializeField] private AudioVolumeType volumeType;

    private static readonly List<AudioVolumeChannel> ActiveChannels =
        new List<AudioVolumeChannel>();

    private AudioSource audioSource;
    private float baseVolume;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        baseVolume = audioSource.volume;
    }

    private void OnEnable()
    {
        if (!ActiveChannels.Contains(this))
            ActiveChannels.Add(this);

        ApplyVolume();
    }

    private void OnDisable()
    {
        ActiveChannels.Remove(this);
    }

    private void ApplyVolume()
    {
        if (audioSource == null)
            return;

        AudioVolumeSettings.EnsureLoaded();
        float setting = volumeType == AudioVolumeType.Music
            ? AudioVolumeSettings.MusicVolume
            : AudioVolumeSettings.SfxVolume;
        audioSource.volume = baseVolume * setting;
    }

    internal static void ApplyAll()
    {
        for (int i = ActiveChannels.Count - 1; i >= 0; i--)
        {
            if (ActiveChannels[i] == null)
            {
                ActiveChannels.RemoveAt(i);
                continue;
            }

            ActiveChannels[i].ApplyVolume();
        }
    }
}

public static class AudioVolumeSettings
{
    private const string MusicKey = "TheLastDoor.MusicVolume";
    private const string SfxKey = "TheLastDoor.SfxVolume";

    private static bool isLoaded;

    public static float MusicVolume { get; private set; } = 1f;
    public static float SfxVolume { get; private set; } = 1f;

    public static void Load()
    {
        EnsureLoaded();
        AudioVolumeChannel.ApplyAll();
    }

    internal static void EnsureLoaded()
    {
        if (!isLoaded)
        {
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 1f));
            isLoaded = true;
        }
    }

    public static void SetMusicVolume(float volume)
    {
        LoadIfNeeded();
        MusicVolume = Mathf.Clamp01(volume);
        AudioVolumeChannel.ApplyAll();
    }

    public static void SetSfxVolume(float volume)
    {
        LoadIfNeeded();
        SfxVolume = Mathf.Clamp01(volume);
        AudioVolumeChannel.ApplyAll();
    }

    public static void SetVolumes(float music, float sfx)
    {
        LoadIfNeeded();
        MusicVolume = Mathf.Clamp01(music);
        SfxVolume = Mathf.Clamp01(sfx);
        AudioVolumeChannel.ApplyAll();
    }

    public static void Save()
    {
        LoadIfNeeded();
        PlayerPrefs.SetFloat(MusicKey, MusicVolume);
        PlayerPrefs.SetFloat(SfxKey, SfxVolume);
        PlayerPrefs.Save();
    }

    private static void LoadIfNeeded()
    {
        if (!isLoaded)
            Load();
    }
}
