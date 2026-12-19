using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
[DefaultExecutionOrder(100)] // Check contact after the oil and the enemy have updated the slip state.
public sealed class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 3;
    [SerializeField, Min(0)] private int contactDamage = 1;
    [SerializeField] private int currentHealth = 3;

    private const double DamageInterval = 1.0;
    private const double BlinkInterval = 0.08;
    private const double BlinkDuration = BlinkInterval * 6;
    private readonly List<Collider2D> contacts = new List<Collider2D>();
    private Rigidbody2D body;
    private SpriteRenderer[] sprites;
    private bool[] originalRenderingOff;
    private double nextDamageTime;
    private double? blinkStartedAt;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sprites = GetComponentsInChildren<SpriteRenderer>(true);
        originalRenderingOff = new bool[sprites.Length];
        currentHealth = maxHealth;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isActiveAndEnabled && DealsContactDamage(collision.collider, trigger: false))
        {
            TakeDamage(contactDamage);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TakeFlyingContactDamage(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TakeFlyingContactDamage(other);
    }

    private void TakeFlyingContactDamage(Collider2D other)
    {
        if (isActiveAndEnabled && DealsContactDamage(other, trigger: true))
        {
            TakeDamage(contactDamage);
        }
    }

    private void FixedUpdate()
    {
        if (contactDamage <= 0 || currentHealth == 0 || Time.timeAsDouble < nextDamageTime)
        {
            return;
        }

        // Query current contacts so damage continues even if a body is asleep.
        body.GetContacts(contacts);
        foreach (Collider2D contact in contacts)
        {
            if (DealsContactDamage(contact, trigger: false))
            {
                TakeDamage(contactDamage);
                return;
            }
        }
    }

    private void Update()
    {
        if (!blinkStartedAt.HasValue)
        {
            return;
        }

        double elapsed = Time.timeAsDouble - blinkStartedAt.Value;
        if (elapsed >= BlinkDuration)
        {
            StopBlink();
            return;
        }

        SetBlinkVisibility((int)(elapsed / BlinkInterval) % 2 == 0);
    }

    private void OnDisable()
    {
        StopBlink();
    }

    private void StartBlink(double now)
    {
        if (!isActiveAndEnabled || sprites.Length == 0)
        {
            return;
        }

        if (!blinkStartedAt.HasValue)
        {
            for (int i = 0; i < sprites.Length; i++)
            {
                originalRenderingOff[i] = sprites[i] != null && sprites[i].forceRenderingOff;
            }
        }

        blinkStartedAt = now;
        SetBlinkVisibility(true);
    }

    private void StopBlink()
    {
        if (blinkStartedAt.HasValue)
        {
            SetBlinkVisibility(false);
            blinkStartedAt = null;
        }
    }

    private void SetBlinkVisibility(bool hidden)
    {
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] != null)
            {
                sprites[i].forceRenderingOff = originalRenderingOff[i] || hidden;
            }
        }
    }

    private static bool DealsContactDamage(Collider2D contact, bool trigger)
    {
        EnemyRun animal = contact.GetComponentInParent<EnemyRun>();
        if (animal != null && animal.IsSlipped)
        {
            return false;
        }

        if (trigger)
        {
            return contact.GetComponentInParent<EnemyFly>() != null || contact.GetComponentInParent<EnemyFish>() != null;
        }

        return animal != null || contact.GetComponentInParent<EnemyHop>() != null;
    }

    public void TakeDamage(int amount)
    {
        double now = Time.timeAsDouble;
        if (amount <= 0 || currentHealth == 0 || now < nextDamageTime)
        {
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - amount);
        nextDamageTime = now + DamageInterval;
        StartBlink(now);
    }
}
