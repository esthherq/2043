using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class AmmoPickup : MonoBehaviour
{
    [SerializeField] private int ammoAmount = 2;
    [SerializeField] private AudioSource pickupSoundSource;

    private BoxCollider2D triggerCollider;
    private bool isPicked = false;

    private void Awake()
    {
        triggerCollider = GetComponent<BoxCollider2D>();
        triggerCollider.isTrigger = true;

        // Если в инспекторе не привязали — пытаемся найти на том же объекте
        if (pickupSoundSource == null)
            pickupSoundSource = GetComponent<AudioSource>();

        if (pickupSoundSource != null)
            pickupSoundSource.playOnAwake = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isPicked || !other.CompareTag("Player"))
            return;

        var pc = other.GetComponent<PlayerController>();
        if (pc != null && pc.CurrentAmmo < pc.MaxAmmo)
        {
            pc.AddAmmo(ammoAmount);
        }

        pickupSoundSource?.Play();

        isPicked = true;
        gameObject.SetActive(false);
    }
}