using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
[RequireComponent(typeof(AudioSource))]
public class PlayerMovement : MonoBehaviour
{
    public enum ControlScheme { QD_ZW, Arrows }

    [Header("Key bindings")]
    [SerializeField] private ControlScheme controls = ControlScheme.QD_ZW;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float riseGravityMultiplier = 2.5f;
    [SerializeField] private float fallGravityMultiplier = 3.5f;
    [SerializeField] private float lowJumpGravityMultiplier = 5f;

    [Header("Ground detection")]
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private float groundCheckDistance = 0.1f;

    [Header("Audio")]
    [SerializeField] private AudioClip jumpSound;
    [SerializeField, Range(0f, 1f)] private float jumpVolume = 1f;
    [SerializeField] private AudioClip walkSound;
    [SerializeField, Range(0f, 1f)] private float walkVolume = 0.5f;
    [SerializeField] private float stepInterval = 0.35f;

    private Rigidbody rb;
    private CapsuleCollider col;
    private AudioSource audioSource;

    private float moveInput;
    private bool jumpRequested;
    private bool jumpHeld;
    private bool isGrounded;
    private float stepTimer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<CapsuleCollider>();
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;

        PhysicsMaterial noFriction = new PhysicsMaterial("NoFriction")
        {
            dynamicFriction = 0f,
            staticFriction = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum,
            bounceCombine = PhysicsMaterialCombine.Minimum
        };
        col.material = noFriction;

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        rb.constraints = RigidbodyConstraints.FreezePositionZ |
                         RigidbodyConstraints.FreezeRotation;

        if (groundMask.value == 0)
        {
            groundMask = LayerMask.GetMask("Ground");

            if (groundMask.value == 0)
                Debug.LogError("Le Layer 'Ground' n'existe pas ou n'est pas configuré !");
        }
    }

    private void Update()
    {
        moveInput = 0f;
        jumpHeld = false;

        Keyboard kb = Keyboard.current;
        if (kb == null)
            return;

        bool leftPressed, rightPressed, jumpPressed;

        if (controls == ControlScheme.Arrows)
        {
            leftPressed  = kb.leftArrowKey.isPressed;
            rightPressed = kb.rightArrowKey.isPressed;
            jumpPressed  = kb.upArrowKey.wasPressedThisFrame;
            jumpHeld     = kb.upArrowKey.isPressed;
        }
        else
        {
            KeyControl left  = kb.FindKeyOnCurrentKeyboardLayout("q");
            KeyControl right = kb.FindKeyOnCurrentKeyboardLayout("d");
            KeyControl jumpZ = kb.FindKeyOnCurrentKeyboardLayout("z");
            KeyControl jumpW = kb.FindKeyOnCurrentKeyboardLayout("w");

            leftPressed  = left != null && left.isPressed;
            rightPressed = right != null && right.isPressed;
            jumpPressed  = (jumpZ != null && jumpZ.wasPressedThisFrame) ||
                           (jumpW != null && jumpW.wasPressedThisFrame);
            jumpHeld     = (jumpZ != null && jumpZ.isPressed) ||
                           (jumpW != null && jumpW.isPressed);
        }

        if (rightPressed) moveInput += 1f;
        if (leftPressed)  moveInput -= 1f;

        if (jumpPressed)
            jumpRequested = true;

        HandleWalkSound();
    }

    private void HandleWalkSound()
    {
        if (isGrounded && Mathf.Abs(moveInput) > 0.1f)
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                if (walkSound != null)
                {
                    audioSource.pitch = Random.Range(0.92f, 1.08f);
                    audioSource.PlayOneShot(walkSound, walkVolume);
                }
                stepTimer = stepInterval;
            }
        }
        else
        {
            stepTimer = 0f;
        }
    }

    private void FixedUpdate()
    {
        CheckGround();

        Vector3 velocity = rb.linearVelocity;
        velocity.x = moveInput * moveSpeed;
        velocity.z = 0f;
        rb.linearVelocity = velocity;

        if (jumpRequested && isGrounded)
        {
            float g = Mathf.Abs(Physics.gravity.y) * riseGravityMultiplier;
            float jumpVelocity = Mathf.Sqrt(2f * g * jumpHeight);

            velocity = rb.linearVelocity;
            velocity.y = jumpVelocity;
            rb.linearVelocity = velocity;

            isGrounded = false;

            if (jumpSound != null)
            {
                audioSource.pitch = 1f;
                audioSource.PlayOneShot(jumpSound, jumpVolume);
            }
        }

        float multiplier = riseGravityMultiplier;

        if (rb.linearVelocity.y < 0f)
            multiplier = fallGravityMultiplier;
        else if (rb.linearVelocity.y > 0f && !jumpHeld)
            multiplier = lowJumpGravityMultiplier;

        rb.AddForce(Physics.gravity * (multiplier - 1f), ForceMode.Acceleration);

        jumpRequested = false;
    }

    private void CheckGround()
    {
        Bounds b = col.bounds;

        float radius = Mathf.Min(b.extents.x, b.extents.z) * 0.9f;
        Vector3 origin = b.center;
        float distance = b.extents.y - radius + groundCheckDistance;

        isGrounded = Physics.SphereCast(
            origin,
            radius,
            Vector3.down,
            out _,
            distance,
            groundMask,
            QueryTriggerInteraction.Ignore
        );
    }
}
