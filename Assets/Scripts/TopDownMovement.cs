using UnityEngine;

/// <summary>
/// Top-down physics-based movement with steering, throttle, and a Space-to-boost mechanic.
/// Attach to a GameObject with a Rigidbody. Movement happens on the XZ plane.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class TopDownMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 10f;
    [Tooltip("Reversing (S) is slower than driving forward, like a real car.")]
    [SerializeField] private float reverseSpeedMultiplier = 0.6f;
    [SerializeField] private float turnSpeed = 180f; // degrees per second

    [Header("Traction")]
    [Tooltip("How quickly velocity snaps to face direction. Higher = grippier, tighter turns.")]
    [SerializeField] private float normalTraction = 12f;

    [Header("Boost")]
    [Tooltip("Multiplier applied to forward speed when the player presses Space.")]
    [SerializeField] private float boostMultiplier = 1.8f;
    [Tooltip("How long the Space boost lasts, in seconds.")]
    [SerializeField] private float boostDuration = 0.5f;

    private Rigidbody rb;
    private float throttleInput;
    private float steerInput;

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
        throttleInput = Input.GetAxisRaw("Vertical");
        steerInput = Input.GetAxisRaw("Horizontal");

        if (Input.GetKeyDown(KeyCode.Space))
        {
            ApplySpeedBoost(boostMultiplier, boostDuration);
        }
    }

    private void FixedUpdate()
    {
        Steer();
        Drive();
    }

    private void Steer()
    {
        // Steering always turns the car like a normal top-down racer.
        float turnAmount = steerInput * turnSpeed * Time.fixedDeltaTime;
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
        // Forward/back thrust along the car's facing direction only - no more A/D strafe.
        // The car always points where it's heading (or, mid-drift, where it *was* heading).
        float speedMult = throttleInput >= 0f ? 1f : reverseSpeedMultiplier;
        float speed = moveSpeed * speedMult * activeBoostMultiplier;

        Vector3 targetVelocity = transform.forward * throttleInput * speed;
        targetVelocity.y = rb.velocity.y; // stays 0, Y position is frozen anyway

        rb.velocity = Vector3.Lerp(rb.velocity, targetVelocity, normalTraction * Time.fixedDeltaTime);
    }
}