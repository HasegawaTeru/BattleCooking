using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public sealed class EnemyRun : MonoBehaviour
{
    [SerializeField] private Rigidbody2D player;
    [FormerlySerializedAs("detectionRange")]
    [SerializeField, Min(0f)] private float triggerDistance = 4f;
    [SerializeField, Min(0f)] private float approachSpeed = 1.5f;
    [SerializeField, Min(0f)] private float windupTime = 1f;
    [SerializeField, Min(0f)] private float chargeSpeed = 8f;
    [SerializeField, Min(0.01f)] private float chargeDuration = 0.65f;

    [SerializeField, Tooltip("Optional sprite-only child. If empty, the enemy sprite is found automatically.")]
    private Transform visual;
    [SerializeField, Min(0f)] private float shakeAmplitude = 0.12f;
    [SerializeField, Min(0f)] private float shakesPerSecond = 12f;

    private enum State
    {
        Approaching,
        Preparing,
        Charging
    }

    private const float HorizontalDeadZone = 0.05f;

    private Rigidbody2D body;
    private EnemyHealth health;
    private CharacterCollision2D characterCollision;
    private Vector3 visualRestPosition;
    private SpriteRenderer rootSprite;
    private SpriteRenderer shakeSprite;
    private bool usingShakeSprite;
    private bool originalRenderingOff;
    private State state;
    private double stateEndsAt;
    private float chargeVelocity;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        health = GetComponent<EnemyHealth>();
        body.constraints |= RigidbodyConstraints2D.FreezeRotation;
        characterCollision = new CharacterCollision2D(body, isPlayer: false);
        if (!IsVisualChild(visual))
        {
            SpriteRenderer sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null && sprite.transform == transform)
            {
                rootSprite = sprite;
                shakeSprite = CreateShakeSprite(sprite);
                visual = shakeSprite.transform;
            }
            else
            {
                visual = sprite != null && IsVisualChild(sprite.transform) ? sprite.transform : null;
            }
        }

        if (visual != null)
        {
            visualRestPosition = visual.localPosition;
        }
    }

    private bool IsVisualChild(Transform candidate)
    {
        return candidate != null && candidate != transform && candidate.IsChildOf(transform) &&
            candidate.GetComponentInChildren<Collider2D>(true) == null &&
            candidate.GetComponentInChildren<Rigidbody2D>(true) == null;
    }

    private SpriteRenderer CreateShakeSprite(SpriteRenderer source)
    {
        // Keep the original renderer on the physics object for existing scenes.
        GameObject child = new GameObject("Windup Sprite");
        child.layer = source.gameObject.layer;
        child.transform.SetParent(transform, false);

        SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
        renderer.enabled = false;
        renderer.sharedMaterials = source.sharedMaterials;
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder;
        renderer.maskInteraction = source.maskInteraction;
        renderer.spriteSortPoint = source.spriteSortPoint;
        renderer.drawMode = source.drawMode;
        renderer.tileMode = source.tileMode;
        renderer.adaptiveModeThreshold = source.adaptiveModeThreshold;
        return renderer;
    }

    private void Start()
    {
        if (player == null)
        {
            PlayerMove playerMove = FindAnyObjectByType<PlayerMove>();
            if (playerMove != null)
            {
                player = playerMove.GetComponent<Rigidbody2D>();
            }
        }
    }

    private void FixedUpdate()
    {
        if (health != null && health.IsKnockedBack)
        {
            return;
        }

        Vector2 velocity = body.linearVelocity;
        velocity.x = characterCollision.LimitHorizontalSpeed(GetHorizontalSpeed(Time.fixedTimeAsDouble));
        body.linearVelocity = velocity;
    }

    private void LateUpdate()
    {
        if (visual == null)
        {
            return;
        }

        bool shaking = state == State.Preparing;
        if (shakeSprite != null && rootSprite != null)
        {
            UpdateShakeSprite(shaking);
        }

        float offset = 0f;
        if (shaking)
        {
            double windupStartedAt = stateEndsAt - windupTime;
            float elapsed = Mathf.Clamp((float)(Time.timeAsDouble - windupStartedAt), 0f, windupTime);
            offset = Mathf.Sin(elapsed * shakesPerSecond * 2f * Mathf.PI) * shakeAmplitude;
        }

        visual.localPosition = visualRestPosition + Vector3.right * offset;
    }

    private void UpdateShakeSprite(bool shaking)
    {
        if (!shaking)
        {
            if (usingShakeSprite)
            {
                rootSprite.forceRenderingOff = originalRenderingOff;
                shakeSprite.enabled = false;
                usingShakeSprite = false;
            }
            return;
        }

        if (!usingShakeSprite)
        {
            originalRenderingOff = rootSprite.forceRenderingOff;
            rootSprite.forceRenderingOff = true;
            usingShakeSprite = true;
        }

        shakeSprite.sprite = rootSprite.sprite;
        shakeSprite.color = rootSprite.color;
        shakeSprite.flipX = rootSprite.flipX;
        shakeSprite.flipY = rootSprite.flipY;
        if (shakeSprite.drawMode != SpriteDrawMode.Simple)
        {
            shakeSprite.size = rootSprite.size;
        }
        shakeSprite.enabled = rootSprite.enabled && !originalRenderingOff;
    }

    private void OnDisable()
    {
        if (shakeSprite != null && rootSprite != null)
        {
            UpdateShakeSprite(false);
        }

        if (visual != null)
        {
            visual.localPosition = visualRestPosition;
        }
    }

    private void OnDestroy()
    {
        if (shakeSprite != null)
        {
            Destroy(shakeSprite.gameObject);
        }
    }

    private float GetHorizontalSpeed(double now)
    {
        switch (state)
        {
            case State.Approaching:
                if (player == null)
                {
                    break;
                }

                Vector2 toPlayer = player.position - body.position;
                if (Mathf.Abs(toPlayer.x) <= HorizontalDeadZone)
                {
                    break;
                }

                if (toPlayer.sqrMagnitude >= triggerDistance * triggerDistance)
                {
                    return Mathf.Clamp(toPlayer.x / Time.fixedDeltaTime, -approachSpeed, approachSpeed);
                }

                state = State.Preparing;
                stateEndsAt = now + windupTime;
                break;

            case State.Preparing:
                if (now >= stateEndsAt)
                {
                    state = State.Approaching;
                    if (player != null)
                    {
                        float offset = player.position.x - body.position.x;
                        if (Mathf.Abs(offset) > HorizontalDeadZone)
                        {
                            // Commit to this direction until the charge ends.
                            chargeVelocity = Mathf.Sign(offset) * chargeSpeed;
                            state = State.Charging;
                            stateEndsAt = now + chargeDuration;
                            return chargeVelocity;
                        }
                    }
                }
                break;

            case State.Charging:
                if (now < stateEndsAt)
                {
                    return chargeVelocity;
                }
                state = State.Approaching;
                break;
        }

        return 0f;
    }
}
