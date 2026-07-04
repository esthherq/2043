// Gem.cs
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class Gem : MonoBehaviour
{
    public AudioSource pickupSoundSource;
    private BoxCollider2D bc;
    private bool isPicked = false;

    private void Awake()
    {
        bc = GetComponent<BoxCollider2D>();
        bc.isTrigger = true;

        // Если не привязали внешний источник — берём свой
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
        if (pc != null)
            pc.gemsAmount++;

        pickupSoundSource?.Play();

        isPicked = true;
        gameObject.SetActive(false);
    }
}