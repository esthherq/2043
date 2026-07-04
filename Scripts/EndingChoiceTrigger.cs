using UnityEngine;

public class EndingChoiceTrigger : MonoBehaviour
{
    private SceneTransition sceneTransition;
    private bool used = false;

    private void Awake()
    {
        sceneTransition = FindObjectOfType<SceneTransition>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (used) return;
        if (!other.CompareTag("Player")) return;

        // теги ожидаются на этом объекте: "Restart" или "Break"
        if (gameObject.CompareTag("Restart"))
        {
            sceneTransition?.toEnding1();
            used = true;
        }
        else if (gameObject.CompareTag("Break"))
        {
            sceneTransition?.toEnding2();
            used = true;
        }
    }
}