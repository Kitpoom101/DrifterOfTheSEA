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
        float turnAmount = IsDrifting ? horizontalInput * turnSpeed * speedMult * Time.fixedDeltaTime : 0;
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
        float speed = moveSpeed * (IsDrifting ? driftSpeedMultiplier : 1f) * activeBoostMultiplier;
        // W/S always thrusts along facing direction.
        Vector3 forwardMove = transform.forward * moveInput;

        // A/D strafes sideways (no rotation) while NOT drifting. While drifting,
        // A/D is consumed by Steer() to turn the character instead, so no strafe here.
        Vector3 strafeMove = IsDrifting ? Vector3.zero : transform.right * horizontalInput;

        // ClampMagnitude (rather than normalize) keeps partial input strength
        // if you ever switch to analog input, while still preventing diagonal
        // movement from being faster than straight movement.
        Vector3 targetVelocity = Vector3.ClampMagnitude(forwardMove + strafeMove, 1f) * speed;
        targetVelocity.y = rb.velocity.y; // stays 0, Y position is frozen anyway

        // This lerp is the whole trick: low traction means actual velocity
        // lags behind the rotating forward vector, so the character slides
        // in a wide arc instead of snapping to face the new direction.
        float traction = IsDrifting ? driftTraction : normalTraction;
        rb.velocity = Vector3.Lerp(rb.velocity, targetVelocity, traction * Time.fixedDeltaTime);
    }
}