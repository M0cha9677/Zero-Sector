using UnityEngine;

public class ChaserEnemy : BaseEnemy
{
    // ============================================================
    // NEWTONIAN MOVEMENT
    // ============================================================

    [Header("Chaser Physics")]

    [Tooltip("Maximum engine thrust.")]
    [SerializeField] private float maxThrustForce = 4f;

    [Tooltip("Maximum normal movement speed.")]
    [SerializeField] private float maxSpeed = 3f;

    [Tooltip("Maximum total acceleration.")]
    [SerializeField] private float maxAcceleration = 8f;

    [Tooltip("Artificial resistance. Set to 0 for no drag.")]
    [SerializeField] private float linearDrag = 0.05f;


    // ============================================================
    // SEEK
    // ============================================================

    [Header("Seek Behaviour")]

    [SerializeField] private float seekStrength = 2.5f;

    [Tooltip("Random steering variation for independent Chasers.")]
    [SerializeField] private float maxAngleOffset = 8f;

    [SerializeField] private float directionUpdateInterval = 0.5f;


    // ============================================================
    // FORMATION
    // ============================================================

    [Header("Formation Behaviour")]

    [Tooltip("Strength used while correcting formation position.")]
    [SerializeField] private float formationStrength = 6f;

    [Tooltip("How strongly position error affects correction.")]
    [SerializeField] private float formationPositionGain = 2f;

    [Tooltip("Temporary speed increase used to catch the formation.")]
    [SerializeField] private float formationCatchupSpeedMultiplier = 1.5f;

    [Tooltip("Distance where follower mainly matches leader velocity.")]
    [SerializeField] private float formationDeadZone = 0.1f;

    [Tooltip("How long followers scatter after the leader dies.")]
    [SerializeField] private float scatterDuration = 2f;


    // ============================================================
    // ROTATION
    // ============================================================

    [Header("Rotation")]

    [SerializeField] private float turnSpeed = 240f;


    // ============================================================
    // PHYSICS STATE
    // ============================================================

    private Vector2 velocity;

    private Vector2 acceleration;

    private Vector2 momentum;

    private Vector2 netForce;


    // ============================================================
    // SEEK STATE
    // ============================================================

    private float currentAngleOffset;

    private float directionTimer;


    // ============================================================
    // FORMATION STATE
    // ============================================================

    private ChaserLeaderEnemy formationLeader;

    private Vector2 formationOffset;

    private bool isScattering;

    private float scatterTimer;

    private Vector2 scatterDirection;


    public bool IsInFormation
    {
        get
        {
            return formationLeader != null;
        }
    }


    // ============================================================
    // INITIALIZATION
    // ============================================================

    protected override void Start()
    {
        base.Start();


        rb.bodyType =
            RigidbodyType2D.Kinematic;

        rb.gravityScale =
            0f;

        rb.useFullKinematicContacts =
            true;


        velocity =
            Vector2.zero;

        acceleration =
            Vector2.zero;

        momentum =
            Vector2.zero;

        netForce =
            Vector2.zero;


        currentAngleOffset =
            0f;


        directionTimer =
            directionUpdateInterval;
    }


    // ============================================================
    // UPDATE
    // ============================================================

    protected override void HandleBehaviour()
    {
        /*
         * Random variation only applies when independently
         * chasing the player.
         */
        if (formationLeader == null &&
            !isScattering)
        {
            directionTimer -=
                Time.deltaTime;


            if (directionTimer <= 0f)
            {
                UpdateSeekOffset();


                directionTimer =
                    directionUpdateInterval;
            }
        }


        if (isScattering)
        {
            scatterTimer -=
                Time.deltaTime;


            if (scatterTimer <= 0f)
            {
                isScattering =
                    false;
            }
        }
    }


    // ============================================================
    // PHYSICS
    // ============================================================

    protected override void FixedUpdate()
    {
        /*
         * Start with external forces inherited from BaseEnemy.
         *
         * Gravity is included here automatically.
         */
        netForce =
            ConsumeExternalForces();


        if (isScattering)
        {
            ApplyScatterForce();
        }
        else if (formationLeader != null)
        {
            ApplyFormationForce();
        }
        else if (target != null)
        {
            ApplySeekForce();
        }


        ApplyDrag();

        IntegratePhysics();

        RotateTowardVelocity();
    }


    // ============================================================
    // NORMAL SEEK
    // ============================================================

    private void ApplySeekForce()
    {
        Vector2 toPlayer =
            (Vector2)target.position -
            rb.position;


        if (toPlayer.sqrMagnitude <= 0.0001f)
            return;


        Vector2 seekDirection =
            toPlayer.normalized;


        seekDirection =
            RotateVector(
                seekDirection,
                currentAngleOffset
            ).normalized;


        Vector2 desiredVelocity =
            seekDirection *
            maxSpeed;


        Vector2 steering =
            desiredVelocity -
            velocity;


        Vector2 seekForce =
            steering *
            seekStrength;


        seekForce =
            Vector2.ClampMagnitude(
                seekForce,
                maxThrustForce
            );


        AddForce(
            seekForce
        );
    }


    // ============================================================
    // FORMATION
    // ============================================================

    private void ApplyFormationForce()
    {
        if (formationLeader == null)
            return;


        Vector2 formationPosition =
            GetFormationPosition();


        Vector2 positionError =
            formationPosition -
            rb.position;


        Vector2 leaderVelocity =
            formationLeader.GetVelocity();


        Vector2 desiredVelocity;


        if (positionError.magnitude <=
            formationDeadZone)
        {
            /*
             * We're in position.
             *
             * Match the leader's movement.
             */
            desiredVelocity =
                leaderVelocity;
        }
        else
        {
            Vector2 correctionVelocity =
                positionError *
                formationPositionGain;


            float maximumCatchupSpeed =
                maxSpeed *
                formationCatchupSpeedMultiplier;


            correctionVelocity =
                Vector2.ClampMagnitude(
                    correctionVelocity,
                    maximumCatchupSpeed
                );


            desiredVelocity =
                leaderVelocity +
                correctionVelocity;


            desiredVelocity =
                Vector2.ClampMagnitude(
                    desiredVelocity,
                    maximumCatchupSpeed
                );
        }


        Vector2 steering =
            desiredVelocity -
            velocity;


        Vector2 formationForce =
            steering *
            formationStrength;


        formationForce =
            Vector2.ClampMagnitude(
                formationForce,
                maxThrustForce
            );


        AddForce(
            formationForce
        );
    }


    private Vector2 GetFormationPosition()
    {
        Vector2 rotatedOffset =
            formationLeader.transform
            .TransformDirection(
                formationOffset
            );


        return
            (Vector2)formationLeader.transform.position +
            rotatedOffset;
    }


    // ============================================================
    // SCATTER
    // ============================================================

    private void ApplyScatterForce()
    {
        Vector2 desiredVelocity =
            scatterDirection *
            maxSpeed;


        Vector2 steering =
            desiredVelocity -
            velocity;


        Vector2 scatterForce =
            steering *
            seekStrength;


        scatterForce =
            Vector2.ClampMagnitude(
                scatterForce,
                maxThrustForce
            );


        AddForce(
            scatterForce
        );
    }


    // ============================================================
    // FORMATION API
    // ============================================================

    public void JoinFormation(
        ChaserLeaderEnemy leader,
        Vector2 localOffset)
    {
        if (leader == null)
            return;


        formationLeader =
            leader;


        formationOffset =
            localOffset;


        isScattering =
            false;


        currentAngleOffset =
            0f;
    }


    public void LeaveFormation()
    {
        formationLeader =
            null;


        formationOffset =
            Vector2.zero;
    }


    public void OnFormationLeaderDestroyed(
        Vector2 leaderPosition)
    {
        formationLeader =
            null;


        Vector2 away =
            rb.position -
            leaderPosition;


        if (away.sqrMagnitude <= 0.001f)
        {
            away =
                Random.insideUnitCircle.normalized;
        }
        else
        {
            away.Normalize();
        }


        float randomAngle =
            Random.Range(
                -60f,
                60f
            );


        scatterDirection =
            RotateVector(
                away,
                randomAngle
            ).normalized;


        scatterTimer =
            scatterDuration;


        isScattering =
            true;
    }


    // ============================================================
    // INTERNAL FORCE
    // ============================================================

    private void AddForce(
        Vector2 force)
    {
        netForce +=
            force;
    }


    // ============================================================
    // DRAG
    // ============================================================

    private void ApplyDrag()
    {
        if (linearDrag <= 0f)
            return;


        Vector2 dragForce =
            -velocity *
            linearDrag;


        AddForce(
            dragForce
        );
    }


    // ============================================================
    // INTEGRATION
    // ============================================================

    private void IntegratePhysics()
    {
        float safeMass =
            Mathf.Max(
                physicsMass,
                0.001f
            );


        // --------------------------------------------------------
        // F = ma
        // a = F / m
        // --------------------------------------------------------

        acceleration =
            netForce /
            safeMass;


        acceleration =
            Vector2.ClampMagnitude(
                acceleration,
                maxAcceleration
            );


        // --------------------------------------------------------
        // v = v + aΔt
        // --------------------------------------------------------

        velocity +=
            acceleration *
            Time.fixedDeltaTime;


        float currentSpeedLimit =
            maxSpeed;


        if (formationLeader != null &&
            !isScattering)
        {
            currentSpeedLimit =
                maxSpeed *
                formationCatchupSpeedMultiplier;
        }


        velocity =
            Vector2.ClampMagnitude(
                velocity,
                currentSpeedLimit
            );


        // --------------------------------------------------------
        // p = mv
        // --------------------------------------------------------

        momentum =
            physicsMass *
            velocity;


        // --------------------------------------------------------
        // x = x + vΔt
        // --------------------------------------------------------

        Vector2 newPosition =
            rb.position +
            velocity *
            Time.fixedDeltaTime;


        rb.MovePosition(
            newPosition
        );
    }


    // ============================================================
    // ROTATION
    // ============================================================

    private void RotateTowardVelocity()
    {
        if (velocity.sqrMagnitude < 0.001f)
            return;


        float targetAngle =
            Mathf.Atan2(
                velocity.y,
                velocity.x
            ) *
            Mathf.Rad2Deg -
            90f;


        float newAngle =
            Mathf.MoveTowardsAngle(
                rb.rotation,
                targetAngle,
                turnSpeed *
                Time.fixedDeltaTime
            );


        rb.MoveRotation(
            newAngle
        );
    }


    // ============================================================
    // SEEK VARIATION
    // ============================================================

    private void UpdateSeekOffset()
    {
        currentAngleOffset =
            Random.Range(
                -maxAngleOffset,
                maxAngleOffset
            );
    }


    protected Vector2 RotateVector(
        Vector2 vector,
        float angleDegrees)
    {
        float radians =
            angleDegrees *
            Mathf.Deg2Rad;


        float sin =
            Mathf.Sin(
                radians
            );


        float cos =
            Mathf.Cos(
                radians
            );


        return new Vector2(
            vector.x * cos -
            vector.y * sin,

            vector.x * sin +
            vector.y * cos
        );
    }


    // ============================================================
    // PLAYER COLLISION
    // ============================================================

    protected override void OnCollisionEnter2D(
        Collision2D collision)
    {
        PlayerHealth playerHealth =
            collision.gameObject
            .GetComponentInParent<PlayerHealth>();


        if (playerHealth != null)
        {
            playerHealth.TakeDamage(
                contactDamage
            );


            Die();
        }
    }


    // ============================================================
    // PUBLIC PHYSICS DATA
    // ============================================================

    public Vector2 GetVelocity()
    {
        return velocity;
    }


    public Vector2 GetAcceleration()
    {
        return acceleration;
    }


    public Vector2 GetMomentum()
    {
        return momentum;
    }
}