using UnityEngine;

public class TwoBoneIK2D : MonoBehaviour
{
    [Header("IK Joints")]
    [SerializeField] private Transform shoulder;
    [SerializeField] private Transform elbow;
    [SerializeField] private Transform endEffector;

    [Header("Settings")]
    [SerializeField] private bool bendClockwise = true;

    private float upperArmLength;
    private float lowerArmLength;

    private bool initialized;

    public bool IsConfigured => Initialize();

    public Vector2 RootPosition =>
        shoulder != null ? shoulder.position : transform.position;

    private void Awake()
    {
        Initialize();
    }

    private bool Initialize()
    {
        if (initialized)
            return true;

        if (shoulder == null ||
            elbow == null ||
            endEffector == null)
        {
            return false;
        }

        // Measure the actual distance between the joints.
        upperArmLength = Vector2.Distance(
            shoulder.position,
            elbow.position
        );

        lowerArmLength = Vector2.Distance(
            elbow.position,
            endEffector.position
        );

        initialized =
            upperArmLength > 0.001f &&
            lowerArmLength > 0.001f;

        return initialized;
    }

    public float GetTotalLength()
    {
        if (!Initialize())
            return 0f;

        return upperArmLength + lowerArmLength;
    }

    public void Solve(Vector2 targetPosition)
    {
        if (!Initialize())
            return;

        Vector2 direction =
            targetPosition - RootPosition;

        if (direction.sqrMagnitude < 0.000001f)
        {
            direction = shoulder.right;
        }

        float a = upperArmLength;
        float b = lowerArmLength;

        // Prevent the arm from reaching outside
        // its physically possible range.
        float minimumReach = Mathf.Abs(a - b);
        float maximumReach = a + b;

        float distance = Mathf.Clamp(
            Vector2.Distance(targetPosition, RootPosition),
            minimumReach + 0.0001f,
            maximumReach - 0.0001f
        );

        // Law of cosines: calculate elbow rotation.
        float cosElbow =
            (distance * distance - a * a - b * b)
            / (2f * a * b);

        cosElbow = Mathf.Clamp(
            cosElbow,
            -1f,
            1f
        );

        float elbowAngle = Mathf.Acos(cosElbow);

        if (bendClockwise)
        {
            elbowAngle = -elbowAngle;
        }

        // Find the direction from shoulder to target.
        float targetAngle = Mathf.Atan2(
            direction.y,
            direction.x
        );

        // Calculate the shoulder angle needed to
        // compensate for the elbow's bend.
        float shoulderAngle =
            targetAngle -
            Mathf.Atan2(
                b * Mathf.Sin(elbowAngle),
                a + b * Mathf.Cos(elbowAngle)
            );

        // Apply calculated world-space rotations.
        shoulder.rotation = Quaternion.Euler(
            0f,
            0f,
            shoulderAngle * Mathf.Rad2Deg
        );

        elbow.rotation = Quaternion.Euler(
            0f,
            0f,
            (shoulderAngle + elbowAngle)
            * Mathf.Rad2Deg
        );
    }

    private void OnDrawGizmosSelected()
    {
        if (shoulder == null ||
            elbow == null ||
            endEffector == null)
        {
            return;
        }

        Gizmos.color = Color.yellow;

        Gizmos.DrawLine(
            shoulder.position,
            elbow.position
        );

        Gizmos.DrawLine(
            elbow.position,
            endEffector.position
        );

        Gizmos.DrawWireSphere(
            shoulder.position,
            0.04f
        );

        Gizmos.DrawWireSphere(
            elbow.position,
            0.04f
        );

        Gizmos.DrawWireSphere(
            endEffector.position,
            0.04f
        );
    }
}