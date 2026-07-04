using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform : MonoBehaviour
{
    public Transform[] points;
    public float speed = 2f;
    public bool loop = true;

    int current = 0;
    Rigidbody2D rb;
    Vector2 lastPosition;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;               // важно
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        if (points == null || points.Length == 0) return;
        // зафиксировать стартовую позицию как текущею точку (по желанию)
        lastPosition = rb.position;
    }

    void FixedUpdate()
    {
        if (points == null || points.Length == 0) return;

        Vector2 target = (Vector2)points[current].position;
        Vector2 newPos = Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime);

        // Плавное, физически корректное перемещение платформы
        rb.MovePosition(newPos);

        // переключение точки при достижении
        if (Vector2.Distance(newPos, target) < 0.001f)
        {
            current++;
            if (current >= points.Length)
            {
                current = loop ? 0 : points.Length - 1;
            }
        }

        lastPosition = newPos;
    }
}