using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMove : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float jumpSpeed = 8f;

    [SerializeField] private LayerMask groundLayer;

    [SerializeField, Min(0f)] private float jumpBufferTime = 0.16f;
    [SerializeField, Min(0f)] private float coyoteTime = 0.1f;

    private const float GroundProbeDistance = 0.03f;
    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[1];
    private ContactFilter2D groundFilter;

    private Rigidbody2D body;
    private CharacterCollision2D characterCollision;
    private PlayerAttack attack;
    private SpriteRenderer sprite;
    private bool initialFlipX;
    private int facingDirection = 1;
    private float moveInput;
    private float jumpBufferRemaining;

    private float coyoteRemaining;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.constraints |= RigidbodyConstraints2D.FreezeRotation;
        characterCollision = new CharacterCollision2D(body, isPlayer: true);
        attack = GetComponent<PlayerAttack>();
        sprite = GetComponentInChildren<SpriteRenderer>();
        initialFlipX = sprite != null && sprite.flipX;
        groundFilter.useTriggers = false;
        groundFilter.SetLayerMask(groundLayer);
        groundFilter.SetNormalAngle(45f, 135f);
    }

    void Update()
    {
        moveInput = 0f;

#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed) moveInput -= 1f;
            if (keyboard.dKey.isPressed) moveInput += 1f;
        }

        bool jumpPressed = keyboard?.spaceKey.wasPressedThisFrame ?? false;
        bool attackPressed = Mouse.current?.leftButton.wasPressedThisFrame ?? false;
#else
        if (Input.GetKey(KeyCode.A)) moveInput -= 1f;
        if (Input.GetKey(KeyCode.D)) moveInput += 1f;
        bool jumpPressed = Input.GetKeyDown(KeyCode.Space);
        bool attackPressed = Input.GetMouseButtonDown(0);
#endif

        if (moveInput != 0f)
        {
            facingDirection = moveInput > 0f ? 1 : -1;
            if (sprite != null)
            {
                sprite.flipX = initialFlipX ^ (facingDirection < 0);
            }
        }

        if (attackPressed && attack != null)
        {
            attack.TryAttack(facingDirection);
        }

        // Spaceを押したら、着地まで短時間だけ入力を覚えておく。
        if (jumpPressed)
        {
            jumpBufferRemaining = Mathf.Max(jumpBufferTime, Time.fixedDeltaTime);
        }
    }

    void FixedUpdate()
    {
#if UNITY_6000_0_OR_NEWER
        Vector2 velocity = body.linearVelocity;
#else
        Vector2 velocity = body.velocity;
#endif

        velocity.x = characterCollision.LimitHorizontalSpeed(moveInput * moveSpeed);

        bool grounded = velocity.y <= 0.1f && HasGroundBelow();
        if (grounded)
        {
            coyoteRemaining = coyoteTime;
        }

        if (jumpBufferRemaining > 0f && (grounded || coyoteRemaining > 0f))
        {
            velocity.y = jumpSpeed;
            jumpBufferRemaining = 0f;
            coyoteRemaining = 0f;
        }
        else
        {
            jumpBufferRemaining = Mathf.Max(0f, jumpBufferRemaining - Time.fixedDeltaTime);
            if (!grounded)
            {
                coyoteRemaining = Mathf.Max(0f, coyoteRemaining - Time.fixedDeltaTime);
            }
        }

#if UNITY_6000_0_OR_NEWER
        body.linearVelocity = velocity;
#else
        body.velocity = velocity;
#endif
    }

    private bool HasGroundBelow()
    {
        return body.IsTouching(groundFilter) ||
            body.Cast(Vector2.down, groundFilter, groundHits, GroundProbeDistance) > 0;
    }
}
