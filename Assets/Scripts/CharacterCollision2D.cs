using System.Collections.Generic;
using UnityEngine;

internal sealed class CharacterCollision2D
{
    private static PhysicsMaterial2D frictionlessMaterial;

    private readonly Rigidbody2D body;
    private readonly Collider2D[] colliders;
    private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
    private readonly ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
    private readonly bool isPlayer;

    public CharacterCollision2D(Rigidbody2D body, bool isPlayer)
    {
        this.body = body;
        this.isPlayer = isPlayer;
        colliders = body.GetComponentsInChildren<Collider2D>(true);

        if (frictionlessMaterial == null)
        {
            frictionlessMaterial = new PhysicsMaterial2D("Character Contact")
            {
                friction = 0f,
                bounciness = 0f
            };
        }

        foreach (Collider2D collider in colliders)
        {
            if (collider.attachedRigidbody == body && !collider.isTrigger)
            {
                collider.sharedMaterial = frictionlessMaterial;
            }
        }
    }

    public float LimitHorizontalSpeed(float speed)
    {
        if (speed == 0f)
        {
            return 0f;
        }

        float direction = Mathf.Sign(speed);
        float allowedTravel = Mathf.Abs(speed) * Time.fixedDeltaTime;
        float castDistance = allowedTravel * 2f;
        Vector2 castDirection = Vector2.right * direction;

        foreach (Collider2D collider in colliders)
        {
            if (collider == null || !collider.isActiveAndEnabled || collider.isTrigger ||
                collider.attachedRigidbody != body)
            {
                continue;
            }

            Bounds bounds = collider.bounds;
            collider.Cast(castDirection, filter, hits, castDistance);
            foreach (RaycastHit2D hit in hits)
            {
                if (hit.normal.x * direction >= -0.5f || !IsOpponent(hit.rigidbody))
                {
                    continue;
                }

                Bounds otherBounds = hit.collider.bounds;
                if ((otherBounds.center.x - bounds.center.x) * direction <= 0f ||
                    bounds.min.y >= otherBounds.max.y || bounds.max.y <= otherBounds.min.y)
                {
                    continue;
                }

                // Leave half the gap for the other body if it is also moving towards us.
                allowedTravel = Mathf.Min(allowedTravel, hit.distance * 0.5f);
            }
        }

        return direction * allowedTravel / Time.fixedDeltaTime;
    }

    private bool IsOpponent(Rigidbody2D other)
    {
        if (other == null || other == body)
        {
            return false;
        }

        if (isPlayer)
        {
            return other.GetComponent<EnemyHop>() != null || other.GetComponent<EnemyRun>() != null;
        }

        return other.GetComponent<PlayerMove>() != null;
    }
}
