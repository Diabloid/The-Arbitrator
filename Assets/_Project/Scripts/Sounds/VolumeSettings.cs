using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class VolumeSettings : MonoBehaviour
{
    [Header("Налаштування")]
    [SerializeField] private AudioMixer _myMixer;
    [SerializeField] private Slider _masterSlider;
    [SerializeField] private Slider _musicSlider;
    [SerializeField] private Slider _sfxSlider;

    private void Start()
    {
        if (_masterSlider != null) _masterSlider.value = PlayerPrefs.GetFloat("MasterVol", 1f);
        if (_musicSlider != null) _musicSlider.value = PlayerPrefs.GetFloat("MusicVol", 1f);
        if (_sfxSlider != null) _sfxSlider.value = PlayerPrefs.GetFloat("SFXVol", 1f);

        SetMasterVolume();
        SetMusicVolume();
        SetSFXVolume();
    }

    public void SetMasterVolume()
    {
        ApplyVolume(_masterSlider, "MasterVolume", "MasterVol");
    }

    public void SetMusicVolume()
    {
        ApplyVolume(_musicSlider, "MusicVolume", "MusicVol");
    }

    public void SetSFXVolume()
    {
        ApplyVolume(_sfxSlider, "SFXVolume", "SFXVol");
    }

    private void ApplyVolume(Slider slider, string mixerParameter, string prefsKey)
    {
        if (slider == null || _myMixer == null) return;

        float volume = Mathf.Clamp(slider.value, 0.0001f, 1f);
        _myMixer.SetFloat(mixerParameter, Mathf.Log10(volume) * 20f);
        PlayerPrefs.SetFloat(prefsKey, slider.value);
    }
}