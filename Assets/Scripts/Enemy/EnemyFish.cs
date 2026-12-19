using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(EnemyHealth))]
public sealed class EnemyFish : MonoBehaviour
{
    [SerializeField] private Rigidbody2D player;
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private LayerMask groundLayer;

    [SerializeField, Min(0.01f)] private float flySpeed = 4f;
    [SerializeField, Min(0.01f)] private float overheadTolerance = 0.18f;
    [SerializeField, Min(0.01f)] private float minimumDiveHeight = 0.8f;
    [SerializeField, Min(0.01f)] private float diveSpeed = 14f;
    [SerializeField, Min(0.01f)] private float maximumDiveDistance = 12f;
    [SerializeField, Min(0f)] private float stuckDuration = 1.5f;
    [SerializeField, Min(0.01f)] private float riseSpeed = 4.5f;
    [SerializeField, Min(0.1f)] private float activationDistance = 6f;

    private enum State { Searching, Diving, Stuck, Returning }

    private const float HeightTolerance = 0.02f;
    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[1];

    private Rigidbody2D body;
    private BoxCollider2D bodyCollider;
    private EnemyHealth health;
    private ContactFilter2D groundFilter;
    private State state;
    private float cruiseHeight;
    private double stuckUntil;
    private bool facingLeft;
    private Quaternion visualRestRotation;
    private EnemyActivation activation;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
        health = GetComponent<EnemyHealth>();
        cruiseHeight = body.position.y;

        body.gravityScale = 0f;
        body.constraints |= RigidbodyConstraints2D.FreezeRotation;
        body.sleepMode = RigidbodySleepMode2D.NeverSleep;
        // Overlap the player so a dive can continue all the way to the stage.
        bodyCollider.isTrigger = true;

        groundFilter.useTriggers = false;
        groundFilter.SetLayerMask(groundLayer.value != 0 ? groundLayer.value : LayerMask.GetMask("Ground"));

        if (visual == null)
        {
            visual = GetComponentInChildren<SpriteRenderer>();
        }

        if (visual != null && visual.transform != transform)
        {
            visualRestRotation = visual.transform.localRotation;
        }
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
        if (!activation.Check(ref player, body.position, activationDistance))
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        if (health.IsKnockedBack)
        {
            body.linearVelocity = new Vector2(body.linearVelocity.x, 0f);
            return;
        }

        body.linearVelocity = GetFlightVelocity(Time.fixedTimeAsDouble);
    }

    private Vector2 GetFlightVelocity(double now)
    {
        float step = Time.fixedDeltaTime;
        Vector2 position = body.position;

        if (state == State.Searching)
        {
            float heightError = cruiseHeight - position.y;
            float xSpeed = 0f;
            if (player != null)
            {
                Vector2 toPlayer = player.position - position;
                if (Mathf.Abs(toPlayer.x) <= overheadTolerance &&
                    toPlayer.y <= -minimumDiveHeight && Mathf.Abs(heightError) <= HeightTolerance)
                {
                    state = State.Diving;
                    SetVisualDirection(-90f);
                }
                else
                {
                    xSpeed = Mathf.Clamp(toPlayer.x / step, -flySpeed, flySpeed);
                    if (!Mathf.Approximately(xSpeed, 0f))
                    {
                        facingLeft = xSpeed < 0f;
                        SetVisualDirection(0f);
                    }
                }
            }

            if (state == State.Searching)
            {
                return new Vector2(xSpeed, Mathf.Clamp(heightError / step, -riseSpeed, riseSpeed));
            }
        }

        if (state == State.Diving)
        {
            float distanceLeft = position.y - (cruiseHeight - maximumDiveDistance);
            if (distanceLeft > HeightTolerance)
            {
                float travel = Mathf.Min(diveSpeed * step, distanceLeft);
                Bounds bounds = bodyCollider.bounds;
                // Check the real footprint before moving, including at full dive speed.
                if (Physics2D.BoxCast(bounds.center, bounds.size, 0f, Vector2.down,
                    groundFilter, groundHits, travel) > 0)
                {
                    state = State.Stuck;
                    stuckUntil = now + step + stuckDuration;
                    return Vector2.down * (groundHits[0].distance / step);
                }

                return Vector2.down * (travel / step);
            }

            // A dive over a gap returns without parking in midair.
            state = State.Returning;
            SetVisualDirection(90f);
        }

        if (state == State.Stuck)
        {
            if (now < stuckUntil)
            {
                return Vector2.zero;
            }

            state = State.Returning;
            SetVisualDirection(90f);
        }

        float riseDistance = cruiseHeight - position.y;
        if (riseDistance <= HeightTolerance)
        {
            state = State.Searching;
            SetVisualDirection(0f);
            return Vector2.zero;
        }

        return Vector2.up * Mathf.Min(riseSpeed, riseDistance / step);
    }

    private void SetVisualDirection(float angle)
    {
        if (visual == null)
        {
            return;
        }

        visual.flipX = angle == 0f && facingLeft;
        if (visual.transform != transform)
        {
            visual.transform.localRotation = visualRestRotation * Quaternion.Euler(0f, 0f, angle);
        }
    }
}
