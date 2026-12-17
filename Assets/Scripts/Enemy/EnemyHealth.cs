using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class EnemyHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 3;
    [SerializeField] private int currentHealth = 3;
    [SerializeField, Min(0)] private int experienceReward = 10;
    [SerializeField] private GameObject dropItemPrefab;
    [SerializeField, Min(0f)] private float knockbackSpeed = 3f;
    [SerializeField, Min(0f)] private float knockbackDuration = 0.12f;

    private Rigidbody2D body;
    private DamageBlink damageBlink;
    private double knockbackEndsAt;

    public bool IsKnockedBack => Time.timeAsDouble < knockbackEndsAt;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        currentHealth = maxHealth;
    }

    private void Start()
    {
        damageBlink = new DamageBlink(GetComponentsInChildren<SpriteRenderer>(true));
    }

    private void Update()
    {
        damageBlink?.Update(Time.timeAsDouble);
    }

    private void OnDisable()
    {
        damageBlink?.Stop();
    }

    public bool Defeat(PlayerProgression attacker, Vector3? dropPosition = null)
    {
        if (currentHealth == 0)
        {
            return false;
        }

        currentHealth = 0;
        if (attacker != null)
        {
            attacker.GainExperience(experienceReward);
        }

        if (dropItemPrefab != null)
        {
            Instantiate(dropItemPrefab, dropPosition ?? transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
        return true;
    }

    public void TakeDamage(int amount, int direction, PlayerProgression attacker = null)
    {
        if (amount <= 0 || currentHealth == 0)
        {
            return;
        }

        if (amount >= currentHealth)
        {
            Defeat(attacker);
            return;
        }

        currentHealth -= amount;
        double now = Time.timeAsDouble;
        if (isActiveAndEnabled)
        {
            damageBlink?.Start(now);
        }

        if (knockbackSpeed > 0f && knockbackDuration > 0f)
        {
            knockbackEndsAt = now + knockbackDuration;
            Vector2 velocity = body.linearVelocity;
            velocity.x = direction * knockbackSpeed;
            body.linearVelocity = velocity;
        }
    }
}
