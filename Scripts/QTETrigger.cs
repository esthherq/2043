using UnityEngine;

public class QTETrigger : MonoBehaviour
{
    private BossZombie boss;

    // Если знаешь, в какой spawnIndex находится этот триггер — укажи 0 или 1.
    // Если оставишь -1, триггер сам спросит у босса ближайшую точку по своей позиции.
    [SerializeField] private int mySpawnIndex = -1;

    private void Awake()
    {
        boss = GetComponentInParent<BossZombie>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        var player = other.GetComponent<PlayerController>();
        if (player == null) return;

        int spawnIndex = mySpawnIndex;
        if (spawnIndex < 0 && boss != null)
            spawnIndex = boss.GetClosestSpawnIndex(transform.position);

        boss?.StartChasing(other.transform, player, spawnIndex);

    }

    private void OnDrawGizmosSelected()
    {
        if (mySpawnIndex >= 0)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 0.2f);
        }
    }
}