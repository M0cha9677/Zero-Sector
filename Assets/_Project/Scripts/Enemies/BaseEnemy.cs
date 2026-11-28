using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public abstract class BaseEnemy : MonoBehaviour
{
    // ============================================================
    // STATS
    // ============================================================

    [Header("Enemy Stats")]

    [SerializeField] protected int maxHealth = 3;

    [SerializeField] protected int contactDamage = 1;

    [SerializeField] protected float damageCooldown = 0.5f;

    [SerializeField] protected int scoreValue = 100;


    // ============================================================
    // SHARED PHYSICS
    // ============================================================

    [Header("Enemy Physics")]

    [Tooltip("Mass used for gravity and other external forces.")]
    [SerializeField] protected float physicsMass = 2f;


    // ============================================================
    // REFERENCES
    // ============================================================

    [Header("References")]

    [SerializeField] protected Transform visual;

    [SerializeField] protected Transform target;

    [SerializeField] protected GameObject explosionPrefab;


    // ============================================================
    // HIT FLASH
    // ============================================================

    [Header("Hit Flash")]

    [SerializeField] private float hitFlashDuration = 0.08f;

    [SerializeField] private Color hitFlashColor = Color.white;


    // ============================================================
    // RUNTIME
    // ============================================================

    protected Rigidbody2D rb;

    protected int currentHealth;

    protected float damageTimer;


    private SpriteRenderer spriteRenderer;

    private Color normalColor;

    private float hitFlashTimer;


    // ============================================================
    // EXTERNAL PHYSICS
    // ============================================================

    /*
     * External forces are stored here until the enemy's
     * movement script consumes them during FixedUpdate.
     *
     * Examples:
     *
     * - gravity
     * - explosions
     * - knockback
     * - tractor beams
     */
    private Vector2 pendingExternalForce;


    // ============================================================
    // INITIALIZATION
    // ============================================================

    protected virtual void Awake()
    {
        rb =
            GetComponent<Rigidbody2D>();


        currentHealth =
            maxHealth;


        if (visual != null)
        {
            spriteRenderer =
                visual.GetComponent<SpriteRenderer>();
        }


        if (spriteRenderer == null)
        {
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>();
        }


        if (spriteRenderer != null)
        {
            normalColor =
                spriteRenderer.color;
        }
    }


    protected virtual void Start()
    {
        FindTarget();
    }


    // ============================================================
    // UPDATE
    // ============================================================

    protected virtual void Update()
    {
        if (damageTimer > 0f)
        {
            damageTimer -=
                Time.deltaTime;
        }


        UpdateHitFlash();


        HandleBehaviour();
    }


    /*
     * Derived enemy types implement their AI here.
     */
    protected abstract void HandleBehaviour();


    /*
     * Derived moving enemies can override this.
     */
    protected virtual void FixedUpdate()
    {
    }


    // ============================================================
    // TARGET
    // ============================================================

    protected virtual void FindTarget()
    {
        if (target != null)
            return;


        PlayerController player =
            FindAnyObjectByType<PlayerController>();


        if (player != null)
        {
            target =
                player.transform;
        }
    }


    // ============================================================
    // DAMAGE
    // ============================================================

    public virtual void TakeDamage(
        int damage)
    {
        if (damage <= 0)
            return;


        currentHealth -=
            damage;


        FlashHit();


        if (currentHealth <= 0)
        {
            Die();
        }
    }


    protected virtual void Die()
    {
        if (explosionPrefab != null)
        {
            Instantiate(
                explosionPrefab,
                transform.position,
                Quaternion.identity
            );
        }

        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddScore(scoreValue);
        }


        Destroy(
            gameObject
        );
    }


    // ============================================================
    // HIT FLASH
    // ============================================================

    private void FlashHit()
    {
        if (spriteRenderer == null)
            return;


        spriteRenderer.color =
            hitFlashColor;


        hitFlashTimer =
            hitFlashDuration;
    }


    private void UpdateHitFlash()
    {
        if (spriteRenderer == null)
            return;


        if (hitFlashTimer <= 0f)
            return;


        hitFlashTimer -=
            Time.deltaTime;


        if (hitFlashTimer <= 0f)
        {
            spriteRenderer.color =
                normalColor;
        }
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


    /*
     * Moving enemy classes call this at the beginning
     * of FixedUpdate.
     *
     * The force is returned and then cleared.
     */
    protected Vector2 ConsumeExternalForces()
    {
        Vector2 force =
            pendingExternalForce;


        pendingExternalForce =
            Vector2.zero;


        return force;
    }


    // ============================================================
    // INVERSE-SQUARE GRAVITY
    // ============================================================

    public void ApplyInverseSquareGravity(
        Vector2 gravitySourcePosition,
        float gravitySourceMass,
        float gravityConstant,
        float minimumDistance)
    {
        /*
         * Vector pointing from the enemy toward
         * the gravity source.
         */
        Vector2 displacement =
            gravitySourcePosition -
            (Vector2)transform.position;


        float distance =
            displacement.magnitude;


        if (distance <= 0.0001f)
            return;


        Vector2 gravityDirection =
            displacement /
            distance;


        /*
         * Prevent the denominator from approaching zero.
         */
        float safeDistance =
            Mathf.Max(
                distance,
                minimumDistance
            );


        /*
         * Newton's Law of Universal Gravitation:
         *
         *           G M m
         *     F = ----------
         *             r²
         *
         * G = gravityConstant
         * M = gravity source mass
         * m = enemy mass
         */
        float gravityForceMagnitude =
            gravityConstant *
            gravitySourceMass *
            physicsMass /
            (
                safeDistance *
                safeDistance
            );


        Vector2 gravityForce =
            gravityDirection *
            gravityForceMagnitude;


        AddExternalForce(
            gravityForce
        );
    }


    // ============================================================
    // DEFAULT PLAYER COLLISION
    // ============================================================

    protected virtual void OnCollisionEnter2D(
        Collision2D collision)
    {
        PlayerHealth playerHealth =
            collision.gameObject
            .GetComponentInParent<PlayerHealth>();


        if (playerHealth == null)
            return;


        if (damageTimer > 0f)
            return;


        playerHealth.TakeDamage(
            contactDamage
        );


        damageTimer =
            damageCooldown;
    }


    // ============================================================
    // PUBLIC DATA
    // ============================================================

    public float GetMass()
    {
        return physicsMass;
    }


    public int GetCurrentHealth()
    {
        return currentHealth;
    }


    public int GetMaxHealth()
    {
        return maxHealth;
    }


    public int GetScoreValue()
    {
        return scoreValue;
    }
}