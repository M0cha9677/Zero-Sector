using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    // ============================================================
    // REFERENCES
    // ============================================================

    [Header("References")]
    [SerializeField] private Transform visual;
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform projectileParent;


    // ============================================================
    // MOVEMENT PHYSICS
    // ============================================================

    [Header("Movement Physics")]

    [Tooltip("Mass of the player's ship.")]
    [SerializeField] private float mass = 1f;

    [Tooltip("Force produced by the ship's engines.")]
    [SerializeField] private float thrustForce = 5f;

    [Tooltip("Initial movement speed when the level begins.")]
    [SerializeField] private float initialSpeed = 1.5f;

    [Tooltip("Maximum acceleration the ship can experience.")]
    [SerializeField] private float maxAcceleration = 8f;

    [Tooltip("Maximum velocity magnitude of the ship.")]
    [SerializeField] private float maxSpeed = 8f;


    // ============================================================
    // PHYSICS STATE
    // ============================================================

    private Vector2 velocity;
    private Vector2 acceleration;
    private Vector2 momentum;

    private Vector2 netForce;

    /*
     * External forces such as gravity wells are stored here
     * until the next FixedUpdate.
     */
    private Vector2 pendingExternalForce;


    // ============================================================
    // COMPONENTS
    // ============================================================

    private PlayerStats stats;
    private Rigidbody2D rb;

    public bool IsThrusting => moveInput.sqrMagnitude > 0.001f;


    // ============================================================
    // INPUT
    // ============================================================

    private Vector2 moveInput;

    /*
     * Default direction gives the ship an initial direction
     * when the level begins.
     */
    private Vector2 moveDirection =
        Vector2.down;


    // ============================================================
    // COOLDOWNS
    // ============================================================

    private float fireCooldownTimer;
    private float dashCooldownTimer;


    // ============================================================
    // INITIALIZATION
    // ============================================================

    private void Awake()
    {
        rb =
            GetComponent<Rigidbody2D>();

        stats =
            GetComponent<PlayerStats>();


        
        rb.bodyType =
            RigidbodyType2D.Kinematic;

        rb.gravityScale =
            0f;

        rb.useFullKinematicContacts =
            true;
    }


    private void Start()
    {
        /*
         * Give the ship an initial velocity so it starts
         * drifting immediately.
         */
        velocity =
            moveDirection.normalized *
            initialSpeed;


        UpdateMomentum();


        RotateVisual(
            moveDirection
        );
    }


    // ============================================================
    // INPUT
    // ============================================================

    public void OnMove(
        InputAction.CallbackContext context)
    {
        Vector2 rawInput =
            context.ReadValue<Vector2>();


        /*
         * Round input so keyboard/controller directions
         * behave consistently.
         */
        moveInput =
            new Vector2(
                Mathf.Round(rawInput.x),
                Mathf.Round(rawInput.y)
            );


        if (moveInput.sqrMagnitude > 0.001f)
        {
            moveDirection =
                moveInput.normalized;
        }
    }


    public void OnFire(InputAction.CallbackContext context)
    {

        

        if (!context.performed)
            return;

        Shoot();


        fireCooldownTimer =
            stats.FireCooldown;
    }


    public void OnDash(
        InputAction.CallbackContext context)
    {
        if (!context.performed)
            return;


        if (dashCooldownTimer > 0f)
            return;


        Dash();
    }


    // ============================================================
    // UPDATE
    // ============================================================

    private void Update()
    {
        if (moveInput.sqrMagnitude > 0.001f)
        {
            RotateVisual(
                moveInput.normalized
            );
        }


        if (fireCooldownTimer > 0f)
        {
            fireCooldownTimer -=
                Time.deltaTime;
        }


        if (dashCooldownTimer > 0f)
        {
            dashCooldownTimer -=
                Time.deltaTime;
        }
    }


    // ============================================================
    // PHYSICS UPDATE
    // ============================================================

    private void FixedUpdate()
    {
        float deltaTime =
            Time.fixedDeltaTime;


        /*
         * Start with any forces added by external objects,
         * such as planets.
         */
        netForce =
            pendingExternalForce;


        pendingExternalForce =
            Vector2.zero;


        CalculateThrust();


        IntegratePhysics(
            deltaTime
        );
    }


    // ============================================================
    // THRUST
    // ============================================================

    private void CalculateThrust()
    {
        if (moveInput.sqrMagnitude <= 0.001f)
            return;


        /*
         * Player input controls THRUST,
         * not velocity.
         */
        Vector2 thrust =
            moveInput.normalized *
            thrustForce;


        AddForce(
            thrust
        );
    }


    // ============================================================
    // FORCE
    // ============================================================

    private void AddForce(
        Vector2 force)
    {
        netForce += force;
    }


    /*
     * Used by planets, gravity wells, explosions,
     * tractor beams, etc.
     */
    public void AddExternalForce(
        Vector2 force)
    {
        pendingExternalForce += force;
    }


    // ============================================================
    // IMPULSE
    // ============================================================

    public void ApplyImpulse(
        Vector2 impulse)
    {
        float safeMass =
            Mathf.Max(
                mass,
                0.001f
            );


        /*
         * Impulse:
         *
         * J = Δp
         *
         * Δv = J / m
         */
        velocity +=
            impulse /
            safeMass;


        /*
         * Even impulses respect our gameplay speed limit.
         */
        velocity =
            Vector2.ClampMagnitude(
                velocity,
                maxSpeed
            );


        UpdateMomentum();
    }


    // ============================================================
    // PHYSICS INTEGRATION
    // ============================================================

    private void IntegratePhysics(
        float deltaTime)
    {
        float safeMass =
            Mathf.Max(
                mass,
                0.001f
            );


        // --------------------------------------------------------
        // ACCELERATION
        // --------------------------------------------------------
        //
        // F = ma
        //
        // a = F / m
        // --------------------------------------------------------

        acceleration =
            netForce /
            safeMass;


        /*
         * Safety/gameplay acceleration limit.
         *
         * This is especially important once several forces
         * can affect the ship simultaneously.
         */
        acceleration =
            Vector2.ClampMagnitude(
                acceleration,
                maxAcceleration
            );


        // --------------------------------------------------------
        // VELOCITY
        // --------------------------------------------------------
        //
        // v(new) = v(old) + aΔt
        // --------------------------------------------------------

        velocity +=
            acceleration *
            deltaTime;


        /*
         * Maximum ship speed.
         *
         * The ship still has inertia and momentum,
         * but thrust cannot accelerate it forever.
         */
        velocity =
            Vector2.ClampMagnitude(
                velocity,
                maxSpeed
            );


        // --------------------------------------------------------
        // MOMENTUM
        // --------------------------------------------------------
        //
        // p = mv
        // --------------------------------------------------------

        UpdateMomentum();


        // --------------------------------------------------------
        // POSITION
        // --------------------------------------------------------
        //
        // x(new) = x(old) + vΔt
        // --------------------------------------------------------

        Vector2 newPosition =
            rb.position +
            velocity *
            deltaTime;


        rb.MovePosition(
            newPosition
        );
    }


    // ============================================================
    // MOMENTUM
    // ============================================================

    private void UpdateMomentum()
    {
        momentum =
            mass *
            velocity;
    }


    // ============================================================
    // DASH
    // ============================================================

    private void Dash()
    {
        Vector2 dashDirection;


        if (moveInput.sqrMagnitude > 0.001f)
        {
            dashDirection =
                moveInput.normalized;
        }
        else
        {
            dashDirection =
                moveDirection.normalized;
        }


        /*
         * Dash is an impulse rather than directly replacing
         * the player's velocity.
         */
        Vector2 dashImpulse =
            dashDirection *
            stats.DashSpeed *
            mass;


        ApplyImpulse(
            dashImpulse
        );


        dashCooldownTimer =
            stats.DashCooldown;
    }


    // ============================================================
    // SHOOTING
    // ============================================================

    private void Shoot()
    {
    
        // ============================================================
        // AIM
        // ============================================================

        Vector2 mouseScreenPosition =
            Mouse.current.position.ReadValue();


        Vector3 mouseWorldPosition =
            Camera.main.ScreenToWorldPoint(
                mouseScreenPosition
            );


        Vector2 shootDirection =
            (
                (Vector2)mouseWorldPosition -
                (Vector2)firePoint.position
            ).normalized;


        // ============================================================
        // SPAWN
        // ============================================================

        GameObject projectileObject =
            Instantiate(
                bulletPrefab,
                firePoint.position,
                Quaternion.identity,
                projectileParent
            );




        // ============================================================
        // PROJECTILE COMPONENT
        // ============================================================

        Projectile projectile =
            projectileObject
            .GetComponent<Projectile>();




        projectile.Initialize(
            shootDirection
        );


    }


    // ============================================================
    // VISUAL ROTATION
    // ============================================================

    private void RotateVisual(
        Vector2 direction)
    {
        if (direction.sqrMagnitude <= 0.001f)
            return;


        float angle =
            Mathf.Atan2(
                direction.y,
                direction.x
            ) *
            Mathf.Rad2Deg;


        Quaternion rotation =
            Quaternion.Euler(
                0f,
                0f,
                angle + 90f
            );


        if (visual != null)
        {
            visual.rotation =
                rotation;
        }


        if (firePoint != null)
        {
            firePoint.rotation =
                rotation;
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


    public float GetMass()
    {
        return mass;
    }


    public float GetMaxSpeed()
    {
        return maxSpeed;
    }
}