using UnityEngine;

/// <summary>
/// Top-down physics-based movement with steering, throttle, and a Space-to-drift mechanic.
/// Attach to a GameObject with a Rigidbody. Movement happens on the XZ plane.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class TopDownMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 10f;
    [SerializeField] private float turnSpeed = 180f; // degrees per second

    [Header("Traction")]
    [Tooltip("How quickly velocity snaps to face direction. Higher = grippier, tighter turns.")]
    [SerializeField] private float normalTraction = 12f;
    [Tooltip("Lower traction while drifting lets momentum carry you wide through the turn.")]
    [SerializeField] private float driftTraction = 2.5f;

    [Header("Drift Feel")]
    [Tooltip("Turn faster while drifting for a sharper, tighter slide.")]
    [SerializeField] private float driftTurnSpeedMultiplier = 1.6f;
    [Tooltip("Slight speed falloff while drifting. Set to 1 to disable.")]
    [SerializeField] private float driftSpeedMultiplier = 0.9f;

    private Rigidbody rb;
    private float moveInput;
    private float horizontalInput;

    public bool IsDrifting { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezePositionY
                        | RigidbodyConstraints.FreezeRotationX
                        | RigidbodyConstraints.FreezeRotationZ;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Update()
    {
        // Read input every frame; apply it in FixedUpdate for physics.
        moveInput = Input.GetAxisRaw("Vertical");
        horizontalInput = Input.GetAxisRaw("Horizontal");
        IsDrifting = Input.GetKey(KeyCode.Space);
    }

    private void FixedUpdate()
    {
        Steer();
        Drive();
    }

    private void Steer()
    {
        float speedMult = IsDrifting ? driftTurnSpeedMultiplier : 1f;
        float turnAmount = horizontalInput * turnSpeed * speedMult * Time.fixedDeltaTime;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, turnAmount, 0f));
    }

    private float activeBoostMultiplier = 1f;
    private Coroutine activeBoostCoroutine;

    /// <summary>
    /// Applies a speed multiplier for a set duration.
    /// If a boost is already active, it resets the duration and applies the new multiplier.
    /// </summary>
    public void ApplySpeedBoost(float multiplier, float duration)
    {
        if (activeBoostCoroutine != null)
        {
            StopCoroutine(activeBoostCoroutine);
        }
        activeBoostCoroutine = StartCoroutine(SpeedBoostCoroutine(multiplier, duration));
    }

    private System.Collections.IEnumerator SpeedBoostCoroutine(float multiplier, float duration)
    {
        activeBoostMultiplier = multiplier;
        Debug.Log($"Speed Boost active! Multiplier: {multiplier}x for {duration} seconds.");
        yield return new WaitForSeconds(duration);
        activeBoostMultiplier = 1f;
        Debug.Log("Speed Boost expired.");
        activeBoostCoroutine = null;
    }

    private void Drive()
    {
        // 1. Decompose current velocity into forward and sideways (lateral) components
        float forwardSpeed = Vector3.Dot(rb.velocity, transform.forward);
        float lateralSpeed = Vector3.Dot(rb.velocity, transform.right);

        // 2. Determine active traction
        float activeTraction = IsDrifting ? driftTraction : normalTraction;

        // 3. Apply friction to sideways movement (damping lateral velocity)
        // High traction dampens it instantly; low traction lets it slide
        float lateralDamp = Mathf.Clamp01(1f - activeTraction * Time.fixedDeltaTime);
        Vector3 newLateralVelocity = transform.right * lateralSpeed * lateralDamp;

        // 4. Calculate engine acceleration and dynamic deceleration rates
        float targetSpeed = moveSpeed * (IsDrifting ? driftSpeedMultiplier : 1f) * activeBoostMultiplier;
        
        // Select acceleration/deceleration rate based on input and drift status
        float activeAccelRate;
        if (moveInput != 0f)
        {
            activeAccelRate = 8f; // standard engine acceleration/braking
        }
        else
        {
            // Coasting rates: extremely low while drifting to preserve slide speed
            activeAccelRate = IsDrifting ? 0.3f : 1.5f;
        }

        // Gradually accelerate/decelerate forward speed toward targetSpeed based on input
        float newForwardSpeed = Mathf.MoveTowards(forwardSpeed, moveInput * targetSpeed, activeAccelRate * moveSpeed * Time.fixedDeltaTime);
        Vector3 newForwardVelocity = transform.forward * newForwardSpeed;

        // 5. Combine and apply back to rigidbody
        Vector3 newVelocity = newForwardVelocity + newLateralVelocity;
        newVelocity.y = rb.velocity.y; // keep frozen Y constraint
        rb.velocity = newVelocity;
    }
}