using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Free-fall demo. Places the balls at the chosen height ABOVE THE FLOOR and lets
/// gravity do the rest. Balls are stacked with a small gap and sideways offset so the
/// upper ball lands on the lower one as it bounces, giving the ball-to-ball collision.
///
/// Attach to: an empty GameObject called "BallSpawner".
/// Drag your floor (Plane) into "Floor". The height is measured from the floor's
/// surface to the BOTTOM of the ball, so a 5 m drop really falls 5 m.
/// </summary>
public class BallSpawner : MonoBehaviour
{
    [Header("Balls in the scene (drag the ball Rigidbodies here)")]
    public List<Rigidbody> balls = new List<Rigidbody>();

    [Header("Drop settings")]
    [Tooltip("The floor the balls land on. Height is measured from its top surface.")]
    public Collider floor;

    [Tooltip("X/Z position of the drop. Its Y is ignored, the height slider decides that.")]
    public Transform dropPoint;

    [Tooltip("Drop height in metres above the floor surface.")]
    public float dropHeight = 5f;

    [Tooltip("Each next ball starts this much higher than the previous one.")]
    public float stackGap = 1.0f;

    [Tooltip("Small sideways shift per ball so they hit off-centre and scatter.")]
    public float sideOffset = 0.15f;

    [Header("Optional")]
    [Tooltip("A marker object that moves to show the current drop height.")]
    public Transform heightMarker;

    private Vector3[] startPositions;
    private Quaternion[] startRotations;

    /// <summary>World Y of the floor's top surface (0 if no floor is assigned).</summary>
    public float FloorY => floor != null ? floor.bounds.max.y : 0f;

    void Awake()
    {
        startPositions = new Vector3[balls.Count];
        startRotations = new Quaternion[balls.Count];
        for (int i = 0; i < balls.Count; i++)
        {
            if (balls[i] == null) continue;
            startPositions[i] = balls[i].position;
            startRotations[i] = balls[i].rotation;
        }
        UpdateMarker();
    }

    /// <summary>Hooked to the height slider.</summary>
    public void SetHeight(float height)
    {
        dropHeight = height;
        UpdateMarker();
    }

    /// <summary>Hooked to the Drop button.</summary>
    public void Drop()
    {
        Vector3 basePos = dropPoint != null ? dropPoint.position : transform.position;
        float floorY = FloorY;

        for (int i = 0; i < balls.Count; i++)
        {
            if (balls[i] == null) continue;

            // Lift by the ball's radius so the BOTTOM of the ball is at dropHeight.
            float radius = BallRadius(balls[i]);

            Vector3 pos = new Vector3(
                basePos.x + sideOffset * i,
                floorY + dropHeight + radius + stackGap * i,
                basePos.z);

            // Starts from rest, so this is pure free fall: v = g * t, h = 1/2 * g * t^2
            balls[i].Teleport(pos, Quaternion.identity);
        }
    }

    /// <summary>Puts every ball back where it was when the scene started.</summary>
    public void ResetBalls()
    {
        for (int i = 0; i < balls.Count; i++)
        {
            if (balls[i] == null) continue;
            balls[i].Teleport(startPositions[i], startRotations[i]);
        }
    }

    /// <summary>Expected impact speed for a drop from the current height: v = sqrt(2gh).</summary>
    public float ExpectedImpactSpeed()
    {
        return Mathf.Sqrt(2f * Mathf.Abs(Physics.gravity.y) * Mathf.Max(0f, dropHeight));
    }

    private float BallRadius(Rigidbody rb)
    {
        Collider col = rb.GetComponent<Collider>();
        return col != null ? col.bounds.extents.y : 0f;
    }

    private void UpdateMarker()
    {
        if (heightMarker == null) return;
        Vector3 basePos = dropPoint != null ? dropPoint.position : transform.position;
        heightMarker.position = new Vector3(basePos.x, FloorY + dropHeight, basePos.z);
    }
}
