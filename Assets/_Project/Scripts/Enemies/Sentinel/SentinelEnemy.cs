using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class SentinelEnemy : BaseEnemy
{
    public enum SentinelState
    {
        Patrol,
        Approach,
        Orbit,
        Retreat,
        Disengage
    }

    [Serializable]
    private class GunMount
    {
        public Transform pivot;
        public Transform firePoint;

    }


    [Header("State Machine")]
    [SerializeField] private SentinelState currentState;

    [Header("Detection")]
    [SerializeField] private float detectionRadius = 10f;
    [SerializeField] private float loseTargetRadius = 14f;

    [Header("Distance Management")]
    [SerializeField] private float preferredDistance = 5f;
    [SerializeField] private float minimumDistance = 2.5f;
    [SerializeField] private float orbitTolerance = 0.75f;
    [SerializeField] private float radialCorrectionStrength = 2f;
    [SerializeField] private float arrivalDistance = 2f;

    [Header("Movement")]
    [SerializeField] private float approachSpeed = 3f;
    [SerializeField] private float orbitSpeed = 2.5f;
    [SerializeField] private float retreatSpeed = 4f;

    [Header("Flight Physics")]
    [SerializeField] private float maximumSpeed = 5f;
    [SerializeField] private float maximumThrust = 12f;
    [SerializeField] private float maximumAcceleration = 15f;
    [SerializeField] private float velocityResponseTime = 0.4f;
    [SerializeField] private float hullTurnSpeed = 150f;
    [SerializeField] private float spriteRotationOffset = 90f;

    [Range(0f, 1f)]
    [SerializeField] private float targetVelocityInfluence = 0.5f;

    [Header("Patrol")]
    [SerializeField] private float patrolRadius = 3f;
    [SerializeField] private float patrolSpeed = 1.5f;
    [SerializeField] private int patrolWaypointCount = 6;
    [SerializeField] private float waypointTolerance = 0.3f;

    [Header("Weapons")]
    [SerializeField]
    private GunMount[] gunMounts =
        new GunMount[2];

    [SerializeField] private Projectile enemyProjectilePrefab;
    [SerializeField] private Transform projectileParent;

    [SerializeField] private float gunTurnSpeed = 240f;
    [SerializeField] private float firingInterval = 0.5f;
    [SerializeField] private float weaponRange = 7f;
    [SerializeField] private float aimTolerance = 8f;
    [SerializeField] private float maximumPredictionTime = 1.5f;
    [SerializeField] private bool fireWhileRetreating = true;

    [Header("Disengagement")]
    [Range(0f, 1f)]
    [SerializeField] private float disengageHealthFraction = 0.3f;

    [SerializeField] private float disengageDuration = 2f;


    // PHYSICS STATE

    private Vector2 flightVelocity;
    private Vector2 flightAcceleration;
    private Vector2 flightMomentum;

    private Vector2 desiredVelocity;

    private float hullAngle;


    // AI STATE

    private float stateTimer;
    private float fireTimer;
    private float targetSearchTimer;

    private Vector2 homePosition;
    private Vector2 patrolWaypoint;

    private int waypointIndex;
    private int orbitDirection;
    private int nextGunIndex;

    private bool hasDisengaged;

    private PlayerController playerController;
    private Transform cachedTarget;


    // =========================================================
    // INITIALIZATION
    // =========================================================

    protected override void Start()
    {
        base.Start();

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.useFullKinematicContacts = true;

        homePosition = rb.position;

        orbitDirection = UnityEngine.Random.value > 0.5f
            ? 1
            : -1;

        currentState = SentinelState.Patrol;

        flightVelocity = Vector2.right * patrolSpeed;
        desiredVelocity = flightVelocity;

        hullAngle = AngleFromDirection(flightVelocity);

        UpdatePatrolWaypoint();

    }


    // =========================================================
    // STATE MACHINE
    // =========================================================

    protected override void HandleBehaviour()
    {
        float dt = Time.deltaTime;

        stateTimer += dt;

        fireTimer = Mathf.Max(
            0f,
            fireTimer - dt
        );

        if (target == null)
        {
            FindPlayer();
        }

        UpdateState();

        switch (currentState)
        {
            case SentinelState.Patrol:
                HandlePatrol();
                break;

            case SentinelState.Approach:
                HandleApproach();
                break;

            case SentinelState.Orbit:
                HandleOrbit();
                break;

            case SentinelState.Retreat:
                HandleRetreat();
                break;

            case SentinelState.Disengage:
                HandleDisengage();
                break;
        }

        UpdateGuns(dt);

        bool canFire =
            currentState == SentinelState.Orbit ||
            (currentState == SentinelState.Retreat &&
             fireWhileRetreating);

        if (canFire && fireTimer <= 0f)
        {
            TryFire();
        }
    }


    private void UpdateState()
    {
        if (target == null)
        {
            ChangeState(SentinelState.Patrol);
            return;
        }

        float distance = ToroidalWorld.Distance(
            rb.position,
            target.position
        );

        if (currentState == SentinelState.Patrol &&
            distance > detectionRadius)
        {
            return;
        }

        if (distance > loseTargetRadius)
        {
            ChangeState(SentinelState.Patrol);
            return;
        }

        // Remain disengaged until the timer expires.
        if (currentState == SentinelState.Disengage &&
            stateTimer < disengageDuration)
        {
            return;
        }

        // Disengage once when critically damaged.
        if (!hasDisengaged &&
            currentHealth < maxHealth &&
            currentHealth <= maxHealth *
            disengageHealthFraction)
        {
            hasDisengaged = true;

            ChangeState(SentinelState.Disengage);
            return;
        }

        // Hysteresis prevents rapid switching
        // between retreat and orbit states.
        if (currentState == SentinelState.Retreat &&
            distance < preferredDistance - orbitTolerance)
        {
            return;
        }

        if (distance < minimumDistance)
        {
            ChangeState(SentinelState.Retreat);
        }
        else if (currentState == SentinelState.Orbit &&
                 distance <= preferredDistance +
                 orbitTolerance * 2f)
        {
            return;
        }
        else if (distance > preferredDistance +
                 orbitTolerance)
        {
            ChangeState(SentinelState.Approach);
        }
        else
        {
            ChangeState(SentinelState.Orbit);
        }
    }


    private void ChangeState(SentinelState newState)
    {
        if (currentState == newState)
            return;

        currentState = newState;
        stateTimer = 0f;
    }


    // =========================================================
    // PATROL
    // =========================================================

    private void UpdatePatrolWaypoint()
    {
        int count = Mathf.Max(
            3,
            patrolWaypointCount
        );

        float angle =
            waypointIndex * Mathf.PI * 2f / count;

        Vector2 offset = new Vector2(
            Mathf.Cos(angle),
            Mathf.Sin(angle)
        ) * patrolRadius;

        patrolWaypoint = ToroidalWorld.WrapPosition(
            homePosition + offset
        );
    }


    private void HandlePatrol()
    {
        Vector2 direction =
            ToroidalWorld.GetShortestDelta(
                rb.position,
                patrolWaypoint
            );

        if (direction.magnitude <= waypointTolerance)
        {
            waypointIndex++;

            waypointIndex %= Mathf.Max(
                3,
                patrolWaypointCount
            );

            UpdatePatrolWaypoint();

            direction =
                ToroidalWorld.GetShortestDelta(
                    rb.position,
                    patrolWaypoint
                );
        }

        // Arrive at the current patrol waypoint.
        float speed = patrolSpeed * Mathf.Clamp01(
            direction.magnitude /
            Mathf.Max(arrivalDistance, 0.001f)
        );

        desiredVelocity =
            direction.normalized * speed;
    }


    // =========================================================
    // APPROACH - ARRIVAL STEERING
    // =========================================================

    private void HandleApproach()
    {
        Vector2 toPlayer =
            ToroidalWorld.GetShortestDelta(
                rb.position,
                target.position
            );

        float distance = toPlayer.magnitude;

        // Slow down when approaching the preferred
        // combat distance instead of the player directly.
        float distanceError = Mathf.Max(
            0f,
            distance - preferredDistance
        );

        float speed = approachSpeed * Mathf.Clamp01(
            distanceError /
            Mathf.Max(arrivalDistance, 0.001f)
        );

        desiredVelocity =
            toPlayer.normalized * speed +
            GetPlayerVelocity() *
            targetVelocityInfluence;
    }


    // =========================================================
    // ORBIT STEERING
    // =========================================================

    private void HandleOrbit()
    {
        Vector2 toPlayer =
            ToroidalWorld.GetShortestDelta(
                rb.position,
                target.position
            );

        float distance = toPlayer.magnitude;

        Vector2 awayFromPlayer =
            -toPlayer.normalized;

        if (awayFromPlayer.sqrMagnitude < 0.001f)
        {
            awayFromPlayer = Vector2.right;
        }

        // Rotate the radial direction by 90 degrees.
        // This produces movement around the player.
        Vector2 tangent = new Vector2(
            -awayFromPlayer.y,
            awayFromPlayer.x
        ) * orbitDirection;

        // Positive correction moves away.
        // Negative correction moves closer.
        float radialCorrection =
            (preferredDistance - distance) *
            radialCorrectionStrength;

        radialCorrection = Mathf.Clamp(
            radialCorrection,
            -approachSpeed,
            retreatSpeed
        );

        Vector2 radialVelocity =
            awayFromPlayer * radialCorrection;

        Vector2 tangentialVelocity =
            tangent * orbitSpeed;

        // Combine circular movement, distance correction
        // and partial matching of the player's velocity.
        desiredVelocity =
            tangentialVelocity +
            radialVelocity +
            GetPlayerVelocity() *
            targetVelocityInfluence;
    }


    // =========================================================
    // RETREAT - FLEE STEERING
    // =========================================================

    private void HandleRetreat()
    {
        Vector2 awayFromPlayer =
            -ToroidalWorld.GetShortestDelta(
                rb.position,
                target.position
            ).normalized;

        if (awayFromPlayer.sqrMagnitude < 0.001f)
        {
            awayFromPlayer = DirectionFromAngle(
                hullAngle
            );
        }

        desiredVelocity =
            awayFromPlayer * retreatSpeed;
    }


    // =========================================================
    // DISENGAGE
    // =========================================================

    private void HandleDisengage()
    {
        Vector2 awayFromPlayer =
            -ToroidalWorld.GetShortestDelta(
                rb.position,
                target.position
            ).normalized;

        if (awayFromPlayer.sqrMagnitude < 0.001f)
        {
            awayFromPlayer = DirectionFromAngle(
                hullAngle
            );
        }

        // Use maximum speed to temporarily
        // escape the current engagement.
        desiredVelocity =
            awayFromPlayer * maximumSpeed;
    }


    // =========================================================
    // NEWTONIAN MOVEMENT
    // =========================================================

    protected override void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        float safeMass = Mathf.Max(
            GetMass(),
            0.001f
        );

        desiredVelocity = Vector2.ClampMagnitude(
            desiredVelocity,
            maximumSpeed
        );

        // Calculate the difference between the
        // desired and current velocity.
        Vector2 velocityError =
            desiredVelocity - flightVelocity;

        // Convert steering into a physical thrust force.
        Vector2 thrustForce =
            velocityError * safeMass /
            Mathf.Max(velocityResponseTime, 0.001f);

        thrustForce = Vector2.ClampMagnitude(
            thrustForce,
            maximumThrust
        );

        // Inherited gravitational and environmental forces.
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


        // Velocity integration: v = v + a * dt
        flightVelocity +=
            flightAcceleration * dt;

        flightVelocity = Vector2.ClampMagnitude(
            flightVelocity,
            maximumSpeed
        );


        // Momentum: p = mv
        flightMomentum =
            flightVelocity * safeMass;


        // Position integration: x = x + v * dt
        rb.MovePosition(
            rb.position + flightVelocity * dt
        );

        UpdateHullRotation(dt);
    }


    // =========================================================
    // HULL ROTATION
    // =========================================================

    private void UpdateHullRotation(float dt)
    {
        if (visual == null ||
            flightVelocity.sqrMagnitude < 0.001f)
        {
            return;
        }

        float desiredAngle =
            AngleFromDirection(flightVelocity);

        hullAngle = Mathf.MoveTowardsAngle(
            hullAngle,
            desiredAngle,
            hullTurnSpeed * dt
        );

        visual.rotation = Quaternion.Euler(
            0f,
            0f,
            hullAngle + spriteRotationOffset
        );
    }


    // =========================================================
    // INDEPENDENT GUN ROTATION
    // =========================================================

    private void UpdateGuns(float dt)
    {
        foreach (GunMount gun in gunMounts)
        {
            if (gun == null ||
                gun.pivot == null ||
                gun.firePoint == null)
            {
                continue;
            }

            Vector2 desiredDirection =
                DirectionFromAngle(hullAngle);

            if (target != null &&
                currentState != SentinelState.Patrol)
            {
                desiredDirection =
                    PredictAimDirection(
                        gun.firePoint.position
                    );
            }

            if (desiredDirection.sqrMagnitude < 0.001f)
                continue;

            // Determine where the cannon is actually facing.
            Vector2 currentDirection =
                gun.firePoint.right;

            // Calculate the rotation required to aim.
            float angleDifference = Vector2.SignedAngle(
                currentDirection,
                desiredDirection
            );

            // Limit rotation by the gun's turning speed.
            float rotation = Mathf.Clamp(
                angleDifference,
                -gunTurnSpeed * dt,
                gunTurnSpeed * dt
            );

            gun.pivot.Rotate(
                0f,
                0f,
                rotation,
                Space.World
            );
        }
    }


    // =========================================================
    // PREDICTIVE AIMING
    // =========================================================

    private Vector2 PredictAimDirection(Vector2 origin)
    {
        if (target == null)
            return DirectionFromAngle(hullAngle);

        Vector2 relativePosition =
            ToroidalWorld.GetShortestDelta(
                origin,
                target.position
            );

        if (enemyProjectilePrefab == null)
            return relativePosition;

        Vector2 playerVelocity =
            GetPlayerVelocity();

        float projectileSpeed = Mathf.Max(
            enemyProjectilePrefab.GetLaunchSpeed(),
            0.001f
        );

        // Solve the interception equation.
        float a =
            Vector2.Dot(
                playerVelocity,
                playerVelocity
            ) - projectileSpeed * projectileSpeed;

        float b = 2f * Vector2.Dot(
            relativePosition,
            playerVelocity
        );

        float c = relativePosition.sqrMagnitude;

        float interceptTime = 0f;

        if (Mathf.Abs(a) < 0.0001f)
        {
            if (Mathf.Abs(b) > 0.0001f)
            {
                interceptTime = Mathf.Max(
                    0f,
                    -c / b
                );
            }
        }
        else
        {
            float discriminant =
                b * b - 4f * a * c;

            if (discriminant >= 0f)
            {
                float root =
                    Mathf.Sqrt(discriminant);

                float t1 = (-b - root) / (2f * a);
                float t2 = (-b + root) / (2f * a);

                if (t1 > 0f && t2 > 0f)
                {
                    interceptTime = Mathf.Min(t1, t2);
                }
                else if (t1 > 0f)
                {
                    interceptTime = t1;
                }
                else if (t2 > 0f)
                {
                    interceptTime = t2;
                }
            }
        }

        interceptTime = Mathf.Clamp(
            interceptTime,
            0f,
            maximumPredictionTime
        );

        // Aim towards the predicted future position.
        return relativePosition +
            playerVelocity * interceptTime;
    }


    // =========================================================
    // WEAPONS
    // =========================================================

    private void TryFire()
    {
        if (target == null ||
            enemyProjectilePrefab == null ||
            gunMounts.Length == 0)
        {
            return;
        }

        // Alternate between available guns.
        for (int i = 0; i < gunMounts.Length; i++)
        {
            int index =
                (nextGunIndex + i) % gunMounts.Length;

            GunMount gun = gunMounts[index];

            if (gun == null ||
                gun.pivot == null ||
                gun.firePoint == null)
            {
                continue;
            }

            float distance = ToroidalWorld.Distance(
                gun.firePoint.position,
                target.position
            );

            if (distance > weaponRange)
                continue;

            Vector2 predictedDirection =
                PredictAimDirection(
                    gun.firePoint.position
                );

            if (predictedDirection.sqrMagnitude < 0.001f)
                continue;

            float angleDifference = Vector2.Angle(
                gun.firePoint.right,
                predictedDirection
            );

            // Fire only when accurately aimed.
            if (angleDifference > aimTolerance)
                continue;

            Projectile projectile = Instantiate(
                enemyProjectilePrefab,
                gun.firePoint.position,
                gun.firePoint.rotation,
                projectileParent
            );

            projectile.Initialize(
                gun.firePoint.right,
                Projectile.Faction.Enemy
            );

            nextGunIndex =
                (index + 1) % gunMounts.Length;

            fireTimer = firingInterval;

            // Fire one gun per interval.
            return;
        }
    }


    // =========================================================
    // PLAYER REFERENCES
    // =========================================================

    private void FindPlayer()
    {
        targetSearchTimer -= Time.deltaTime;

        if (targetSearchTimer > 0f)
            return;

        targetSearchTimer = 0.5f;

        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            target = playerObject.transform;
        }
    }


    private Vector2 GetPlayerVelocity()
    {
        if (target == null)
            return Vector2.zero;

        if (cachedTarget != target ||
            playerController == null)
        {
            cachedTarget = target;

            playerController =
                target.GetComponentInParent<PlayerController>();
        }

        return playerController != null
            ? playerController.GetVelocity()
            : Vector2.zero;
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

        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            transform.position,
            preferredDistance
        );

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            minimumDistance
        );

        if (Application.isPlaying &&
            currentState == SentinelState.Patrol)
        {
            Gizmos.color = Color.cyan;

            Gizmos.DrawWireSphere(
                patrolWaypoint,
                0.15f
            );
        }
    }
}