using System.Collections;
using UnityEngine;

public class BossZombie : MonoBehaviour
{
    [SerializeField] float patrolSpeed = 2f;
    [SerializeField] float chaseSpeed = 4f;
    [SerializeField] Transform spriteTransform;

    [SerializeField] int maxHP = 3;
    float currentHP;

    BoxCollider2D triggerZone;
    float minX, maxX;
    float direction = 1f;

    bool isChasing = false;
    Transform playerTransform;

    bool isQTESequenceRunning = false;

    [SerializeField] GameObject movingPlatform;
    PlayerController playerControllerCache;

    [SerializeField] BoxCollider2D ammoSpawnZone;
    [SerializeField] GameObject ammoPrefab;

    void Awake()
    {
        triggerZone = GetComponent<BoxCollider2D>();
        if (triggerZone != null)
        {
            triggerZone.isTrigger = true;
            var b = triggerZone.bounds;
            minX = b.min.x;
            maxX = b.max.x;
        }

        currentHP = maxHP;
        if (spriteTransform == null) spriteTransform = transform;
    }

    void Update()
    {
        float speed = isChasing && playerTransform != null ? chaseSpeed : patrolSpeed;
        float targetDir = direction;
        if (isChasing && playerTransform != null) targetDir = Mathf.Sign(playerTransform.position.x - spriteTransform.position.x);

        Vector3 p = spriteTransform.position;
        p.x += targetDir * speed * Time.deltaTime;
        p.x = Mathf.Clamp(p.x, minX, maxX);
        spriteTransform.position = p;

        if (!isChasing)
        {
            if (p.x <= minX && direction < 0f) direction = 1f;
            if (p.x >= maxX && direction > 0f) direction = -1f;
        }

        if (targetDir != 0f)
        {
            Vector3 s = spriteTransform.localScale;
            s.x = Mathf.Sign(targetDir) * Mathf.Abs(s.x);
            spriteTransform.localScale = s;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var bullet = other.GetComponent<BulletController>();
        if (bullet != null)
        {
            HandleBulletHit(other.gameObject);
            return;
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player") && other.transform == playerTransform)
        {
            isChasing = false;
            playerTransform = null;
        }
    }

    void HandleBulletHit(GameObject bulletObj)
    {
        Destroy(bulletObj);
        currentHP = Mathf.Max(0, currentHP - 1);
        if (currentHP <= 0) Die();
    }

    public void StartChasing(Transform playerTransform, PlayerController playerController, int enteredSpawnIndex = -1)
    {
        this.playerTransform = playerTransform;
        this.playerControllerCache = playerController;
        isChasing = true;

        // Спавн патронов
        var sb = ammoSpawnZone.bounds;
        Vector2 spawnPos = new Vector2(Random.Range(sb.min.x, sb.max.x), Random.Range(sb.min.y, sb.max.y));
        Instantiate(ammoPrefab, spawnPos, Quaternion.identity);

        var hits = Physics2D.OverlapBoxAll(ammoSpawnZone.bounds.center, ammoSpawnZone.bounds.size, ammoSpawnZone.transform.eulerAngles.z);
        bool kept = false;
        foreach (var c in hits)
        {
            if (c == null) continue;
            if (!c.CompareTag("Ammo")) continue;
            if (!kept)
            {
                kept = true;
                continue;
            }
            Destroy(c.gameObject);
        }

        if (!isQTESequenceRunning)
        {
            isQTESequenceRunning = true; // ставим флаг сразу
            Debug.Log("BossZombie: запускаем QTE");
            StartCoroutine(RunTwoQTEsSequence());
        }
        else
        {
            Debug.Log("BossZombie: QTE уже запущено, пропуск");
        }
    }

    IEnumerator RunTwoQTEsSequence()
    {
        try
        {
            if (QTEManager.Instance == null || playerControllerCache == null)
            {
                Debug.LogWarning("BossZombie: нет QTEManager или PlayerController");
                yield break;
            }
            if (playerControllerCache.IsInvulnerable)
            {
                Debug.Log("BossZombie: игрок неуязвим, QTE пропущено");
                yield break;
            }

            IEnumerator WaitForCallbackWithTimeout(System.Func<bool> doneChecker, float timeout)
            {
                float t = 0f;
                while (!doneChecker() && t < timeout)
                {
                    t += Time.deltaTime;
                    yield return null;
                }
            }

            // QTE A
            bool aRes = false, aDone = false;
            QTEManager.Instance.StartQTE(transform, playerControllerCache, destroyOnSuccess: false,
                onComplete: (r) => { aRes = r; aDone = true; Debug.Log($"QTE A завершено: {r}"); });
            yield return WaitForCallbackWithTimeout(() => aDone, 5f);
            if (!aDone) Debug.LogWarning("BossZombie: QTE A таймаут");

            // --- КУЛДАУН МЕЖДУ QTE ---
            // Вместо прежних 0.2s ставим 2 секунды, как требовалось
            yield return new WaitForSeconds(2f);

            // QTE B
            bool bRes = false, bDone = false;
            QTEManager.Instance.StartQTE(transform, playerControllerCache, destroyOnSuccess: false,
                onComplete: (r) => { bRes = r; bDone = true; Debug.Log($"QTE B завершено: {r}"); });
            yield return WaitForCallbackWithTimeout(() => bDone, 5f);
            if (!bDone) Debug.LogWarning("BossZombie: QTE B таймаут");

            // Подсчёт урона
            int succ = (aRes ? 1 : 0) + (bRes ? 1 : 0);
            if (succ == 1) currentHP = Mathf.Max(0, currentHP - 1);
            else if (succ == 0) currentHP = Mathf.Max(0, currentHP - 2);

            if (currentHP <= 0) Die();

            yield return new WaitForSeconds(0.5f);
        }
        finally
        {
            isQTESequenceRunning = false;
            Debug.Log("BossZombie: QTE флаг сброшен");
        }
    }

    public int GetClosestSpawnIndex(Vector2 playerPos) { return -1; }

    void Die()
    {
        if (movingPlatform != null) movingPlatform.SetActive(true);
        Destroy(gameObject);
    }
}