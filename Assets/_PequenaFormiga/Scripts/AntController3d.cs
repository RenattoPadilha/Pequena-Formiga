using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public partial class AntController3d : MonoBehaviour
{
    private PlayerController controls;
    private CapsuleCollider capsule;

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float runSpeed = 6f;
    [SerializeField] private float acceleration = 12f;
    [SerializeField] private float deceleration = 16f;

    
    [Header("Input")]
    private Vector2 moveInput;
    private bool requireInputRelease;

    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Transform visual;

    [Header("Collider Offset")]
    [SerializeField] private float groundColliderOffset = 0.1f;
    [SerializeField] private float climbingColliderOffset = 0.1f;
    [SerializeField] private float climbingDepthOffset = 0f;

    private Vector3 capsuleInitialCenter;

    private Rigidbody rb;
    private Vector3 currentHorizontalVelocity;
    private Vector3 inputDirection;
    private AntStamina stamina;
    private Animator animator;

    [Header("Collection")]
    [SerializeField, Min(0.1f)]
    private float collectionRadius = 1.5f;

    [SerializeField]
    private LayerMask collectibleLayer;

    [Header("Damage Audio")]
    [SerializeField] private AudioClip fallDamageClip;

    private AntInventory inventory;

    public bool IsRunning { get; private set; }

    private void Awake()
    {

        rb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
        capsuleInitialCenter = capsule.center;
        stamina = GetComponent<AntStamina>();
        inventory = GetComponent<AntInventory>();

        animator = visual != null
            ? visual.GetComponentInParent<Animator>()
            : null;

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints |= RigidbodyConstraints.FreezeRotationX;
        rb.constraints |= RigidbodyConstraints.FreezeRotationZ;

        controls = new PlayerController();

        InitializeClimbingAudio();
    }

    private void OnInteract(
        UnityEngine.InputSystem.InputAction.CallbackContext context)
    {
        TryFindNearestCollectible();
    }

    private void OnEnable()
    {
        if (controls == null)
            return;

        controls.Map.Interact.performed += OnInteract;
        controls.Map.Enable();
    }

    private void OnDisable()
    {
        if (controls != null)
        {
            controls.Map.Interact.performed -= OnInteract;
            controls.Map.Disable();
        }

    }

    private void OnDestroy()
    {
        if (controls != null)
        {
            controls.Map.Interact.performed -= OnInteract;
            controls.Map.Disable();
            controls.Dispose();
            controls = null;
        }
    }


    private void Update()
    {
        ReadInput();

        UpdateAnimationParameters();

        UpdateFootsteps();

        if (visual != null)
        {
            Debug.DrawRay(
                transform.position,
                visual.forward * 2f,
                Color.blue
            );
        }

        if (Keyboard.current != null &&
            Keyboard.current.qKey.wasPressedThisFrame)
        {
            if (isClimbing)
            {
                if (!TryTransitionToTop())
                {
                    TryTransitionToGround();
                }
            }
            else
            {
                TryStartClimbing();
            }
        }

        UpdateClimbingAudio();
    }

    private void ReadInput()
    {
        if (Keyboard.current == null)
        {
            moveInput = Vector2.zero;
            inputDirection = Vector3.zero;
            IsRunning = false;
            return;
        }

        float x = 0f;
        float z = 0f;

        if (Keyboard.current.aKey.isPressed) x -= 1f;
        if (Keyboard.current.dKey.isPressed) x += 1f;
        if (Keyboard.current.sKey.isPressed) z -= 1f;
        if (Keyboard.current.wKey.isPressed) z += 1f;

        moveInput = new Vector2(x, z).normalized;

        Vector3 forward = cameraTransform != null
            ? cameraTransform.forward
            : Vector3.forward;

        Vector3 right = cameraTransform != null
            ? cameraTransform.right
            : Vector3.right;

        // Remove the vertical component of the camera directions.
        forward.y = 0f;
        right.y = 0f;

        forward.Normalize();
        right.Normalize();

        inputDirection = (right * x + forward * z).normalized;

        bool hasInput = inputDirection.sqrMagnitude > 0.01f;
        bool shiftHeld =
            Keyboard.current.leftShiftKey.isPressed ||
            Keyboard.current.rightShiftKey.isPressed;

        if (requireInputRelease)
        {
            moveInput = Vector2.zero;
            inputDirection = Vector3.zero;
            IsRunning = false;

            if (x == 0f && z == 0f)
                requireInputRelease = false;

            return;
        }

        IsRunning = hasInput && shiftHeld && stamina.CanRun;
    }

    private void FixedUpdate()
    {
        bool wasGrounded = IsGrounded;

        UpdateColliderOffset();
        UpdateGroundedState();

        UpdateFallDetection(wasGrounded);

        bool shiftHeld =
            Keyboard.current.leftShiftKey.isPressed ||
            Keyboard.current.rightShiftKey.isPressed;

        //float targetSpeed = IsRunning ? runSpeed : walkSpeed;

        if (isClimbing)
        {
            Climb();
            UpdateColliderOffset();
            return;
        }

        // Consome fôlego durante a corrida.
        if (IsRunning)
        {
            stamina.ConsumeRun(Time.fixedDeltaTime);

            // Se o fôlego acabar, interrompe a corrida.
            if (stamina.IsDepleted)
            {
                IsRunning = false;
            }
        }
        // Recupera fôlego somente no chão e sem correr.
        else if (
            IsGrounded &&
            (!shiftHeld || moveInput.sqrMagnitude < 0.001f)
        )
        {
            stamina.Recover(Time.fixedDeltaTime);
        }

        float targetSpeed = IsRunning ? runSpeed : walkSpeed;

        Vector3 targetVelocity = inputDirection * targetSpeed;

        bool hasInput = inputDirection.sqrMagnitude > 0.01f;

        float rate = hasInput ? acceleration : deceleration;

        currentHorizontalVelocity = Vector3.MoveTowards(
            currentHorizontalVelocity,
            targetVelocity,
            rate * Time.fixedDeltaTime
        );

        // Elimina a velocidade residual quando o personagem para.
        if (!hasInput && currentHorizontalVelocity.magnitude < 0.05f)
        {
            currentHorizontalVelocity = Vector3.zero;
        }

        // Atualiza a velocidade horizontal sem alterar a gravidade.
        Vector3 velocity = rb.linearVelocity;
        velocity.x = currentHorizontalVelocity.x;
        velocity.z = currentHorizontalVelocity.z;
        rb.linearVelocity = velocity;

        // Só gira enquanto houver comando de movimento.
        if (hasInput && visual != null)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(inputDirection, Vector3.up);

            visual.rotation = targetRotation;
        }
    }

    private void UpdateAnimationParameters()
    {
        if (animator == null)
            return;

        float speed;

        if (isClimbing)
        {
            speed = isClimbingMoving ? climbSpeed : 0f;
        }
        else
        {
            Vector3 horizontalVelocity = new Vector3(
                rb.linearVelocity.x,
                0f,
                rb.linearVelocity.z
            );

            speed = horizontalVelocity.magnitude;
        }

        animator.SetFloat("Speed", speed);

        float animationSpeed = IsRunning && !isClimbing
            ? 1.6f
            : 1f;

        animator.SetFloat("AnimationSpeed", animationSpeed);
    }

    private void PlayHurtAnimation()
    {
        if (animator != null)
        {
            animator.SetTrigger("Hurt");
        }
    }

    private void UpdateColliderOffset()
    {
        Vector3 offset;

        if (isClimbing && visual != null)
        {
            offset =
                climbUp * climbingColliderOffset +
                climbNormal * climbingDepthOffset;
        }
        else
        {
            offset = Vector3.up * groundColliderOffset;
        }

        capsule.center = capsuleInitialCenter +
            transform.InverseTransformDirection(offset);
    }

}