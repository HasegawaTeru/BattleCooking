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

    [SerializeField, Tooltip("The four PlayerRun sprites in order: 0, 1, 2, 3.")]
    private Sprite[] runFrames = new Sprite[4];

    private const float GroundProbeDistance = 0.03f;
    private const float RunningSpeedThreshold = 0.05f;
    private static readonly int IsRunningParameter = Animator.StringToHash("IsRunning");
    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[1];
    private ContactFilter2D groundFilter;

    private Rigidbody2D body;
    private CharacterCollision2D characterCollision;
    private PlayerAttack attack;
    private Animator animator;
    private SpriteRenderer sprite;
    private Sprite jumpSprite;
    private Sprite spriteBeforeJump;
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
        animator = GetComponent<Animator>();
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
            SelectJumpSprite();
            velocity.y = jumpSpeed;
            jumpBufferRemaining = 0f;
            coyoteRemaining = 0f;
        }
        else
        {
            jumpBufferRemaining = Mathf.Max(0f, jumpBufferRemaining - Time.fixedDeltaTime);
            if (grounded)
            {
                ClearJumpSprite();
            }
            else
            {
                coyoteRemaining = Mathf.Max(0f, coyoteRemaining - Time.fixedDeltaTime);
            }
        }

        UpdateRunningAnimation(grounded, velocity);

#if UNITY_6000_0_OR_NEWER
        body.linearVelocity = velocity;
#else
        body.velocity = velocity;
#endif
    }

    private void LateUpdate()
    {
        if (sprite != null && jumpSprite != null)
        {
            // The Animator has evaluated its ground animations for this frame.
            sprite.sprite = jumpSprite;
        }
    }

    private void OnDisable()
    {
        ClearJumpSprite();
    }

    private void SelectJumpSprite()
    {
        if (sprite == null || runFrames.Length < 4)
        {
            return;
        }

        Sprite takeoffFrame = sprite.sprite;
        bool useFrameThree = takeoffFrame != null &&
            (takeoffFrame == runFrames[2] || takeoffFrame == runFrames[3]);
        Sprite selectedPose = runFrames[useFrameThree ? 3 : 1];
        if (selectedPose != null)
        {
            if (jumpSprite == null)
            {
                spriteBeforeJump = takeoffFrame;
            }

            jumpSprite = selectedPose;
        }
    }

    private void ClearJumpSprite()
    {
        if (sprite != null && jumpSprite != null)
        {
            sprite.sprite = spriteBeforeJump;
        }

        jumpSprite = null;
        spriteBeforeJump = null;
    }

    private void UpdateRunningAnimation(bool grounded, Vector2 velocity)
    {
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            bool isRunning = grounded && velocity.y <= 0.1f && Mathf.Abs(velocity.x) > RunningSpeedThreshold;
            animator.SetBool(IsRunningParameter, isRunning);
        }
    }

    private bool HasGroundBelow()
    {
        return body.IsTouching(groundFilter) ||
            body.Cast(Vector2.down, groundFilter, groundHits, GroundProbeDistance) > 0;
    }
}
