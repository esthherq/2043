using UnityEngine;

public class VerticalBob : MonoBehaviour
{
    [Tooltip("Амплитуда смещения по Y (максимум вверх/вниз).")]
    public float amplitude = 0.5f;

    [Tooltip("Частота колебаний (циклов в секунду).")]
    public float frequency = 1f;

    private Vector3 startPos;

    void Start()
    {
        startPos = transform.localPosition;
    }

    void Update()
    {
        float yOffset = Mathf.Sin(Time.time * frequency * 2f * Mathf.PI) * amplitude;
        transform.localPosition = new Vector3(startPos.x, startPos.y + yOffset, startPos.z);
    }
}