using UnityEngine;
using UnityEngine.Playables;

public class EndingManager : MonoBehaviour
{
    [Header("Assign one or both PlayableDirectors (Timeline)")]
    [Tooltip("Timeline для сцены Ending1 (можно оставить null если в сцене нет)")]
    public PlayableDirector ending1Timeline;
    [Tooltip("Timeline для сцены Ending2 (можно оставить null если в сцене нет)")]
    public PlayableDirector ending2Timeline;

    [Header("SceneTransition (optional, auto-find if null)")]
    public SceneTransition sceneTransition;

    // Предотвращаем многократные вызовы
    private bool hasTriggered = false;

    void OnEnable()
    {
        if (ending1Timeline != null) ending1Timeline.stopped += OnTimelineStopped;
        if (ending2Timeline != null) ending2Timeline.stopped += OnTimelineStopped;
    }

    void OnDisable()
    {
        if (ending1Timeline != null) ending1Timeline.stopped -= OnTimelineStopped;
        if (ending2Timeline != null) ending2Timeline.stopped -= OnTimelineStopped;
    }

    // Общий обработчик для обоих таймлайнов
    private void OnTimelineStopped(PlayableDirector director)
    {
        if (hasTriggered) return;
        hasTriggered = true;

        // Попытка использовать явно назначенный SceneTransition, иначе — найти в сцене
        if (sceneTransition == null)
            sceneTransition = FindObjectOfType<SceneTransition>();

        if (sceneTransition != null)
        {
            // прямой вызов перехода в главное меню
            sceneTransition.toMainMenu();
        }
        else
        {
            Debug.LogWarning($"EndingManager: SceneTransition not found in scene '{UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}'. Cannot call toMainMenu().");
        }
    }

    // (опционально) сброс флага, если таймлайн проиграют повторно в рамках одного запуска объекта
    public void ResetTrigger()
    {
        hasTriggered = false;
    }
}