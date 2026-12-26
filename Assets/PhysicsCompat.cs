using UnityEngine;

/// <summary>
/// Small helper so the other scripts work in both Unity 2022 (rb.velocity)
/// and Unity 6 (rb.linearVelocity). Just keep this file in your Scripts folder.
/// </summary>
public static class PhysicsCompat
{
    public static Vector3 GetVelocity(this Rigidbody rb)
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    public static void SetVelocity(this Rigidbody rb, Vector3 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    /// <summary>Kills all linear and angular motion.</summary>
    public static void StopCompletely(this Rigidbody rb)
    {
        rb.SetVelocity(Vector3.zero);
        rb.angularVelocity = Vector3.zero;
    }

    /// <summary>Teleports a rigidbody cleanly and clears its trail if it has one.</summary>
    public static void Teleport(this Rigidbody rb, Vector3 position, Quaternion rotation)
    {
        rb.StopCompletely();
        rb.position = position;
        rb.rotation = rotation;
        rb.transform.SetPositionAndRotation(position, rotation);
        rb.WakeUp();

        TrailRenderer trail = rb.GetComponentInChildren<TrailRenderer>();
        if (trail != null) trail.Clear();
    }
}
