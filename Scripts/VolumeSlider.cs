using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class VolumeSlider : MonoBehaviour
{
    public AudioSource audioSource;
    private Slider slider;
    public List<AudioSource> audioSources = new List<AudioSource>();

    private void Start()
    {
        slider = GetComponent<Slider>();
        slider.onValueChanged.AddListener(ChangeVolume);
    }

    private void ChangeVolume(float volume)
    {
        if (audioSource != null)
            audioSource.volume = volume;

        foreach (var source in audioSources)
        {
            if (source != null)
                source.volume = volume;
        }
    }
}