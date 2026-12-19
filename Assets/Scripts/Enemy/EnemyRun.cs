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
    [SerializeField, Min(0.1f)] private float activationDistance = 6f;

    private enum State
    {
        Approaching,
        Preparing,
        Charging,
        Slipped
    }

    private const float HorizontalDeadZone = 0.05f;
    private static readonly Quaternion SlippedRotation = Quaternion.Euler(0f, 0f, 90f);

    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private CharacterCollision2D characterCollision;
    private Vector3 visualRestPosition;
    private Quaternion visualRestRotation;
    private Vector3 visualRestScale;
    private SpriteRenderer visualSprite;
    private SpriteRenderer rootSprite;
    private SpriteRenderer effectSprite;
    private bool usingEffectSprite;
    private bool originalRenderingOff;
    private bool showingSlipPose;
    private State state;
    private double stateEndsAt;
    private float chargeVelocity;
    private EnemyActivation activation;

    public bool IsSlipped => state == State.Slipped;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        body.constraints |= RigidbodyConstraints2D.FreezeRotation;
        characterCollision = new CharacterCollision2D(body, isPlayer: false);
        if (!IsVisualChild(visual))
        {
            SpriteRenderer sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null && sprite.transform == transform)
            {
                rootSprite = sprite;
                effectSprite = CreateEffectSprite(sprite);
                visual = effectSprite.transform;
            }
            else
            {
                visual = sprite != null && IsVisualChild(sprite.transform) ? sprite.transform : null;
            }
        }

        if (visual != null)
        {
            visualRestPosition = visual.localPosition;
            visualRestRotation = visual.localRotation;
            visualRestScale = visual.localScale;
            visualSprite = visual.GetComponentInChildren<SpriteRenderer>();
        }
    }

    private bool IsVisualChild(Transform candidate)
    {
        return candidate != null && candidate != transform && candidate.IsChildOf(transform) &&
            candidate.GetComponentInChildren<Collider2D>(true) == null &&
            candidate.GetComponentInChildren<Rigidbody2D>(true) == null;
    }

    private SpriteRenderer CreateEffectSprite(SpriteRenderer source)
    {
        // Keep the original renderer on the physics object for existing scenes.
        GameObject child = new GameObject("Enemy Effect Sprite");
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
        Vector2 velocity = body.linearVelocity;
        bool canMove = activation.Check(ref player, body.position, activationDistance);
        velocity.x = canMove || IsSlipped
            ? characterCollision.LimitHorizontalSpeed(GetHorizontalSpeed(Time.fixedTimeAsDouble))
            : 0f;
        body.linearVelocity = velocity;
    }

    public bool TrySlipOnOil(float duration)
    {
        if (!isActiveAndEnabled || IsSlipped)
        {
            return false;
        }

        Vector2 velocity = body.linearVelocity;
        if (Mathf.Abs(velocity.x) <= HorizontalDeadZone || Mathf.Abs(velocity.y) > 0.2f)
        {
            return false;
        }

        state = State.Slipped;
        stateEndsAt = Time.fixedTimeAsDouble + duration;
        velocity.x = 0f;
        body.linearVelocity = velocity;
        return true;
    }

    private void LateUpdate()
    {
        if (visual == null)
        {
            return;
        }

        bool shaking = state == State.Preparing;
        if (effectSprite != null && rootSprite != null)
        {
            UpdateEffectSprite(shaking || IsSlipped);
        }

        float offset = 0f;
        if (shaking)
        {
            double windupStartedAt = stateEndsAt - windupTime;
            float elapsed = Mathf.Clamp((float)(Time.timeAsDouble - windupStartedAt), 0f, windupTime);
            offset = Mathf.Sin(elapsed * shakesPerSecond * 2f * Mathf.PI) * shakeAmplitude;
        }

        visual.localPosition = visualRestPosition + Vector3.right * offset;
        if (IsSlipped)
        {
            visual.localRotation = visualRestRotation * SlippedRotation;
            visual.localScale = Vector3.Scale(visualRestScale, new Vector3(0.55f, 1f, 1f));
            if (visualSprite != null)
            {
                visual.position += Vector3.up * (bodyCollider.bounds.min.y - visualSprite.bounds.min.y);
            }
            showingSlipPose = true;
        }
        else
        {
            ResetSlipPose();
        }
    }

    private void ResetSlipPose()
    {
        if (showingSlipPose)
        {
            visual.localRotation = visualRestRotation;
            visual.localScale = visualRestScale;
            showingSlipPose = false;
        }
    }

    private void UpdateEffectSprite(bool visible)
    {
        if (!visible)
        {
            if (usingEffectSprite)
            {
                rootSprite.forceRenderingOff = originalRenderingOff;
                effectSprite.enabled = false;
                usingEffectSprite = false;
            }
            return;
        }

        if (!usingEffectSprite)
        {
            originalRenderingOff = rootSprite.forceRenderingOff;
            rootSprite.forceRenderingOff = true;
            usingEffectSprite = true;
        }

        effectSprite.sprite = rootSprite.sprite;
        effectSprite.color = rootSprite.color;
        effectSprite.flipX = rootSprite.flipX;
        effectSprite.flipY = rootSprite.flipY;
        if (effectSprite.drawMode != SpriteDrawMode.Simple)
        {
            effectSprite.size = rootSprite.size;
        }
        effectSprite.enabled = rootSprite.enabled && !originalRenderingOff;
    }

    private void OnDisable()
    {
        if (effectSprite != null && rootSprite != null)
        {
            UpdateEffectSprite(false);
        }

        if (visual != null)
        {
            visual.localPosition = visualRestPosition;
            ResetSlipPose();
        }

        if (IsSlipped)
        {
            state = State.Approaching;
        }
    }

    private void OnDestroy()
    {
        if (effectSprite != null)
        {
            Destroy(effectSprite.gameObject);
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

            case State.Slipped:
                if (now >= stateEndsAt)
                {
                    state = State.Approaching;
                }
                break;
        }

        return 0f;
    }
}
