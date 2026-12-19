using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerAttack : MonoBehaviour
{
    [SerializeField] private Vector2 attackSize = Vector2.one;
    [SerializeField, Min(0f)] private float attackInterval = 0.5f;
    [SerializeField, Min(1)] private int damage = 1;
    [SerializeField, Min(0f)] private float finisherReach = 0.8f;

    private const double RangeDisplayDuration = 0.2;
    private readonly List<Collider2D> hits = new List<Collider2D>();
    private readonly HashSet<EnemyHealth> hitEnemies = new HashSet<EnemyHealth>();
    private readonly ContactFilter2D attackFilter = new ContactFilter2D { useTriggers = true };
    private Collider2D bodyCollider;
    private PlayerProgression progression;
    private SpriteRenderer rangeDisplay;
    private Sprite rangeSprite;
    private double nextAttackTime;
    private double rangeVisibleUntil;

    private void Awake()
    {
        bodyCollider = GetComponentInChildren<Collider2D>();
        progression = GetComponent<PlayerProgression>();
    }

    private void Update()
    {
        if (rangeDisplay != null && rangeDisplay.enabled && Time.timeAsDouble >= rangeVisibleUntil)
        {
            rangeDisplay.enabled = false;
        }
    }

    private void OnDisable()
    {
        if (rangeDisplay != null)
        {
            rangeDisplay.enabled = false;
        }
    }

    private void OnDestroy()
    {
        if (rangeDisplay != null)
        {
            Destroy(rangeDisplay.gameObject);
        }

        if (rangeSprite != null)
        {
            Destroy(rangeSprite.texture);
            Destroy(rangeSprite);
        }
    }

    public void TryAttack(int direction)
    {
        double now = Time.timeAsDouble;
        if (!isActiveAndEnabled || bodyCollider == null || !bodyCollider.isActiveAndEnabled || now < nextAttackTime)
        {
            return;
        }

        nextAttackTime = now + attackInterval;
        Bounds bounds = bodyCollider.bounds;
        Vector2 finisherSize = (Vector2)bounds.size + Vector2.one * (2f * finisherReach);
        if (TryFinishSlippedAnimal(bounds.center, finisherSize))
        {
            ShowAttackRange(bounds.center, finisherSize, now);
            return;
        }

        Vector3 center = bounds.center;
        center.x += direction * (bounds.extents.x + attackSize.x * 0.5f);
        ShowAttackRange(center, attackSize, now);
        Physics2D.OverlapBox(center, attackSize, 0f, attackFilter, hits);
        hitEnemies.Clear();
        foreach (Collider2D hit in hits)
        {
            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy != null && hitEnemies.Add(enemy))
            {
                EnemyRun animal = hit.GetComponentInParent<EnemyRun>();
                if (animal != null && animal.IsSlipped)
                {
                    enemy.Defeat(progression);
                }
                else
                {
                    enemy.TakeDamage(damage, direction, progression);
                }
            }
        }
    }

    private bool TryFinishSlippedAnimal(Vector2 center, Vector2 size)
    {
        Physics2D.OverlapBox(center, size, 0f, attackFilter, hits);
        EnemyHealth nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (Collider2D hit in hits)
        {
            EnemyRun animal = hit.GetComponentInParent<EnemyRun>();
            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if (animal == null || !animal.IsSlipped || enemy == null)
            {
                continue;
            }

            ColliderDistance2D distance = bodyCollider.Distance(hit);
            if (distance.isValid && distance.distance <= finisherReach && distance.distance < nearestDistance)
            {
                nearest = enemy;
                nearestDistance = distance.distance;
            }
        }

        return nearest != null && nearest.Defeat(progression);
    }

    private void ShowAttackRange(Vector3 center, Vector2 size, double now)
    {
        if (rangeDisplay == null)
        {
            rangeDisplay = CreateRangeDisplay();
        }

        rangeDisplay.transform.position = center;
        rangeDisplay.transform.localScale = new Vector3(size.x, size.y, 1f);
        rangeDisplay.enabled = true;
        rangeVisibleUntil = now + RangeDisplayDuration;
    }

    private SpriteRenderer CreateRangeDisplay()
    {
        // Use one world-space sprite so the box stays where the attack was tested.
        GameObject display = new GameObject("Attack Range");
        display.layer = gameObject.layer;
        SpriteRenderer renderer = display.AddComponent<SpriteRenderer>();
        rangeSprite = CreateRangeSprite();
        renderer.sprite = rangeSprite;
        renderer.color = new Color(1f, 0.76f, 0.22f, 0.9f);
        renderer.sortingOrder = 1;

        SpriteRenderer playerSprite = GetComponentInChildren<SpriteRenderer>();
        if (playerSprite != null)
        {
            renderer.sharedMaterial = playerSprite.sharedMaterial;
            renderer.sortingLayerID = playerSprite.sortingLayerID;
            renderer.sortingOrder = playerSprite.sortingOrder + 1;
        }

        return renderer;
    }

    private static Sprite CreateRangeSprite()
    {
        const int size = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool border = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                pixels[y * size + x] = new Color32(255, 255, 255, border ? (byte)255 : (byte)72);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false);
        return Sprite.Create(texture, new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
    }
}