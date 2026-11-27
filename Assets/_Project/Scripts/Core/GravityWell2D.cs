using System.Collections.Generic;
using UnityEngine;

public class GravityWell2D : MonoBehaviour
{
    // ============================================================
    // GRAVITY SETTINGS
    // ============================================================

    [Header("Gravity")]

    [Tooltip("Game-scaled gravitational constant.")]
    [SerializeField] private float gravityConstant = 1f;

    [Tooltip("Mass of the planet.")]
    [SerializeField] private float planetMass = 25f;

    [Tooltip("Maximum distance at which gravity acts.")]
    [SerializeField] private float gravityRadius = 8f;

    [Tooltip(
        "Stops inverse-square gravity becoming excessively strong near the center."
    )]
    [SerializeField] private float minimumDistance = 1f;


    // ============================================================
    // DEBUG
    // ============================================================

    [Header("Debug")]

    [SerializeField] private bool drawGravityRadius = true;


    // ============================================================
    // DUPLICATE PROTECTION
    // ============================================================

    private readonly HashSet<PlayerController>
        affectedPlayers =
            new HashSet<PlayerController>();


    private readonly HashSet<Projectile>
        affectedProjectiles =
            new HashSet<Projectile>();


    private readonly HashSet<BaseEnemy>
        affectedEnemies =
            new HashSet<BaseEnemy>();


    // ============================================================
    // PHYSICS
    // ============================================================

    private void FixedUpdate()
    {
        affectedPlayers.Clear();

        affectedProjectiles.Clear();

        affectedEnemies.Clear();


        Collider2D[] colliders =
            Physics2D.OverlapCircleAll(
                transform.position,
                gravityRadius
            );


        foreach (Collider2D collider
                 in colliders)
        {
            ApplyToPlayer(
                collider
            );


            ApplyToProjectile(
                collider
            );


            ApplyToEnemy(
                collider
            );
        }
    }


    // ============================================================
    // PLAYER
    // ============================================================

    private void ApplyToPlayer(
        Collider2D collider)
    {
        PlayerController player =
            collider.GetComponentInParent<PlayerController>();


        if (player == null)
            return;


        if (!affectedPlayers.Add(player))
            return;


        Vector2 force =
            CalculateGravityForce(
                player.transform.position,
                player.GetMass()
            );


        player.AddExternalForce(
            force
        );
    }


    // ============================================================
    // PROJECTILE
    // ============================================================

    private void ApplyToProjectile(
        Collider2D collider)
    {
        Projectile projectile =
            collider.GetComponentInParent<Projectile>();


        if (projectile == null)
            return;


        if (!affectedProjectiles.Add(projectile))
            return;


        Vector2 force =
            CalculateGravityForce(
                projectile.transform.position,
                projectile.GetMass()
            );


        projectile.AddExternalForce(
            force
        );
    }


    // ============================================================
    // ENEMIES
    // ============================================================

    private void ApplyToEnemy(
        Collider2D collider)
    {
        BaseEnemy enemy =
            collider.GetComponentInParent<BaseEnemy>();


        if (enemy == null)
            return;


        if (!affectedEnemies.Add(enemy))
            return;


        /*
         * BaseEnemy owns the enemy-side inverse-square
         * gravity calculation.
         *
         * Every enemy derived from BaseEnemy now gets
         * this behaviour automatically.
         */
        enemy.ApplyInverseSquareGravity(
            transform.position,
            planetMass,
            gravityConstant,
            minimumDistance
        );
    }


    // ============================================================
    // PLAYER / PROJECTILE GRAVITY
    // ============================================================

    private Vector2 CalculateGravityForce(
        Vector2 objectPosition,
        float objectMass)
    {
        Vector2 displacement =
            (Vector2)transform.position -
            objectPosition;


        float distance =
            displacement.magnitude;


        if (distance <= 0.0001f)
        {
            return Vector2.zero;
        }


        Vector2 gravityDirection =
            displacement /
            distance;


        float safeDistance =
            Mathf.Max(
                distance,
                minimumDistance
            );


        /*
         *           G M m
         *     F = ----------
         *             r²
         */
        float forceMagnitude =
            gravityConstant *
            planetMass *
            objectMass /
            (
                safeDistance *
                safeDistance
            );


        return
            gravityDirection *
            forceMagnitude;
    }


    // ============================================================
    // DEBUG
    // ============================================================

    private void OnDrawGizmosSelected()
    {
        if (!drawGravityRadius)
            return;


        // Gravity influence radius.
        Gizmos.DrawWireSphere(
            transform.position,
            gravityRadius
        );


        // Minimum-distance gravity clamp.
        Gizmos.DrawWireSphere(
            transform.position,
            minimumDistance
        );
    }
}