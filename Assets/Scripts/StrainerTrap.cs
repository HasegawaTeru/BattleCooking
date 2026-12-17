using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
public sealed class StrainerTrap : MonoBehaviour
{
    [SerializeField, Min(0f)] private float placementRange = 1.75f;
    [SerializeField, Tooltip("Optional marker on solid ground for dropping the slime's ingredient.")]
    private Transform dropPoint;

    private BoxCollider2D captureArea;
    private SpriteRenderer visual;
    private bool armed;
    private PlayerProgression owner;
    private Vector3 placementPosition;

    private void Awake()
    {
        captureArea = GetComponent<BoxCollider2D>();
        captureArea.isTrigger = true;
        visual = GetComponent<SpriteRenderer>();
        visual.enabled = false;
    }

    public static void TryPlaceNearest(Vector3 playerPosition, PlayerProgression player)
    {
        StrainerTrap nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (StrainerTrap trap in FindObjectsByType<StrainerTrap>())
        {
            if (!trap.isActiveAndEnabled || trap.armed || !trap.captureArea.isActiveAndEnabled ||
                playerPosition.y < trap.captureArea.bounds.max.y)
            {
                continue;
            }

            Vector2 fromTrap = (Vector2)playerPosition - trap.captureArea.ClosestPoint(playerPosition);
            float distance = fromTrap.sqrMagnitude;
            if (distance <= trap.placementRange * trap.placementRange && distance < nearestDistance)
            {
                nearest = trap;
                nearestDistance = distance;
            }
        }

        if (nearest != null)
        {
            nearest.owner = player;
            nearest.placementPosition = playerPosition;
            nearest.armed = true;
            nearest.visual.enabled = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryCatchSlime(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryCatchSlime(other);
    }

    private void TryCatchSlime(Collider2D other)
    {
        Rigidbody2D body = other.attachedRigidbody;
        if (!isActiveAndEnabled || !armed || other.isTrigger || body == null || body.linearVelocity.y > 0f)
        {
            return;
        }

        EnemyHop slime = body.GetComponent<EnemyHop>();
        if (slime == null || !slime.TryGetComponent(out EnemyHealth health))
        {
            return;
        }

        Vector3 dropPosition = dropPoint != null ? dropPoint.position : placementPosition;
        if (health.Defeat(owner, dropPosition))
        {
            armed = false;
            visual.enabled = false;
            owner = null;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (TryGetComponent(out BoxCollider2D area))
        {
            Color previousColor = Gizmos.color;
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.color = Color.yellow;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(area.offset, area.size);
            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }
    }
}
