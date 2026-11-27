using System.Collections.Generic;
using UnityEngine;

public class ChaserLeaderEnemy : ChaserEnemy
{
    [Header("Leader Formation")]
    [SerializeField] private float recruitmentRadius = 5f;
    [SerializeField] private int maxFollowers = 4;

    [SerializeField]
    private Vector2[] formationOffsets =
    {
        new Vector2(-0.4f, -0.5f),
        new Vector2( 0.4f, -0.5f),

        new Vector2(-0.8f, -1.0f),
        new Vector2( 0.8f, -1.0f)
    };

    private readonly List<ChaserEnemy> followers =
        new List<ChaserEnemy>();

    private readonly List<Vector2> assignedOffsets =
        new List<Vector2>();

    private bool formationAssignedBySpawner;


    protected override void Start()
    {
        base.Start();

        // Only recruit nearby enemies if no formation was assigned.
        if (!formationAssignedBySpawner)
        {
            RecruitNearbyChasers();
        }
    }


    // =========================================================
    // SPAWNED FORMATIONS
    // =========================================================

    public void BeginSpawnedFormation()
    {
        formationAssignedBySpawner = true;
    }


    public void AddSpawnedFollower(
        ChaserEnemy follower,
        Vector2 localOffset)
    {
        if (follower == null ||
            follower == this ||
            follower is ChaserLeaderEnemy ||
            followers.Contains(follower) ||
            follower.IsInFormation)
        {
            return;
        }

        follower.JoinFormation(this, localOffset);

        followers.Add(follower);
        assignedOffsets.Add(localOffset);
    }


    // =========================================================
    // AUTOMATIC RECRUITMENT
    // =========================================================

    private void RecruitNearbyChasers()
    {
        Collider2D[] nearbyColliders =
            Physics2D.OverlapCircleAll(
                transform.position,
                recruitmentRadius
            );

        if (formationOffsets == null)
            return;

        int slotIndex = 0;

        foreach (Collider2D collider in nearbyColliders)
        {
            if (followers.Count >= maxFollowers ||
                slotIndex >= formationOffsets.Length)
            {
                break;
            }

            ChaserEnemy chaser =
                collider.GetComponentInParent<ChaserEnemy>();

            if (chaser == null ||
                chaser == this ||
                chaser is ChaserLeaderEnemy ||
                chaser.IsInFormation)
            {
                continue;
            }

            chaser.JoinFormation(
                this,
                formationOffsets[slotIndex]
            );

            followers.Add(chaser);
            assignedOffsets.Add(formationOffsets[slotIndex]);

            slotIndex++;
        }
    }


    // =========================================================
    // DEATH
    // =========================================================

    protected override void Die()
    {
        Vector2 leaderPosition = transform.position;

        // Release every surviving member of the formation.
        foreach (ChaserEnemy follower in followers)
        {
            if (follower == null)
                continue;

            follower.OnFormationLeaderDestroyed(
                leaderPosition
            );
        }

        followers.Clear();
        assignedOffsets.Clear();

        base.Die();
    }


    // =========================================================
    // DEBUG
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            recruitmentRadius
        );

        Gizmos.color = Color.cyan;

        if (Application.isPlaying)
        {
            foreach (Vector2 offset in assignedOffsets)
            {
                DrawFormationSlot(offset);
            }
        }
        else if (formationOffsets != null)
        {
            foreach (Vector2 offset in formationOffsets)
            {
                DrawFormationSlot(offset);
            }
        }
    }


    private void DrawFormationSlot(Vector2 offset)
    {
        Vector3 position =
            transform.position +
            transform.TransformDirection(offset);

        Gizmos.DrawWireSphere(position, 0.1f);
    }
}