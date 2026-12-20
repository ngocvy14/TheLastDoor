using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class AudioSettingsManager : MonoBehaviour
{
    [Header("Audio Mixer")]
    public AudioMixer gameMixer;

    [Header("UI Sliders")]
    public Slider musicSlider;
    public Slider sfxSlider;

    private const string MUSIC_KEY = "MusicVolume";
    private const string SFX_KEY = "SFXVolume";

    void Start()
    {
        // Lấy lại mức âm lượng đã lưu (mặc định là 0.8 nếu chưa từng chỉnh)
        float savedMusic = PlayerPrefs.GetFloat(MUSIC_KEY, 0.8f);
        float savedSFX = PlayerPrefs.GetFloat(SFX_KEY, 0.8f);

        if (musicSlider != null)
        {
            musicSlider.minValue = 0.0001f;
            musicSlider.maxValue = 1f;
            musicSlider.value = savedMusic;
            musicSlider.onValueChanged.AddListener(SetMusicVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.minValue = 0.0001f;
            sfxSlider.maxValue = 1f;
            sfxSlider.value = savedSFX;
            sfxSlider.onValueChanged.AddListener(SetSFXVolume);
        }

        SetMusicVolume(savedMusic);
        SetSFXVolume(savedSFX);
    }

    public void SetMusicVolume(float value)
    {
        // Đổi từ thang tuyến tính (0.0001 - 1) sang decibel (-80 đến 0)
        float dB = Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20f;
        gameMixer.SetFloat(MUSIC_KEY, dB);
    }

    public void SetSFXVolume(float value)
    {
        float dB = Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20f;
        gameMixer.SetFloat(SFX_KEY, dB);
    }

    // Gắn hàm này vào nút SAVE
    public void SaveSettings()
    {
        if (musicSlider != null)
            PlayerPrefs.SetFloat(MUSIC_KEY, musicSlider.value);

        if (sfxSlider != null)
            PlayerPrefs.SetFloat(SFX_KEY, sfxSlider.value);

        PlayerPrefs.Save();
    }
}