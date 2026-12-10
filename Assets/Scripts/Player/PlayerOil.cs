using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerOil : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float oilWidth = 2f;
    [SerializeField, Min(0.1f)] private float oilDuration = 6f;
    [SerializeField, Min(0.1f)] private float slipDuration = 3f;
    [SerializeField, Tooltip("Use the sprite and color from a Unity shape such as Circle or Square.")]
    private SpriteRenderer oilShape;
    [SerializeField] private Sprite oilSprite;
    [SerializeField, Min(0.1f)] private float oilSpriteHeight = 0.34f;

    private const float PlacementGap = 0.15f;
    private const float GroundSearchHeight = 0.45f;
    private const float GroundSearchDepth = 0.55f;
    private const float SlickHeight = 0.18f;
    private const float FootTolerance = 0.08f;

    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[1];
    private readonly List<Collider2D> contacts = new List<Collider2D>();
    private readonly ContactFilter2D contactFilter = new ContactFilter2D { useTriggers = false };
    private Collider2D playerCollider;
    private SpriteRenderer slick;
    private Sprite fallbackSprite;
    private Vector2 slickSurface;
    private double expiresAt;

    private void Awake()
    {
        playerCollider = GetComponentInChildren<Collider2D>();
    }

    public void TrySpread(int direction, LayerMask groundLayer)
    {
        if (!isActiveAndEnabled || playerCollider == null)
        {
            return;
        }

        Bounds bounds = playerCollider.bounds;
        float x = bounds.center.x + direction * (bounds.extents.x + PlacementGap + oilWidth * 0.5f);
        Vector2 start = new Vector2(x, bounds.min.y + GroundSearchHeight);
        ContactFilter2D groundFilter = new ContactFilter2D { useTriggers = false };
        groundFilter.SetLayerMask(groundLayer.value != 0 ? groundLayer.value : LayerMask.GetMask("Ground"));
        groundFilter.SetNormalAngle(55f, 125f);
        if (Physics2D.Raycast(start, Vector2.down, groundFilter, groundHits,
            GroundSearchHeight + GroundSearchDepth) == 0)
        {
            return;
        }

        slickSurface = groundHits[0].point;
        ShowSlick();
        expiresAt = Time.timeAsDouble + oilDuration;
    }

    private void ShowSlick()
    {
        if (slick == null)
        {
            slick = new GameObject("Oil Slick").AddComponent<SpriteRenderer>();
            slick.sortingOrder = 1;
        }

        if (oilSprite == null && fallbackSprite == null)
            Sprite sprite = oilSprite;
        Color color = Color.white;
        if (oilShape != null && oilShape.sprite != null)
        {
            sprite = oilShape.sprite;
            color = oilShape.color;
        }

        if (sprite == null && fallbackSprite == null)
        {
            fallbackSprite = CreateFallbackSprite();
        }

        slick.sprite = oilSprite != null ? oilSprite : fallbackSprite;
        slick.sprite = sprite != null ? sprite : fallbackSprite;
        slick.color = color;
        Bounds spriteBounds = slick.sprite.bounds;
        Vector3 scale = new Vector3(oilWidth / spriteBounds.size.x, oilSpriteHeight / spriteBounds.size.y, 1f);
        Vector3 anchor = new Vector3(spriteBounds.center.x, spriteBounds.min.y, 0f);
        Vector3 surface = new Vector3(slickSurface.x, slickSurface.y, transform.position.z);
        slick.transform.localScale = scale;
        slick.transform.position = surface - Vector3.Scale(anchor, scale);
        slick.enabled = true;
    }

    private void FixedUpdate()
    {
        if (slick == null || !slick.enabled)
        {
            return;
        }

        if (Time.fixedTimeAsDouble >= expiresAt)
        {
            slick.enabled = false;
            return;
        }

        Vector2 center = slickSurface + Vector2.up * (SlickHeight * 0.5f);
        Physics2D.OverlapBox(center, new Vector2(oilWidth, SlickHeight), 0f, contactFilter, contacts);
        foreach (Collider2D contact in contacts)
        {
            EnemyRun animal = contact.GetComponentInParent<EnemyRun>();
            if (animal != null && Mathf.Abs(contact.bounds.min.y - slickSurface.y) <= FootTolerance &&
                animal.TrySlipOnOil(slipDuration))
            {
                slick.enabled = false;
                return;
            }
        }
    }

    private void OnDisable()
    {
        if (slick != null)
        {
            slick.enabled = false;
        }
    }

    private void OnDestroy()
    {
        if (slick != null)
        {
            Destroy(slick.gameObject);
        }

        if (fallbackSprite != null)
        {
            Destroy(fallbackSprite.texture);
            Destroy(fallbackSprite);
        }
    }

    private static Sprite CreateFallbackSprite()
    {
        const int size = 24;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        Color32[] pixels = new Color32[size * size];
        Color32 edge = new Color32(93, 51, 21, 255);
        Color32 oil = new Color32(219, 147, 36, 230);
        Color32 shine = new Color32(255, 213, 94, 245);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 point = new Vector2(x + 0.5f, y + 0.5f) / (size * 0.5f) - Vector2.one;
                float distance = point.sqrMagnitude;
                if (distance > 1f)
                {
                    continue;
                }

                Color32 interior = distance < 0.65f && point.y > 0f ? shine : oil;
                pixels[y * size + x] = distance > 0.81f ? edge : interior;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false);
        return Sprite.Create(texture, new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0f), size, 0, SpriteMeshType.FullRect);
    }
}