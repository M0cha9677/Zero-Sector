using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class InterceptorEnemy : BaseEnemy
{
    public enum InterceptorState
    {
        AcquireTarget,
        PredictIntercept,
        AttackRun,
        Disengage,
        Reposition
    }

    [Header("State Machine")]
    [SerializeField] private InterceptorState currentState;

    [Header("Detection")]
    [SerializeField] private float detectionRadius = 10f;
    [SerializeField] private float loseTargetRadius = 14f;

    [Header("Flight Physics")]
    [SerializeField] private float cruiseSpeed = 2.5f;
    [SerializeField] private float attackSpeed = 4.8f;
    [SerializeField] private float maximumFlightSpeed = 6f;
    [SerializeField] private float maximumThrust = 10f;
    [SerializeField] private float maximumAcceleration = 16f;
    [SerializeField] private float velocityResponseTime = 0.35f;
    [SerializeField] private float turnSpeed = 240f;
    [SerializeField] private float spriteRotationOffset = 90f;

    [Header("Interception")]
    [SerializeField] private float maximumPredictionTime = 2f;
    [SerializeField] private float attackStartDistance = 3.5f;
    [SerializeField] private float attackAlignmentAngle = 25f;

    [Header("Attack Run")]
    [SerializeField] private float attackDuration = 1.2f;
    [SerializeField] private float weaponRange = 5f;
    [SerializeField] private float fireInterval = 0.25f;
    [SerializeField] private float firingAngle = 15f;
    [SerializeField] private int shotsPerRun = 3;

    [Header("Weapon References")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private Projectile enemyProjectilePrefab;
    [SerializeField] private Transform projectileParent;

    [Header("Disengagement")]
    [SerializeField] private float disengageDuration = 0.8f;

    [Header("Repositioning")]
    [SerializeField] private float repositionDistance = 4f;
    [SerializeField] private float repositionTolerance = 0.5f;
    [SerializeField] private float repositionTimeout = 2.5f;

    private Vector2 flightVelocity;
    private Vector2 flightAcceleration;
    private Vector2 flightMomentum;

    private Vector2 desiredVelocity;

    private Vector2 attackDirection;
    private Vector2 disengageDirection;
    private Vector2 predictedPosition;
    private Vector2 repositionPoint;

    private float facingAngle;
    private float stateTimer;
    private float shotTimer;
    private float targetSearchTimer;

    private float flankSide = 1f;
    private int shotsFired;

    private PlayerController playerController;

    private Vector2 FacingDirection =>
        DirectionFromAngle(facingAngle);


    // =========================================================
    // INITIALIZATION
    // =========================================================

    protected override void Start()
    {
        base.Start();

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.useFullKinematicContacts = true;

        Vector2 initialDirection = Vector2.down;

        if (target != null)
        {
            initialDirection =
                ((Vector2)target.position - rb.position).normalized;

            CachePlayerController();
        }

        if (initialDirection.sqrMagnitude < 0.001f)
        {
            initialDirection = Vector2.down;
        }

        facingAngle = AngleFromDirection(initialDirection);

        // Begin moving immediately upon spawning.
        flightVelocity = initialDirection * cruiseSpeed;

        desiredVelocity = flightVelocity;

        currentState = InterceptorState.AcquireTarget;

        RotateVisual();
    }


    // =========================================================
    // STATE MACHINE
    // =========================================================

    protected override void HandleBehaviour()
    {
        float dt = Time.deltaTime;

        stateTimer += dt;
        shotTimer -= dt;

        if (target == null)
        {
            FindPlayer();

            ChangeState(InterceptorState.AcquireTarget);

            CommandFlight(
                FacingDirection,
                cruiseSpeed
            );

            return;
        }

        float playerDistance = Vector2.Distance(
            rb.position,
            target.position
        );

        bool committedToAttack =
            currentState == InterceptorState.AttackRun ||
            currentState == InterceptorState.Disengage;

        if (!committedToAttack &&
            playerDistance > loseTargetRadius)
        {
            ChangeState(InterceptorState.AcquireTarget);
        }

        switch (currentState)
        {
            case InterceptorState.AcquireTarget:
                HandleAcquireTarget();
                break;

            case InterceptorState.PredictIntercept:
                HandlePredictIntercept();
                break;

            case InterceptorState.AttackRun:
                HandleAttackRun();
                break;

            case InterceptorState.Disengage:
                HandleDisengage();
                break;

            case InterceptorState.Reposition:
                HandleReposition();
                break;
        }
    }


    private void ChangeState(InterceptorState newState)
    {
        if (currentState == newState)
            return;

        currentState = newState;

        stateTimer = 0f;
    }


    // =========================================================
    // ACQUIRE TARGET
    // =========================================================

    private void HandleAcquireTarget()
    {
        CommandFlight(
            FacingDirection,
            cruiseSpeed
        );

        float distance = Vector2.Distance(
            rb.position,
            target.position
        );

        if (distance <= detectionRadius)
        {
            ChangeState(
                InterceptorState.PredictIntercept
            );
        }
    }


    // =========================================================
    // PREDICT INTERCEPT
    // =========================================================

    private void HandlePredictIntercept()
    {
        // Predict where the player will be when
        // the interceptor reaches them.
        predictedPosition = PredictPlayerPosition(
            rb.position,
            attackSpeed
        );

        Vector2 direction =
            (predictedPosition - rb.position).normalized;

        CommandFlight(
            direction,
            cruiseSpeed
        );

        float playerDistance = Vector2.Distance(
            rb.position,
            target.position
        );

        float alignment = Vector2.Angle(
            FacingDirection,
            direction
        );

        // Begin an attack only when close enough
        // and reasonably aligned with the intercept point.
        if (playerDistance <= attackStartDistance &&
            alignment <= attackAlignmentAngle)
        {
            BeginAttackRun(direction);
        }
    }


    // =========================================================
    // ATTACK RUN
    // =========================================================

    private void BeginAttackRun(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.001f)
        {
            direction = FacingDirection;
        }

        // Lock the attack direction.
        // The interceptor cannot continuously correct its
        // trajectory like a normal chaser.
        attackDirection = direction.normalized;

        shotsFired = 0;

        shotTimer = 0f;

        ChangeState(
            InterceptorState.AttackRun
        );
    }


    private void HandleAttackRun()
    {
        CommandFlight(
            attackDirection,
            attackSpeed
        );

        if (shotsFired < shotsPerRun &&
            shotTimer <= 0f)
        {
            TryFire();
        }

        if (stateTimer >= attackDuration)
        {
            BeginDisengage();
        }
    }


    // =========================================================
    // DISENGAGE
    // =========================================================

    private void BeginDisengage()
    {
        Vector2 awayFromPlayer =
            (rb.position - (Vector2)target.position).normalized;

        // Preserve forward momentum while steering
        // away from the player's current position.
        disengageDirection =
            (attackDirection + awayFromPlayer * 0.5f).normalized;

        if (disengageDirection.sqrMagnitude < 0.001f)
        {
            disengageDirection = FacingDirection;
        }

        ChangeState(
            InterceptorState.Disengage
        );
    }


    private void HandleDisengage()
    {
        CommandFlight(
            disengageDirection,
            attackSpeed
        );

        if (stateTimer >= disengageDuration)
        {
            BeginReposition();
        }
    }


    // =========================================================
    // REPOSITION
    // =========================================================

    private void BeginReposition()
    {
        Vector2 playerForward = GetPlayerVelocity();

        if (playerForward.sqrMagnitude < 0.001f)
        {
            playerForward = FacingDirection;
        }

        playerForward.Normalize();

        Vector2 perpendicular = new Vector2(
            -playerForward.y,
            playerForward.x
        );

        Vector2 relativePosition =
            rb.position - (Vector2)target.position;

        // Choose the side of the player that requires
        // less unnecessary turning.
        flankSide = Vector2.Dot(
            relativePosition,
            perpendicular
        ) >= 0f ? 1f : -1f;

        ChangeState(
            InterceptorState.Reposition
        );
    }


    private void HandleReposition()
    {
        Vector2 playerForward = GetPlayerVelocity();

        if (playerForward.sqrMagnitude < 0.001f)
        {
            playerForward = FacingDirection;
        }

        playerForward.Normalize();

        Vector2 perpendicular = new Vector2(
            -playerForward.y,
            playerForward.x
        );

        // Target a position alongside and slightly
        // behind the moving player.
        repositionPoint =
            (Vector2)target.position +
            perpendicular * flankSide * repositionDistance -
            playerForward * repositionDistance * 0.3f;

        Vector2 direction =
            repositionPoint - rb.position;

        float distance = direction.magnitude;

        CommandFlight(
            direction.normalized,
            cruiseSpeed
        );

        // The timeout prevents the interceptor
        // from getting stuck trying to reach a waypoint.
        if (distance <= repositionTolerance ||
            stateTimer >= repositionTimeout)
        {
            ChangeState(
                InterceptorState.PredictIntercept
            );
        }
    }


    // =========================================================
    // PREDICTIVE PURSUIT
    // =========================================================

    private Vector2 PredictPlayerPosition(
        Vector2 origin,
        float interceptSpeed)
    {
        Vector2 playerPosition = target.position;

        Vector2 playerVelocity = GetPlayerVelocity();

        Vector2 relativePosition =
            playerPosition - origin;

        interceptSpeed = Mathf.Max(
            interceptSpeed,
            0.001f
        );

        // Solve the interception equation using
        // the target's current position and velocity.
        float a =
            Vector2.Dot(playerVelocity, playerVelocity) -
            interceptSpeed * interceptSpeed;

        float b = 2f * Vector2.Dot(
            relativePosition,
            playerVelocity
        );

        float c = relativePosition.sqrMagnitude;

        // Approximation used if no valid exact
        // interception time can be calculated.
        float predictionTime =
            relativePosition.magnitude / interceptSpeed;

        if (Mathf.Abs(a) < 0.0001f)
        {
            if (Mathf.Abs(b) > 0.0001f)
            {
                float t = -c / b;

                if (t > 0f)
                {
                    predictionTime = t;
                }
            }
        }
        else
        {
            float discriminant =
                b * b - 4f * a * c;

            if (discriminant >= 0f)
            {
                float root = Mathf.Sqrt(discriminant);

                float t1 = (-b - root) / (2f * a);
                float t2 = (-b + root) / (2f * a);

                if (t1 > 0f && t2 > 0f)
                {
                    predictionTime = Mathf.Min(t1, t2);
                }
                else if (t1 > 0f)
                {
                    predictionTime = t1;
                }
                else if (t2 > 0f)
                {
                    predictionTime = t2;
                }
            }
        }

        predictionTime = Mathf.Clamp(
            predictionTime,
            0f,
            maximumPredictionTime
        );

        // Predicted position = current position
        //                    + velocity * time
        return playerPosition +
            playerVelocity * predictionTime;
    }


    // =========================================================
    // NEWTONIAN FLIGHT PHYSICS
    // =========================================================

    private void CommandFlight(
        Vector2 direction,
        float speed)
    {
        desiredVelocity =
            direction.normalized * speed;
    }


    protected override void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        float safeMass = Mathf.Max(
            GetMass(),
            0.001f
        );

        // Steering is calculated from the difference
        // between desired and current velocity.
        Vector2 steering = desiredVelocity - flightVelocity;

        // Convert velocity error into a thrust force.
        Vector2 thrustForce =
            steering * safeMass /
            Mathf.Max(velocityResponseTime, 0.001f);

        thrustForce = Vector2.ClampMagnitude(
            thrustForce,
            maximumThrust
        );

        // Receive gravitational and other external
        // forces from BaseEnemy.
        Vector2 externalForce =
            ConsumeExternalForces();

        Vector2 netForce =
            thrustForce + externalForce;

        // Newton's second law: F = ma
        flightAcceleration =
            netForce / safeMass;

        flightAcceleration = Vector2.ClampMagnitude(
            flightAcceleration,
            maximumAcceleration
        );

        // Integrate acceleration into velocity.
        // v = v + a * dt
        flightVelocity +=
            flightAcceleration * dt;

        flightVelocity = Vector2.ClampMagnitude(
            flightVelocity,
            maximumFlightSpeed
        );

        // Momentum: p = mv
        flightMomentum =
            flightVelocity * safeMass;

        // Integrate velocity into position.
        // x = x + v * dt
        Vector2 newPosition =
            rb.position + flightVelocity * dt;

        rb.MovePosition(newPosition);

        UpdateFacing(dt);
    }


    // =========================================================
    // ROTATION
    // =========================================================

    private void UpdateFacing(float dt)
    {
        if (flightVelocity.sqrMagnitude < 0.001f)
            return;

        float desiredAngle =
            AngleFromDirection(flightVelocity);

        // Limited turning speed makes the ship's
        // visual orientation change gradually.
        facingAngle = Mathf.MoveTowardsAngle(
            facingAngle,
            desiredAngle,
            turnSpeed * dt
        );

        RotateVisual();
    }


    private void RotateVisual()
    {
        if (visual == null)
            return;

        visual.rotation = Quaternion.Euler(
            0f,
            0f,
            facingAngle + spriteRotationOffset
        );
    }


    // =========================================================
    // SHOOTING
    // =========================================================

    private void TryFire()
    {
        if (enemyProjectilePrefab == null ||
            firePoint == null ||
            target == null)
        {
            return;
        }

        float distance = Vector2.Distance(
            firePoint.position,
            target.position
        );

        if (distance > weaponRange)
            return;

        Vector2 predictedAimPosition =
            PredictPlayerPosition(
                firePoint.position,
                enemyProjectilePrefab.GetLaunchSpeed()
            );

        Vector2 aimDirection =
            (predictedAimPosition -
            (Vector2)firePoint.position).normalized;

        float angle = Vector2.Angle(
            FacingDirection,
            aimDirection
        );

        // Only fire if the cannon is facing
        // sufficiently close to the predicted target.
        if (angle > firingAngle)
            return;

        Projectile projectile = Instantiate(
            enemyProjectilePrefab,
            firePoint.position,
            Quaternion.identity,
            projectileParent
        );

        // Unlike the turret, this enemy fires forward.
        projectile.Initialize(
            FacingDirection,
            Projectile.Faction.Enemy
        );

        shotsFired++;

        shotTimer = fireInterval;
    }


    // =========================================================
    // TARGET REFERENCES
    // =========================================================

    private void FindPlayer()
    {
        targetSearchTimer -= Time.deltaTime;

        if (targetSearchTimer > 0f)
            return;

        targetSearchTimer = 0.5f;

        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject == null)
            return;

        target = playerObject.transform;

        CachePlayerController();
    }


    private void CachePlayerController()
    {
        if (target != null)
        {
            playerController =
                target.GetComponentInParent<PlayerController>();
        }
    }


    private Vector2 GetPlayerVelocity()
    {
        if (playerController == null)
        {
            CachePlayerController();
        }

        if (playerController != null)
        {
            return playerController.GetVelocity();
        }

        return Vector2.zero;
    }


    // =========================================================
    // VECTOR HELPERS
    // =========================================================

    private float AngleFromDirection(Vector2 direction)
    {
        return Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg;
    }


    private Vector2 DirectionFromAngle(float angle)
    {
        float radians = angle * Mathf.Deg2Rad;

        return new Vector2(
            Mathf.Cos(radians),
            Mathf.Sin(radians)
        );
    }


    // =========================================================
    // PHYSICS DATA
    // =========================================================

    public Vector2 CurrentVelocity => flightVelocity;

    public Vector2 CurrentAcceleration => flightAcceleration;

    public Vector2 CurrentMomentum => flightMomentum;


    // =========================================================
    // DEBUGGING
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRadius
        );

        Gizmos.color = Color.gray;

        Gizmos.DrawWireSphere(
            transform.position,
            loseTargetRadius
        );

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            attackStartDistance
        );

        if (!Application.isPlaying)
            return;

        if (currentState == InterceptorState.PredictIntercept)
        {
            Gizmos.color = Color.cyan;

            Gizmos.DrawLine(
                transform.position,
                predictedPosition
            );

            Gizmos.DrawWireSphere(
                predictedPosition,
                0.15f
            );
        }

        if (currentState == InterceptorState.AttackRun)
        {
            Gizmos.color = Color.red;

            Gizmos.DrawRay(
                transform.position,
                attackDirection * attackStartDistance
            );
        }

        if (currentState == InterceptorState.Reposition)
        {
            Gizmos.color = Color.magenta;

            Gizmos.DrawLine(
                transform.position,
                repositionPoint
            );

            Gizmos.DrawWireSphere(
                repositionPoint,
                0.15f
            );
        }
    }
}