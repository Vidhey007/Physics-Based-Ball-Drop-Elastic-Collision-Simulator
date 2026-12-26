using UnityEngine;

/// <summary>
/// Plays a particle burst exactly at the contact point whenever this object hits something
/// hard enough. Uses dust for floor/wall/ramp hits and sparks for ball-to-ball hits.
///
/// Attach to: every ball (and the small boxes if you want).
/// Particle prefab tips:
///  - Looping OFF, Play On Awake ON, Duration ~0.5 s
///  - Emission: one Burst of ~20 particles at time 0
///  - Shape: Cone (angle ~60). The cone sprays along its +Z, which this script points
///    along the surface normal, so the dust puffs away from the surface.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class ImpactEffect : MonoBehaviour
{
    [Header("Effects")]
    public ParticleSystem dustPrefab;
    [Tooltip("Optional. Used for ball-to-ball hits. Falls back to dust if empty.")]
    public ParticleSystem sparkPrefab;

    [Header("Filtering")]
    [Tooltip("Ignore tiny hits, otherwise rolling balls spawn effects constantly.")]
    public float minImpactSpeed = 0.5f;
    [Tooltip("Minimum seconds between two effects from this ball.")]
    public float cooldown = 0.05f;

    [Header("Size")]
    [Tooltip("Harder hits make bigger bursts.")]
    public bool scaleWithImpact = true;
    public float referenceSpeed = 5f;

    /// <summary>Speed of the last registered impact, handy for a UI readout.</summary>
    public float LastImpactSpeed { get; private set; }

    private float lastEffectTime = -999f;

    void OnCollisionEnter(Collision collision)
    {
        float impactSpeed = collision.relativeVelocity.magnitude;
        if (impactSpeed < minImpactSpeed) return;
        if (Time.time - lastEffectTime < cooldown) return;

        // When two balls hit, BOTH get OnCollisionEnter. Let only one of them spawn the effect.
        ImpactEffect other = collision.gameObject.GetComponent<ImpactEffect>();
        if (other != null && other.GetInstanceID() < GetInstanceID()) return;

        lastEffectTime = Time.time;
        LastImpactSpeed = impactSpeed;

        ContactPoint contact = collision.GetContact(0);
        bool hitAnotherBody = collision.rigidbody != null;

        ParticleSystem prefab = (hitAnotherBody && sparkPrefab != null) ? sparkPrefab : dustPrefab;
        if (prefab == null) return;

        SpawnEffect(prefab, contact.point, contact.normal, impactSpeed);
    }

    private void SpawnEffect(ParticleSystem prefab, Vector3 point, Vector3 normal, float impactSpeed)
    {
        // Lift slightly off the surface so particles don't spawn inside the floor.
        Vector3 pos = point + normal * 0.02f;
        Quaternion rot = Quaternion.LookRotation(normal);

        ParticleSystem ps = Instantiate(prefab, pos, rot);

        if (scaleWithImpact)
        {
            float factor = Mathf.Clamp(impactSpeed / referenceSpeed, 0.4f, 2f);
            var main = ps.main;
            main.startSizeMultiplier *= factor;
            main.startSpeedMultiplier *= factor;
        }

        ps.Play();

        // Clean up after the effect is done.
        var m = ps.main;
        Destroy(ps.gameObject, m.duration + m.startLifetime.constantMax + 0.1f);
    }
}
