using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class TurretEnemy : BaseEnemy
{
    public enum TurretState
    {
        Scanning,
        Aiming,
        Cooldown
    }

    [Header("State Machine")]
    [SerializeField] private TurretState currentState;

    [Header("Turret References")]
    [SerializeField] private TwoBoneIK2D armIK;
    [SerializeField] private Transform muzzlePivot;
    [SerializeField] private Transform firePoint;
    [SerializeField] private Projectile enemyProjectilePrefab;
    [SerializeField] private Transform projectileParent;

    [Header("Detection")]
    [SerializeField] private float detectionRadius = 8f;

    [Header("Arm Movement")]
    [SerializeField] private float scanSpeed = 45f;
    [SerializeField] private float armTurnSpeed = 180f;
    [SerializeField] private float barrelTurnSpeed = 240f;
    [SerializeField] private float reachChangeSpeed = 2f;

    [Range(0.1f, 0.9f)]
    [SerializeField] private float idleReach = 0.5f;

    [Range(0.1f, 0.9f)]
    [SerializeField] private float minimumAttackReach = 0.55f;

    [Range(0.1f, 0.99f)]
    [SerializeField] private float maximumAttackReach = 0.95f;

    [Header("Combat")]
    [SerializeField] private float fireCooldown = 1.5f;
    [SerializeField] private float aimTolerance = 5f;
    [SerializeField] private float maximumPredictionTime = 1.5f;

    private float cooldownTimer;

    private float currentArmAngle;
    private float currentBarrelAngle;
    private float currentReach;

    private Vector2 predictedTargetPosition;


    // INITIALIZATION

    protected override void Start()
    {
        base.Start();

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.useFullKinematicContacts = true;

        if (armIK == null ||
            !armIK.IsConfigured ||
            muzzlePivot == null ||
            firePoint == null ||
            enemyProjectilePrefab == null)
        {
            Debug.LogError("Turret enemy references are incomplete.", this);

            enabled = false;
            return;
        }

        Vector2 initialDirection =
            (Vector2)muzzlePivot.position - armIK.RootPosition;

        currentArmAngle = Mathf.Atan2(
            initialDirection.y,
            initialDirection.x
        ) * Mathf.Rad2Deg;

        currentBarrelAngle = muzzlePivot.eulerAngles.z;

        currentReach = idleReach;

        currentState = TurretState.Scanning;
    }


    // STATE MACHINE

    protected override void HandleBehaviour()
    {
        float dt = Time.deltaTime;

        cooldownTimer = Mathf.Max(
            0f,
            cooldownTimer - dt
        );

        if (!IsPlayerWithinRange())
        {
            currentState = TurretState.Scanning;
        }
        else if (currentState == TurretState.Scanning)
        {
            currentState = cooldownTimer > 0f
                ? TurretState.Cooldown
                : TurretState.Aiming;
        }

        switch (currentState)
        {
            case TurretState.Scanning:
                HandleScanning(dt);
                break;

            case TurretState.Aiming:
                HandleAiming(dt);
                break;

            case TurretState.Cooldown:
                HandleCooldown(dt);
                break;
        }
    }


    private bool IsPlayerWithinRange()
    {
        if (target == null)
            return false;

        float distance = Vector2.Distance(
            transform.position,
            target.position
        );

        return distance <= detectionRadius;
    }


    // SCANNING STATE

    private void HandleScanning(float dt)
    {
        // Rotate continuously while searching.
        currentArmAngle = Mathf.Repeat(
            currentArmAngle + scanSpeed * dt,
            360f
        );

        UpdateArm(
            currentArmAngle,
            idleReach,
            dt
        );

        RotateBarrel(currentArmAngle, dt);
    }


    // AIMING STATE

    private void HandleAiming(float dt)
    {
        TrackPlayer(dt);

        if (cooldownTimer <= 0f && IsAccuratelyAimed())
        {
            Fire();

            cooldownTimer = fireCooldown;

            currentState = TurretState.Cooldown;
        }
    }


    // COOLDOWN STATE

    private void HandleCooldown(float dt)
    {
        // Continue tracking while the weapon recharges.
        TrackPlayer(dt);

        if (cooldownTimer <= 0f)
        {
            currentState = TurretState.Aiming;
        }
    }


    // TARGET TRACKING

    private void TrackPlayer(float dt)
    {
        predictedTargetPosition = PredictPlayerPosition();

        Vector2 direction =
            predictedTargetPosition - armIK.RootPosition;

        float desiredAngle = Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg;

        float distance = Vector2.Distance(
            transform.position,
            target.position
        );

        float reachPercent = Mathf.Clamp01(
            distance / Mathf.Max(detectionRadius, 0.001f)
        );

        // Extend farther when the player is far away.
        float desiredReach = Mathf.Lerp(
            minimumAttackReach,
            maximumAttackReach,
            reachPercent
        );

        UpdateArm(
            desiredAngle,
            desiredReach,
            dt
        );

        // Recalculate aim after repositioning the arm.
        predictedTargetPosition = PredictPlayerPosition();

        Vector2 aimDirection =
            predictedTargetPosition -
            (Vector2)muzzlePivot.position;

        float desiredBarrelAngle = Mathf.Atan2(
            aimDirection.y,
            aimDirection.x
        ) * Mathf.Rad2Deg;

        RotateBarrel(desiredBarrelAngle, dt);
    }


    // INVERSE KINEMATICS

    private void UpdateArm(
        float desiredAngle,
        float desiredReach,
        float dt)
    {
        currentArmAngle = Mathf.MoveTowardsAngle(
            currentArmAngle,
            desiredAngle,
            armTurnSpeed * dt
        );

        currentReach = Mathf.MoveTowards(
            currentReach,
            desiredReach,
            reachChangeSpeed * dt
        );

        float radians =
            currentArmAngle * Mathf.Deg2Rad;

        Vector2 direction = new Vector2(
            Mathf.Cos(radians),
            Mathf.Sin(radians)
        );

        float reachDistance =
            armIK.GetTotalLength() * currentReach;

        Vector2 armTarget =
            armIK.RootPosition +
            direction * reachDistance;

        // Calculate shoulder and elbow rotations.
        armIK.Solve(armTarget);
    }


    private void RotateBarrel(
        float desiredAngle,
        float dt)
    {
        currentBarrelAngle = Mathf.MoveTowardsAngle(
            currentBarrelAngle,
            desiredAngle,
            barrelTurnSpeed * dt
        );

        muzzlePivot.rotation = Quaternion.Euler(
            0f,
            0f,
            currentBarrelAngle
        );
    }


    // PREDICTIVE AIMING

    private Vector2 PredictPlayerPosition()
    {
        Vector2 playerPosition = target.position;

        PlayerController player =
            target.GetComponentInParent<PlayerController>();

        Vector2 playerVelocity = Vector2.zero;

        if (player != null)
        {
            playerVelocity = player.GetVelocity();
        }

        float projectileSpeed = Mathf.Max(
            enemyProjectilePrefab.GetLaunchSpeed(),
            0.001f
        );

        Vector2 relativePosition =
            playerPosition - (Vector2)firePoint.position;

        // Solve the interception equation:
        // |relativePosition + velocity * t| = speed * t
        float a =
            Vector2.Dot(playerVelocity, playerVelocity) -
            projectileSpeed * projectileSpeed;

        float b =
            2f * Vector2.Dot(
                relativePosition,
                playerVelocity
            );

        float c = relativePosition.sqrMagnitude;

        float interceptTime = 0f;

        if (Mathf.Abs(a) < 0.0001f)
        {
            if (Mathf.Abs(b) > 0.0001f)
            {
                interceptTime = Mathf.Max(0f, -c / b);
            }
        }
        else
        {
            float discriminant = b * b - 4f * a * c;

            if (discriminant >= 0f)
            {
                float root = Mathf.Sqrt(discriminant);

                float t1 = (-b - root) / (2f * a);
                float t2 = (-b + root) / (2f * a);

                if (t1 > 0f && t2 > 0f)
                    interceptTime = Mathf.Min(t1, t2);
                else if (t1 > 0f)
                    interceptTime = t1;
                else if (t2 > 0f)
                    interceptTime = t2;
            }
        }

        interceptTime = Mathf.Clamp(
            interceptTime,
            0f,
            maximumPredictionTime
        );

        return playerPosition +
            playerVelocity * interceptTime;
    }


    // COMBAT

    private bool IsAccuratelyAimed()
    {
        Vector2 targetDirection =
            predictedTargetPosition -
            (Vector2)firePoint.position;

        if (targetDirection.sqrMagnitude < 0.0001f)
            return false;

        float angleDifference = Vector2.Angle(
            firePoint.right,
            targetDirection
        );

        return angleDifference <= aimTolerance;
    }


    private void Fire()
    {
        Projectile projectile = Instantiate(
            enemyProjectilePrefab,
            firePoint.position,
            firePoint.rotation,
            projectileParent
        );

        projectile.Initialize(
            firePoint.right,
            Projectile.Faction.Enemy
        );
    }


    // PHYSICS

    protected override void FixedUpdate()
    {
        // The turret is anchored and cannot translate.
        rb.linearVelocity = Vector2.zero;

        // Discard accumulated external forces.
        ConsumeExternalForces();
    }


    // DEBUGGING

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRadius
        );

        if (Application.isPlaying && firePoint != null)
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawLine(
                firePoint.position,
                predictedTargetPosition
            );

            Gizmos.DrawWireSphere(
                predictedTargetPosition,
                0.1f
            );
        }
    }
}