using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour
{
    public enum Faction
    {
        Player,
        Enemy
    }

    [Header("Projectile")]
    [SerializeField] private Faction faction = Faction.Player;
    [SerializeField] private float mass = 0.25f;
    [SerializeField] private float launchSpeed = 14f;
    [SerializeField] private float lifetime = 3f;
    [SerializeField] private int damage = 1;

    [Header("Physics")]
    [SerializeField] private float maxAcceleration = 20f;
    [SerializeField] private float maxSpeed = 20f;

    private Rigidbody2D rb;

    private Vector2 velocity;
    private Vector2 acceleration;
    private Vector2 netForce;
    private Vector2 pendingExternalForce;

    private bool initialized;
    private bool hasHit;


    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.useFullKinematicContacts = true;
    }


    private void Start()
    {
        Destroy(gameObject, lifetime);
    }


    // Existing player shooting code remains compatible.
    public void Initialize(Vector2 direction)
    {
        Initialize(direction, faction);
    }


    public void Initialize(
        Vector2 direction,
        Faction projectileFaction)
    {
        faction = projectileFaction;

        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = Vector2.up;
        }

        direction.Normalize();

        velocity = direction * GetLaunchSpeed();

        float angle = Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg - 90f;

        transform.rotation = Quaternion.Euler(
            0f,
            0f,
            angle
        );

        initialized = true;
    }


    private void FixedUpdate()
    {
        if (!initialized || hasHit)
            return;

        float dt = Time.fixedDeltaTime;

        netForce = pendingExternalForce;

        pendingExternalForce = Vector2.zero;

        // F = ma
        acceleration = netForce /
            Mathf.Max(mass, 0.001f);

        acceleration = Vector2.ClampMagnitude(
            acceleration,
            maxAcceleration
        );

        // v = v + a * dt
        velocity += acceleration * dt;

        velocity = Vector2.ClampMagnitude(
            velocity,
            maxSpeed
        );

        // x = x + v * dt
        rb.MovePosition(
            rb.position + velocity * dt
        );
    }


    public void AddExternalForce(Vector2 force)
    {
        pendingExternalForce += force;
    }


    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!initialized || hasHit)
            return;

        if (faction == Faction.Player)
        {
            BaseEnemy enemy =
                other.GetComponentInParent<BaseEnemy>();

            if (enemy == null)
                return;

            hasHit = true;

            enemy.TakeDamage(damage);
        }
        else
        {
            PlayerHealth player =
                other.GetComponentInParent<PlayerHealth>();

            if (player == null)
                return;

            hasHit = true;

            player.TakeDamage(damage);
        }

        Destroy(gameObject);
    }


    public float GetLaunchSpeed()
    {
        return Mathf.Clamp(
            launchSpeed,
            0f,
            Mathf.Max(0f, maxSpeed)
        );
    }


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
        return mass * velocity;
    }


    public float GetMass()
    {
        return mass;
    }
}