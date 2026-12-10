using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class ItemPickup : MonoBehaviour
{
    private const float PickupPadding = 0.02f;

    [SerializeField] private LayerMask groundLayer;

    private readonly List<Collider2D> nearby = new List<Collider2D>();
    private readonly ContactFilter2D pickupFilter = new ContactFilter2D { useTriggers = false };
    private BoxCollider2D itemCollider;
    private bool collected;

    private void Awake()
    {
        itemCollider = GetComponent<BoxCollider2D>();

        int groundMask = groundLayer.value != 0 ? groundLayer.value : LayerMask.GetMask("Ground");
        if (groundMask != 0)
        {
            // Keep the drop on the ground while characters can walk through it.
            itemCollider.includeLayers = groundMask;
            itemCollider.excludeLayers = ~groundMask;
            itemCollider.layerOverridePriority = Mathf.Max(1, itemCollider.layerOverridePriority);
        }
    }

    private void FixedUpdate()
    {
        if (collected || !itemCollider.isActiveAndEnabled)
        {
            return;
        }

        // Check positions independently of the item's solid, ground-only collision.
        Bounds bounds = itemCollider.bounds;
        Vector2 size = (Vector2)bounds.size + Vector2.one * (2f * PickupPadding);
        Physics2D.OverlapBox(bounds.center, size, 0f, pickupFilter, nearby);

        foreach (Collider2D contact in nearby)
        {
            PlayerInventory inventory = contact.GetComponentInParent<PlayerInventory>();
            if (inventory == null || !inventory.isActiveAndEnabled)
            {
                continue;
            }

            ColliderDistance2D distance = itemCollider.Distance(contact);
            if (!distance.isValid || distance.distance > PickupPadding)
            {
                continue;
            }

            collected = true;
            inventory.CollectItem();
            Destroy(gameObject);
            return;
        }
    }
}
