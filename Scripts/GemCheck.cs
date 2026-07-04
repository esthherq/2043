using UnityEngine;

public class GemCheck : MonoBehaviour
{
    [SerializeField] PlayerController player;
    [SerializeField] int required = 3;

    void Start()
    {
        if (player == null) player = FindObjectOfType<PlayerController>();
    }

    void Update()
    {
        if (player != null && player.gemsAmount >= required)
            gameObject.SetActive(false);
    }
}