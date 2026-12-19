using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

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

    [SerializeField] private bool showQInputDebug = true;

    private const float GroundProbeDistance = 0.03f;
    private const float RunningSpeedThreshold = 0.05f;
    private static readonly int IsRunningParameter = Animator.StringToHash("IsRunning");
    private static readonly int RunningState = Animator.StringToHash("PlayerRun");
    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[1];
    private ContactFilter2D groundFilter;

    private Rigidbody2D body;
    private CharacterCollision2D characterCollision;
    private PlayerAttack attack;
    private PlayerOil oil;
    private Animator animator;
    private SpriteRenderer sprite;
    private Sprite jumpSprite;
    private Sprite landingSprite;
    private bool isRunning;
    private Sprite idleSprite;
    private bool initialFlipX;
    private int facingDirection = 1;
    private float moveInput;
    private float jumpBufferRemaining;
    private int qPressCount;

    private float coyoteRemaining;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.constraints |= RigidbodyConstraints2D.FreezeRotation;
        characterCollision = new CharacterCollision2D(body, isPlayer: true);
        attack = GetComponent<PlayerAttack>();
        oil = GetComponent<PlayerOil>();
        animator = GetComponent<Animator>();
        sprite = GetComponentInChildren<SpriteRenderer>();
        idleSprite = sprite != null ? sprite.sprite : null;
        initialFlipX = sprite != null && sprite.flipX;
#if UNITY_EDITOR
        FillRunFramesFromClip();
#endif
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
        bool oilPressed = keyboard?.qKey.wasPressedThisFrame ?? false;
        bool strainerPressed = keyboard?.fKey.wasPressedThisFrame ?? false;
        bool attackPressed = Mouse.current?.leftButton.wasPressedThisFrame ?? false;
#else
        if (Input.GetKey(KeyCode.A)) moveInput -= 1f;
        if (Input.GetKey(KeyCode.D)) moveInput += 1f;
        bool jumpPressed = Input.GetKeyDown(KeyCode.Space);
        bool oilPressed = Input.GetKeyDown(KeyCode.Q);
        bool strainerPressed = Input.GetKeyDown(KeyCode.F);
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

        if (oilPressed)
        {
            qPressCount++;
            if (oil != null)
            {
                oil.TrySpread(facingDirection, groundLayer);
            }
        }

        if (strainerPressed)
        {
            StrainerTrap.TryPlaceNearest(transform.position, GetComponent<PlayerProgression>());
        }

        // Spaceを押したら、着地まで短時間だけ入力を覚えておく。
        if (jumpPressed)
        {
            jumpBufferRemaining = Mathf.Max(jumpBufferTime, Time.fixedDeltaTime);
        }
    }

    private void OnGUI()
    {
        if (showQInputDebug)
        {
            GUI.Box(new Rect(12f, 12f, 176f, 28f), $"Q key presses: {qPressCount}");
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
            if (!grounded)
            {
                coyoteRemaining = Mathf.Max(0f, coyoteRemaining - Time.fixedDeltaTime);
            }
        }

        bool landed = grounded && velocity.y <= 0.1f;
        bool running = landed && Mathf.Abs(velocity.x) > RunningSpeedThreshold;
        if (landed)
        {
            FinishJump(running);
        }

        UpdateAnimationState(running);

#if UNITY_6000_0_OR_NEWER
        body.linearVelocity = velocity;
#else
        body.velocity = velocity;
#endif
    }

    private void LateUpdate()
    {
        if (sprite == null)
        {
            return;
        }

        if (jumpSprite != null)
        {
            // Apply the takeoff pose after the Animator evaluates the frame.
            sprite.sprite = jumpSprite;
            return;
        }

        if (landingSprite == null)
        {
            return;
        }

        if (!isRunning || moveInput == 0f || !HasAnimator)
        {
            ResetSpriteOverride();
            return;
        }

        if (animator.GetCurrentAnimatorStateInfo(0).shortNameHash == RunningState &&
            !animator.IsInTransition(0) && sprite.sprite != null && sprite.sprite != idleSprite)
        {
            landingSprite = null;
            return;
        }

        // Cover the Animator's last idle frame until the run clip starts drawing.
        sprite.sprite = landingSprite;
    }

    private void OnDisable()
    {
        ResetSpriteOverride();
        UpdateAnimationState(false);
    }

    private void SelectJumpSprite()
    {
        if (sprite == null)
        {
            return;
        }

        Sprite takeoffFrame = sprite.sprite;
        landingSprite = null;
        jumpSprite = takeoffFrame;
        if (runFrames.Length >= 4)
        {
            bool useFrameThree = takeoffFrame != null &&
                (takeoffFrame == runFrames[2] || takeoffFrame == runFrames[3]);
            Sprite selected = runFrames[useFrameThree ? 3 : 1];
            if (selected != null)
            {
                jumpSprite = selected;
            }
        }
    }

    private void FinishJump(bool running)
    {
        if (jumpSprite == null)
        {
            return;
        }

        if (!running || !HasAnimator)
        {
            ResetSpriteOverride();
            return;
        }

        landingSprite = runFrames.Length > 0 && runFrames[0] != null ? runFrames[0] : jumpSprite;
        jumpSprite = null;
    }

    private void ResetSpriteOverride()
    {
        if (sprite != null && (jumpSprite != null || landingSprite != null))
        {
            sprite.sprite = idleSprite;
        }

        jumpSprite = null;
        landingSprite = null;
    }

    private bool HasAnimator =>
        animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null;

    private void UpdateAnimationState(bool running)
    {
        isRunning = running;
        if (HasAnimator)
        {
            animator.SetBool(IsRunningParameter, running);
        }
    }

#if UNITY_EDITOR
    private void FillRunFramesFromClip()
    {
        if (sprite == null || animator == null || animator.runtimeAnimatorController == null ||
            (runFrames.Length >= 4 && runFrames[0] != null && runFrames[1] != null &&
             runFrames[2] != null && runFrames[3] != null))
        {
            return;
        }

        string spritePath = AnimationUtility.CalculateTransformPath(sprite.transform, animator.transform);
        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip == null || clip.name != "PlayerRun")
            {
                continue;
            }

            foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            {
                if (binding.path != spritePath || binding.type != typeof(SpriteRenderer) ||
                    binding.propertyName != "m_Sprite")
                {
                    continue;
                }

                ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                if (keys == null || keys.Length < 4)
                {
                    continue;
                }

                if (runFrames.Length < 4)
                {
                    System.Array.Resize(ref runFrames, 4);
                }

                for (int i = 0; i < 4; i++)
                {
                    if (runFrames[i] == null)
                    {
                        runFrames[i] = keys[i].value as Sprite;
                    }
                }

                return;
            }
        }
    }
#endif

    private bool HasGroundBelow()
    {
        return body.IsTouching(groundFilter) ||
            body.Cast(Vector2.down, groundFilter, groundHits, GroundProbeDistance) > 0;
    }
}