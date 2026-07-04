using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class SceneTransition : MonoBehaviour
{
    public Image fadeImage;
    public float fadeDuration = 1f;

    [Header("Audio Sources to Fade")]
    [SerializeField] private AudioSource[] fadeAudioSources;
    public float audioFadeDuration = 1f;

    private Color targetColor;

    void Start()
    {
        if (PlayerPrefs.GetInt("IsSceneTransition", 0) == 1)
        {
            StartCoroutine(FadeIn());
        }
        else
        {
            fadeImage.gameObject.SetActive(false);
        }
    }

    public void StartFadeOut(string sceneName)
    {
        PlayerPrefs.SetInt("IsSceneTransition", 1);
        PlayerPrefs.Save();
        StartCoroutine(FadeOut(sceneName));
    }

    public IEnumerator FadeIn()
    {
        fadeImage.gameObject.SetActive(true);
        targetColor = fadeImage.color;
        targetColor.a = 1f;

        float elapsedTime = 0f;
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            targetColor.a = Mathf.Lerp(1f, 0f, elapsedTime / fadeDuration);
            fadeImage.color = targetColor;
            yield return null;
        }

        targetColor.a = 0f;
        fadeImage.color = targetColor;
        fadeImage.gameObject.SetActive(false);

        PlayerPrefs.SetInt("IsSceneTransition", 0);
        PlayerPrefs.Save();
    }

    private IEnumerator FadeOut(string sceneName)
    {
        fadeImage.gameObject.SetActive(true);
        targetColor = fadeImage.color;
        targetColor.a = 0f;

        float[] initialVolumes = new float[fadeAudioSources.Length];
        for (int i = 0; i < fadeAudioSources.Length; i++)
        {
            initialVolumes[i] = fadeAudioSources[i] != null ? fadeAudioSources[i].volume : 0f;
        }

        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;

            targetColor.a = Mathf.Lerp(0f, 1f, elapsedTime / fadeDuration);
            fadeImage.color = targetColor;

            float audioElapsed = Mathf.Min(elapsedTime, audioFadeDuration);
            for (int i = 0; i < fadeAudioSources.Length; i++)
            {
                if (fadeAudioSources[i] != null)
                {
                    fadeAudioSources[i].volume = Mathf.Lerp(initialVolumes[i], 0f, audioElapsed / audioFadeDuration);
                }
            }

            yield return null;
        }

        targetColor.a = 1f;
        fadeImage.color = targetColor;

        for (int i = 0; i < fadeAudioSources.Length; i++)
        {
            if (fadeAudioSources[i] != null)
                fadeAudioSources[i].volume = 0f;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    public void toMainMenu()
    {
        StartFadeOut("MainMenu");
    }

    public void toEnding1()
    {
        StartFadeOut("Ending1");
    }

    public void toEnding2()
    {
        StartFadeOut("Ending2");
    }
}