using System.Collections;
using UnityEngine;

public class ZombieController : MonoBehaviour
{
    [Header("Speeds")]
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float chaseSpeed = 4f;

    [Header("References")]
    [SerializeField] private Transform spriteTransform;

    [Header("QTE")]
    [SerializeField] private bool useQTE = true;            // включить QTE для этого зомби
    [SerializeField] private float qteStartDelay = 0.3f;    // задержка перед стартом QTE после входа в триггер
    // Если предпочитаешь запускать QTE по расстоянию — можно реализовать альтернативную логику
    private bool qteRequested = false;

    private BoxCollider2D triggerZone;
    private Transform player;
    private bool isChasing = false;
    private float direction = 1f;
    private float minX, maxX;

    void Awake()
    {
        triggerZone = GetComponent<BoxCollider2D>();
        if (triggerZone == null)
        {
            Debug.LogError($"ZombieController on '{gameObject.name}' requires a BoxCollider2D.");
            enabled = false;
            return;
        }

        triggerZone.isTrigger = true;

        Bounds bounds = triggerZone.bounds;
        minX = bounds.min.x;
        maxX = bounds.max.x;

        if (spriteTransform == null)
            spriteTransform = transform; // fallback
    }

    void Update()
    {
        float speed = isChasing && player != null ? chaseSpeed : patrolSpeed;
        float targetDir = direction;

        if (isChasing && player != null)
            targetDir = Mathf.Sign(player.position.x - spriteTransform.position.x);

        Vector3 pos = spriteTransform.position;
        pos.x += targetDir * speed * Time.deltaTime;
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        spriteTransform.position = pos;

        if (!isChasing)
        {
            if (pos.x <= minX && direction < 0f) direction = 1f;
            if (pos.x >= maxX && direction > 0f) direction = -1f;
        }

        if (targetDir != 0f)
        {
            Vector3 scale = spriteTransform.localScale;
            scale.x = Mathf.Sign(targetDir) * Mathf.Abs(scale.x);
            spriteTransform.localScale = scale;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isChasing = true;
            player = other.transform;

            if (useQTE && !qteRequested)
            {
                var playerController = other.GetComponent<PlayerController>();
                if (playerController != null && QTEManager.Instance != null)
                {
                    qteRequested = true;
                    StartCoroutine(StartQTEWithDelay(qteStartDelay, playerController));
                }
            }
        }
    }

    private IEnumerator StartQTEWithDelay(float delay, PlayerController playerController)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        // Передаём сам объект зомби (this.transform), чтобы при Destroy(currentZombieRoot)
        // удалялся только этот объект — даже если он является дочерним у родителя.
        if (QTEManager.Instance != null)
        {
            QTEManager.Instance.StartQTE(this.transform, playerController);
        }

        yield break;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isChasing = false;
            player = null;
            // Разрешаем повторный старт QTE при повторном входе
            qteRequested = false;
        }
    }

    void OnDrawGizmosSelected()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(box.bounds.center, box.bounds.size);
        }
    }
}