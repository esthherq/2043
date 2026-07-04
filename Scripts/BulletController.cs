using UnityEngine;

public class BulletController : MonoBehaviour
{
    private Vector2 direction;
    private float speed;
    private bool isActive = false;

    public void Initialize(Vector2 dir, float spd)
    {
        direction = dir.normalized;
        speed = spd;
        isActive = true;

        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
            col.enabled = true;
    }

    void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
            col.enabled = false;
    }

    void Update()
    {
        if (!isActive)
            return;

        transform.Translate(direction * speed * Time.deltaTime);
    }

    private void OnBecameInvisible()
    {
        if (isActive)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActive)
            return;

        if (other.CompareTag("Target"))
        {
            // Удаляем родителя, если он есть, иначе сам объект
            var parent = other.transform.parent;
            if (parent != null)
                Destroy(parent.gameObject);
            else
                Destroy(other.gameObject);

            Destroy(gameObject);
        }
    }
}
