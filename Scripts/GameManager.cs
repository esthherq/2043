using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private GameObject cutscene1;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private GameObject gems;

    [SerializeField] private AudioSource audioSource1;
    [SerializeField] private AudioSource audioSource2;
    [SerializeField] private BoxCollider2D triggerCollider;
    [SerializeField] private float fadeDuration = 1.5f;

    public static GameManager Instance;

    private bool wasActiveLastFrame = false;
    private bool hasSwitchedAudio = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Update()
    {
        if (cutscene1 == null || playerController == null) return;

        bool isActive = cutscene1.activeInHierarchy;

        if (isActive && !wasActiveLastFrame)
            playerController.FreezeMovement();
        else if (!isActive && wasActiveLastFrame)
            playerController.UnfreezeMovement();

        wasActiveLastFrame = isActive;
    }

    public void OnDialogueComplete(DialogueTrigger trigger)
    {
        if (trigger.gameObject.name == "Dude")
        {
            Animator anim = trigger.GetComponent<Animator>();
            if (anim != null)
            {
                anim.SetBool("DudeDialogueDone", true);
                gems.SetActive(true);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasSwitchedAudio) return;
        if (other.CompareTag("Player"))
        {
            hasSwitchedAudio = true;
            StartCoroutine(CrossfadeAudio(audioSource1, audioSource2, fadeDuration, 0.25f));
        }
    }

    private System.Collections.IEnumerator CrossfadeAudio(
        AudioSource from, AudioSource to, float duration, float targetVolume)
    {
        float timer = 0f;
        float startVol = from.volume;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            from.volume = Mathf.Lerp(startVol, 0f, timer / duration);
            yield return null;
        }
        from.volume = 0f;
        from.Stop();

        to.volume = 0f;
        to.Play();

        timer = 0f;
        while (timer < duration)
        {
            timer += Time.deltaTime;
            to.volume = Mathf.Lerp(0f, targetVolume, timer / duration);
            yield return null;
        }
        to.volume = targetVolume;
    }
}