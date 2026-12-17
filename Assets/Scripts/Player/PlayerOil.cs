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
    [SerializeField, Min(0.1f)] private float oilSpriteHeight = 0.48f;

    private const float PlacementGap = 0.15f;
    private const float GroundSearchHeight = 0.45f;
    private const float GroundSearchDepth = 0.55f;
    private const float SlickHeight = 0.18f;
    private const float FootTolerance = 0.08f;
    private static readonly Color OutlineColor = new Color32(84, 47, 19, 255);
    private static readonly Vector3 OutlineScale = new Vector3(1.08f, 1.28f, 1f);

    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[1];
    private readonly List<Collider2D> contacts = new List<Collider2D>();
    private readonly ContactFilter2D contactFilter = new ContactFilter2D { useTriggers = false };
    private Collider2D playerCollider;
    private SpriteRenderer slick;
    private SpriteRenderer outline;
    private Material slickMaterial;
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
        float startY = bounds.min.y + GroundSearchHeight;
        ContactFilter2D groundFilter = new ContactFilter2D { useTriggers = false };
        groundFilter.SetLayerMask(groundLayer.value != 0 ? groundLayer.value : LayerMask.GetMask("Ground"));
        groundFilter.SetNormalAngle(55f, 125f);
        float searchDistance = GroundSearchHeight + GroundSearchDepth;
        if (Physics2D.Raycast(new Vector2(x, startY), Vector2.down, groundFilter, groundHits, searchDistance) == 0 &&
            Physics2D.Raycast(new Vector2(bounds.center.x, startY), Vector2.down, groundFilter, groundHits, searchDistance) == 0)
        {
            return;
        }

        RaycastHit2D ground = groundHits[0];
        slickSurface = ground.point;
        ShowSlick(ground.collider);
        expiresAt = Time.timeAsDouble + oilDuration;
    }

    private void ShowSlick(Collider2D ground)
    {
        if (slick == null)
        {
            CreateSlickObject();
        }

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

        slick.sprite = sprite != null ? sprite : fallbackSprite;
        color.a = Mathf.Max(color.a, 0.8f);
        slick.color = color;
        outline.sprite = slick.sprite;

        Renderer groundRenderer = ground.GetComponentInParent<Renderer>();
        int sortingLayer = groundRenderer != null ? groundRenderer.sortingLayerID : 0;
        int groundOrder = groundRenderer != null ? groundRenderer.sortingOrder : 0;
        outline.sortingLayerID = sortingLayer;
        outline.sortingOrder = groundOrder + 1;
        slick.sortingLayerID = sortingLayer;
        slick.sortingOrder = groundOrder + 2;

        Bounds spriteBounds = slick.sprite.bounds;
        Vector3 scale = new Vector3(oilWidth / spriteBounds.size.x, oilSpriteHeight / spriteBounds.size.y, 1f);
        Vector3 anchor = new Vector3(spriteBounds.center.x, spriteBounds.min.y, 0f);
        Vector3 surface = new Vector3(slickSurface.x, slickSurface.y, transform.position.z);
        slick.transform.localScale = scale;
        slick.transform.position = surface - Vector3.Scale(anchor, scale);
        outline.transform.localPosition = anchor - Vector3.Scale(anchor, OutlineScale);
        slick.gameObject.SetActive(true);
    }

    private void CreateSlickObject()
    {
        slick = new GameObject("Oil Slick").AddComponent<SpriteRenderer>();
        outline = new GameObject("Outline").AddComponent<SpriteRenderer>();
        outline.transform.SetParent(slick.transform, false);
        outline.transform.localScale = OutlineScale;
        outline.color = OutlineColor;

        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader != null)
        {
            slickMaterial = new Material(shader);
            slick.sharedMaterial = slickMaterial;
            outline.sharedMaterial = slickMaterial;
        }
    }

    private void FixedUpdate()
    {
        if (slick == null || !slick.gameObject.activeInHierarchy)
        {
            return;
        }

        if (Time.fixedTimeAsDouble >= expiresAt)
        {
            slick.gameObject.SetActive(false);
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
                slick.gameObject.SetActive(false);
                return;
            }
        }
    }

    private void OnDisable()
    {
        if (slick != null)
        {
            slick.gameObject.SetActive(false);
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

        if (slickMaterial != null)
        {
            Destroy(slickMaterial);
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
