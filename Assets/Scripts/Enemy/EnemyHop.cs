using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class EnemyHop : MonoBehaviour
{
    [SerializeField] private Rigidbody2D player;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField, Min(1.01f)] private float gravityMultiplier = 2.5f;
    [SerializeField, Min(0f)] private float jumpSpeed = 8f;
    [SerializeField, Min(0f)] private float moveSpeed = 4f;
    [SerializeField, Min(0f)] private float groundPause = 0.35f;
    [SerializeField, Min(0.1f)] private float activationDistance = 6f;

    private const float GroundProbeHeight = 0.12f;
    private const float HorizontalDeadZone = 0.05f;
    private readonly Collider2D[] groundHits = new Collider2D[1];

    private Rigidbody2D body;
    private CharacterCollision2D characterCollision;
    private Collider2D bodyCollider;
    private ContactFilter2D groundFilter;
    private float pauseRemaining;
    private bool isHopping;
    private EnemyActivation activation;

    protected void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.constraints |= RigidbodyConstraints2D.FreezeRotation;
        characterCollision = new CharacterCollision2D(body, isPlayer: false);
        bodyCollider = GetComponent<Collider2D>();
        // The reserved Ground layer is also used when adding this component in the Inspector.
        if (groundLayer.value == 0)
        {
            groundLayer = LayerMask.GetMask("Ground");
        }

        groundFilter.useTriggers = false;
        groundFilter.SetLayerMask(groundLayer);
        pauseRemaining = groundPause;
    }

    protected void Start()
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

    protected void FixedUpdate()
    {
        Vector2 velocity = body.linearVelocity;
        if (!activation.Check(ref player, body.position, activationDistance) || player == null)
        {
            body.linearVelocity = new Vector2(0f, velocity.y);
            return;
        }

        body.gravityScale = Mathf.Max(1f, player.gravityScale * gravityMultiplier);

        float offset = player.position.x - body.position.x;
        bool grounded = velocity.y <= 0.1f && HasGroundBelow();
        if (grounded)
        {
            isHopping = false;
            pauseRemaining -= Time.fixedDeltaTime;

            if (pauseRemaining <= 0f && Mathf.Abs(offset) > HorizontalDeadZone && jumpSpeed > 0f)
            {
                velocity.y = jumpSpeed;
                pauseRemaining = groundPause;
                isHopping = true;
            }
        }

        // Recompute the direction in flight if the player crosses underneath.
        velocity.x = isHopping && Mathf.Abs(offset) > HorizontalDeadZone
            ? Mathf.Clamp(offset / Time.fixedDeltaTime, -moveSpeed, moveSpeed)
            : 0f;
        velocity.x = characterCollision.LimitHorizontalSpeed(velocity.x);
        body.linearVelocity = velocity;
    }

    private bool HasGroundBelow()
    {
        Bounds bounds = bodyCollider.bounds;
        Vector2 feet = new Vector2(bounds.center.x, bounds.min.y);
        Vector2 probeSize = new Vector2(bounds.size.x * 0.8f, GroundProbeHeight);
        return Physics2D.OverlapBox(feet, probeSize, 0f, groundFilter, groundHits) > 0;
    }
}
