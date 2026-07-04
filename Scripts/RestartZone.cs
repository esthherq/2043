using UnityEngine;
using System.Collections;

public class RestartZone : MonoBehaviour
{
    [SerializeField] private SceneTransition sceneTransition; // можно оставить пустым — найдёт сам
    [Tooltip("Если > 0 — заменит SceneTransition.fadeDuration только для этого перехода")]
    [SerializeField] private float overrideFadeDuration = 0f;
    [Tooltip("Если > 0 — заменит SceneTransition.audioFadeDuration только для этого перехода")]
    [SerializeField] private float overrideAudioFadeDuration = 0f;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (sceneTransition == null)
            sceneTransition = FindObjectOfType<SceneTransition>();
        if (sceneTransition == null) return;

        if (overrideFadeDuration > 0f || overrideAudioFadeDuration > 0f)
        {
            float origFade = sceneTransition.fadeDuration;
            float origAudio = sceneTransition.audioFadeDuration;

            if (overrideFadeDuration > 0f) sceneTransition.fadeDuration = overrideFadeDuration;
            if (overrideAudioFadeDuration > 0f) sceneTransition.audioFadeDuration = overrideAudioFadeDuration;

            sceneTransition.StartFadeOut("Game");
            StartCoroutine(RestoreAfterDelay(origFade, origAudio, Mathf.Max(overrideFadeDuration > 0f ? overrideFadeDuration : origFade, 0.01f)));
        }
        else
        {
            sceneTransition.StartFadeOut("Game");
        }
    }

    private IEnumerator RestoreAfterDelay(float origFade, float origAudio, float wait)
    {
        yield return new WaitForSecondsRealtime(wait + 0.05f);
        if (sceneTransition != null)
        {
            sceneTransition.fadeDuration = origFade;
            sceneTransition.audioFadeDuration = origAudio;
        }
    }
}