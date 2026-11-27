using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour
{
    // ============================================================
    // PROJECTILE SETTINGS
    // ============================================================

    [Header("Projectile")]

    [SerializeField] private float mass = 0.25f;

    [Tooltip("Initial velocity added when the projectile is fired.")]
    [SerializeField] private float launchSpeed = 14f;

    [SerializeField] private float lifetime = 3f;

    [SerializeField] private int damage = 1;


    // ============================================================
    // PHYSICS
    // ============================================================

    [Header("Physics")]

    [Tooltip("Maximum acceleration caused by external forces such as gravity.")]
    [SerializeField] private float maxAcceleration = 20f;

    [Tooltip("Maximum projectile speed.")]
    [SerializeField] private float maxSpeed = 20f;


    // ============================================================
    // STATE
    // ============================================================

    private Rigidbody2D rb;

    private Vector2 velocity;
    private Vector2 acceleration;

    private Vector2 netForce;
    private Vector2 pendingExternalForce;

    private bool initialized;


    // ============================================================
    // INITIALIZATION
    // ============================================================

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        rb.bodyType =
            RigidbodyType2D.Kinematic;

        rb.gravityScale =
            0f;

        rb.useFullKinematicContacts =
            true;
    }


    private void Start()
    {
        Destroy(
            gameObject,
            lifetime
        );
    }


    public void Initialize(
        Vector2 direction)
    {
        if (direction.sqrMagnitude <= 0.001f)
        {
            direction =
                Vector2.up;
        }


        direction.Normalize();


        velocity =
            direction *
            launchSpeed;


        /*
         * Rotate projectile to face travel direction.
         *
         * If your projectile sprite points UP by default,
         * this is correct.
         */
        float angle =
            Mathf.Atan2(
                direction.y,
                direction.x
            ) *
            Mathf.Rad2Deg -
            90f;


        transform.rotation =
            Quaternion.Euler(
                0f,
                0f,
                angle
            );


        initialized =
            true;
    }


    // ============================================================
    // PHYSICS UPDATE
    // ============================================================

    private void FixedUpdate()
    {
        if (!initialized)
            return;


        float deltaTime =
            Time.fixedDeltaTime;


        netForce =
            pendingExternalForce;


        pendingExternalForce =
            Vector2.zero;


        IntegratePhysics(
            deltaTime
        );
    }


    // ============================================================
    // EXTERNAL FORCE
    // ============================================================

    public void AddExternalForce(
        Vector2 force)
    {
        pendingExternalForce +=
            force;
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


        // F = ma
        acceleration =
            netForce /
            safeMass;


        acceleration =
            Vector2.ClampMagnitude(
                acceleration,
                maxAcceleration
            );


        // v = v + aΔt
        velocity +=
            acceleration *
            deltaTime;


        velocity =
            Vector2.ClampMagnitude(
                velocity,
                maxSpeed
            );


        // x = x + vΔt
        Vector2 newPosition =
            rb.position +
            velocity *
            deltaTime;


        rb.MovePosition(
            newPosition
        );
    }


    // ============================================================
    // COLLISION
    // ============================================================

    private void OnTriggerEnter2D(
        Collider2D other)
    {
        BaseEnemy enemy =
            other.GetComponentInParent<BaseEnemy>();


        if (enemy == null)
            return;


        enemy.TakeDamage(
            damage
        );


        Destroy(
            gameObject
        );
    }


    // ============================================================
    // PHYSICS DATA
    // ============================================================

    public Vector2 GetVelocity()
    {
        return velocity;
    }


    public float GetMass()
    {
        return mass;
    }
}