using UnityEngine;

/// <summary>
/// Smooth top-down / angled top-down camera that follows a target.
/// Attach to the Main Camera and assign the player as Target.
/// </summary>
public class TopDownCameraController : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Offset")]
    [Tooltip("Offset from target in world space. (0, 15, -8) = angled chase view. (0, 15, 0) = straight overhead (see note in LateUpdate about that case).")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 12f, -8f);

    [Header("Follow Smoothing")]
    [SerializeField] private float followSmoothTime = 0.15f;

    [Header("Rotation")]
    [Tooltip("If true, the offset rotates to stay behind the target's facing direction (chase-cam, good for a drift/racer). If false, the offset stays fixed in world space (classic top-down, like old GTA).")]
    [SerializeField] private bool followTargetRotation = false;
    [SerializeField] private float rotationSmoothTime = 0.2f;

    private Vector3 velocity;
    private float currentYaw;
    private float yawVelocity;

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 rotatedOffset = offset;
        if (followTargetRotation)
        {
            currentYaw = Mathf.SmoothDampAngle(currentYaw, target.eulerAngles.y, ref yawVelocity, rotationSmoothTime);
            rotatedOffset = Quaternion.Euler(0f, currentYaw, 0f) * offset;
        }

        Vector3 cameraPosition = target.position + rotatedOffset;
        Vector3 cameraDamp = Vector3.SmoothDamp(transform.position, cameraPosition, ref velocity, followSmoothTime);
        transform.position = new Vector3(cameraPosition.x, cameraPosition.y, cameraDamp.z);

        // Note: LookAt breaks down if the camera ends up EXACTLY straight above
        // the target (offset.x == 0 && offset.z == 0), since the look direction
        // becomes parallel to world up and rotation gets unstable. Keep a small
        // z offset (even -0.01f) to avoid it, or replace the line below with a
        // fixed transform.rotation = Quaternion.Euler(90f, 0f, 0f) for a true
        // straight-down camera.
        transform.LookAt(target.position);
    }
}