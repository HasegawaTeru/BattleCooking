using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 3;
    [SerializeField, Min(0)] private int contactDamage = 1;
    [SerializeField] private int currentHealth = 3;

    private const double DamageInterval = 1.0;
    private readonly List<Collider2D> contacts = new List<Collider2D>();
    private Rigidbody2D body;
    private DamageBlink damageBlink;
    private double nextDamageTime;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        damageBlink = new DamageBlink(GetComponentsInChildren<SpriteRenderer>(true));
        currentHealth = maxHealth;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isActiveAndEnabled && IsEnemy(collision.collider))
        {
            TakeDamage(contactDamage);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TakeFishContactDamage(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TakeFishContactDamage(other);
    }

    private void TakeFishContactDamage(Collider2D other)
    {
        if (isActiveAndEnabled && other.GetComponentInParent<EnemyFish>() != null)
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
            if (IsEnemy(contact))
            {
                TakeDamage(contactDamage);
                return;
            }
        }
    }

    private void Update()
    {
        damageBlink.Update(Time.timeAsDouble);
    }

    private void OnDisable()
    {
        damageBlink?.Stop();
    }

    private static bool IsEnemy(Collider2D contact)
    {
        return contact.GetComponentInParent<EnemyHop>() != null ||
            contact.GetComponentInParent<EnemyRun>() != null;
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
        if (isActiveAndEnabled)
        {
            damageBlink?.Start(now);
        }
    }
}
