using UnityEngine;

/// <summary>
/// Projectile-motion demo. Fires a ball from the barrel tip at a chosen angle and speed.
/// Initial velocity: vx = v*cos(theta), vy = v*sin(theta). After that only gravity acts.
///
/// Attach to: the cannon/launcher root object.
/// Setup:
///  - launchPoint: an empty child at the barrel tip, OUTSIDE the cannon's collider,
///    with its blue Z arrow pointing in the horizontal direction you want to fire.
///  - barrel (optional): the barrel mesh pivot, so it visibly tilts with the angle.
/// </summary>
public class Launcher : MonoBehaviour
{
    [Header("References")]
    public Rigidbody projectile;
    public Transform launchPoint;
    public Transform barrel;

    [Header("Launch settings")]
    [Range(0f, 85f)] public float angle = 45f;   // degrees above horizontal
    [Range(1f, 30f)] public float speed = 10f;   // m/s

    [Tooltip("Barrel's local rotation when angle = 0. Usually leave at zero.")]
    public Vector3 barrelBaseEuler = Vector3.zero;

    void Start()
    {
        UpdateBarrel();
    }

    /// <summary>Hooked to the angle slider.</summary>
    public void SetAngle(float newAngle)
    {
        angle = newAngle;
        UpdateBarrel();
    }

    /// <summary>Hooked to the speed slider (optional).</summary>
    public void SetSpeed(float newSpeed)
    {
        speed = newSpeed;
    }

    /// <summary>Hooked to the Launch button.</summary>
    public void Launch()
    {
        if (projectile == null || launchPoint == null)
        {
            Debug.LogWarning("Launcher: assign projectile and launchPoint in the Inspector.");
            return;
        }

        projectile.Teleport(launchPoint.position, Quaternion.identity);
        projectile.SetVelocity(GetLaunchVelocity());
    }

    /// <summary>Velocity vector for the current angle and speed.</summary>
    public Vector3 GetLaunchVelocity()
    {
        Vector3 flat = launchPoint.forward;
        flat.y = 0f;
        if (flat.sqrMagnitude < 0.0001f) flat = Vector3.forward;
        flat.Normalize();

        float rad = angle * Mathf.Deg2Rad;
        Vector3 dir = flat * Mathf.Cos(rad) + Vector3.up * Mathf.Sin(rad);
        float forceMultiplier = 10f;
        return dir * speed * forceMultiplier;
    }

    /// <summary>Theoretical range on level ground: R = v^2 * sin(2*theta) / g.</summary>
    public float PredictedRange()
    {
        float g = Mathf.Abs(Physics.gravity.y);
        return speed * speed * Mathf.Sin(2f * angle * Mathf.Deg2Rad) / g;
    }

    /// <summary>Theoretical max height above the launch point: H = (v*sin(theta))^2 / 2g.</summary>
    public float PredictedMaxHeight()
    {
        float g = Mathf.Abs(Physics.gravity.y);
        float vy = speed * Mathf.Sin(angle * Mathf.Deg2Rad);
        return vy * vy / (2f * g);
    }

    private void UpdateBarrel()
    {
        if (barrel == null) return;
        // Tilts the barrel up around its local X axis.
        barrel.localRotation = Quaternion.Euler(barrelBaseEuler) * Quaternion.Euler(-angle, 0f, 0f);
    }

    // Draws the launch direction in the Scene view.
    void OnDrawGizmosSelected()
    {
        if (launchPoint == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(launchPoint.position, GetLaunchVelocity().normalized * 2f);
    }
}
