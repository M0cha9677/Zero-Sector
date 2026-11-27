using System.Collections.Generic;
using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    // Individual member of an encounter.
    [System.Serializable]
    public class SpawnMember
    {
        public GameObject prefab;

        // Position relative to the group's spawn centre.
        public Vector2 offset;

        [Tooltip("Approximate world-space radius of this enemy.")]
        [Min(0f)]
        public float clearanceRadius = 0.25f;
    }

    // An encounter can contain one enemy or an entire group.
    [System.Serializable]
    public class SpawnEncounter
    {
        public string encounterName;

        [Min(0f)]
        public float spawnWeight = 1f;

        [Min(0)]
        public int minimumSector = 0;

        [Tooltip("Automatically assign Chasers to the leader in this group.")]
        public bool linkChaserFormation;

        public SpawnMember[] members;
    }


    [Header("Encounters")]
    [SerializeField] private SpawnEncounter[] encounters;
    [SerializeField] private Transform enemyParent;


    [Header("Spawn Area")]
    [SerializeField] private Transform spawnAreaCenter;
    [SerializeField] private Vector2 spawnAreaSize = new Vector2(40f, 40f);


    [Header("Spawn Rules")]
    [Min(0f)]
    [SerializeField] private float offscreenPadding = 0.05f;

    [Min(0f)]
    [SerializeField] private float minimumEnemySpacing = 1.5f;

    [Min(1)]
    [SerializeField] private int maxSpawnAttempts = 50;

    [Tooltip("Layers containing planets, asteroids and other obstacles.")]
    [SerializeField] private LayerMask blockingLayers;


    [Header("Sector Scaling")]
    [Min(0)]
    [SerializeField] private int startingEnemyCount = 2;

    [Min(0)]
    [SerializeField] private int maxEnemiesPerSector = 20;


    [Header("References")]
    [SerializeField] private Camera gameplayCamera;


    [Header("Settings")]
    [SerializeField] private bool activated = true;


    private void Awake()
    {
        if (gameplayCamera == null)
            gameplayCamera = Camera.main;

        if (spawnAreaCenter == null)
            spawnAreaCenter = transform;
    }


    // =========================================================
    // SECTOR SPAWNING
    // =========================================================

    public void SpawnSector(int sectorIndex)
    {
        if (!CanSpawn())
            return;

        int remainingBudget = Mathf.Clamp(
            startingEnemyCount + sectorIndex,
            0,
            maxEnemiesPerSector
        );

        List<Vector2> spawnedPositions = GetExistingEnemyPositions();

        Physics2D.SyncTransforms();

        while (remainingBudget > 0)
        {
            List<SpawnEncounter> availableEncounters =
                GetAvailableEncounters(sectorIndex, remainingBudget);

            bool spawned = false;

            // If one encounter cannot fit, try another.
            while (availableEncounters.Count > 0)
            {
                SpawnEncounter encounter =
                    SelectWeightedEncounter(availableEncounters);

                if (encounter == null)
                    break;

                if (TrySpawnEncounter(encounter, spawnedPositions))
                {
                    remainingBudget -= encounter.members.Length;
                    spawned = true;
                    break;
                }

                availableEncounters.Remove(encounter);
            }

            // Prevent an infinite loop if no valid spawn exists.
            if (!spawned)
            {
                Debug.LogWarning(
                    $"SpawnManager: Could not spend remaining enemy budget of {remainingBudget}."
                );

                break;
            }
        }
    }


    // =========================================================
    // MANUAL ENCOUNTER SPAWNING
    // =========================================================

    // Allows other systems to request a specific encounter by name.
    public bool SpawnGroup(string encounterName)
    {
        if (!CanSpawn())
            return false;

        foreach (SpawnEncounter encounter in encounters)
        {
            if (encounter == null)
                continue;

            if (encounter.encounterName != encounterName)
                continue;

            if (!IsValidEncounter(encounter))
                return false;

            Physics2D.SyncTransforms();

            return TrySpawnEncounter(
                encounter,
                GetExistingEnemyPositions()
            );
        }

        Debug.LogWarning(
            $"SpawnManager: Encounter '{encounterName}' was not found."
        );

        return false;
    }


    // =========================================================
    // ENCOUNTER SELECTION
    // =========================================================

    private List<SpawnEncounter> GetAvailableEncounters(
        int sectorIndex,
        int remainingBudget)
    {
        List<SpawnEncounter> available =
            new List<SpawnEncounter>();

        foreach (SpawnEncounter encounter in encounters)
        {
            if (!IsValidEncounter(encounter))
                continue;

            if (encounter.spawnWeight <= 0f)
                continue;

            // Encounter has not been unlocked yet.
            if (sectorIndex < encounter.minimumSector)
                continue;

            // Do not exceed the remaining enemy budget.
            if (encounter.members.Length > remainingBudget)
                continue;

            available.Add(encounter);
        }

        return available;
    }


    private SpawnEncounter SelectWeightedEncounter(
        List<SpawnEncounter> available)
    {
        float totalWeight = 0f;

        foreach (SpawnEncounter encounter in available)
        {
            totalWeight += encounter.spawnWeight;
        }

        if (totalWeight <= 0f)
            return null;

        // Encounters with larger weights have a greater chance.
        float randomWeight = Random.Range(0f, totalWeight);

        foreach (SpawnEncounter encounter in available)
        {
            randomWeight -= encounter.spawnWeight;

            if (randomWeight <= 0f)
                return encounter;
        }

        return available[available.Count - 1];
    }


    private bool IsValidEncounter(SpawnEncounter encounter)
    {
        if (encounter == null ||
            encounter.members == null ||
            encounter.members.Length == 0)
        {
            return false;
        }

        foreach (SpawnMember member in encounter.members)
        {
            if (member == null || member.prefab == null)
                return false;
        }

        if (encounter.linkChaserFormation)
        {
            int leaderCount = 0;
            int followerCount = 0;

            foreach (SpawnMember member in encounter.members)
            {
                if (member.prefab.GetComponent<ChaserLeaderEnemy>() != null)
                {
                    leaderCount++;
                }
                else if (member.prefab.GetComponent<ChaserEnemy>() != null)
                {
                    followerCount++;
                }
            }

            // A linked formation requires exactly one leader.
            if (leaderCount != 1 || followerCount == 0)
                return false;
        }

        return true;
    }


    // =========================================================
    // SPAWN ENCOUNTER
    // =========================================================

    private bool TrySpawnEncounter(
        SpawnEncounter encounter,
        List<Vector2> existingPositions)
    {
        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            Vector2 groupCenter = GetRandomPointInSpawnArea();

            List<Vector2> memberPositions =
                new List<Vector2>();

            bool validGroup = true;

            foreach (SpawnMember member in encounter.members)
            {
                Vector2 candidate = groupCenter + member.offset;

                if (!IsValidSpawnPosition(
                    candidate,
                    member.clearanceRadius,
                    existingPositions))
                {
                    validGroup = false;
                    break;
                }

                memberPositions.Add(candidate);
            }

            // Reject the entire group if any member cannot spawn.
            if (!validGroup)
                continue;

            // Ensure members of this group aren't overlapping.
            if (!HasValidGroupSpacing(encounter, memberPositions))
                continue;

            SpawnMembers(
                encounter,
                memberPositions,
                existingPositions
            );

            return true;
        }

        return false;
    }


    private void SpawnMembers(
        SpawnEncounter encounter,
        List<Vector2> memberPositions,
        List<Vector2> existingPositions)
    {
        List<GameObject> spawnedObjects =
            new List<GameObject>();

        for (int i = 0; i < encounter.members.Length; i++)
        {
            GameObject enemy = Instantiate(
                encounter.members[i].prefab,
                memberPositions[i],
                Quaternion.identity,
                enemyParent
            );

            spawnedObjects.Add(enemy);
            existingPositions.Add(memberPositions[i]);
        }

        if (encounter.linkChaserFormation)
        {
            LinkFormation(encounter, spawnedObjects);
        }
    }


    // =========================================================
    // FORMATION LINKING
    // =========================================================

    private void LinkFormation(
        SpawnEncounter encounter,
        List<GameObject> spawnedObjects)
    {
        ChaserLeaderEnemy leader = null;
        int leaderIndex = -1;

        // Find the leader inside this particular encounter.
        for (int i = 0; i < spawnedObjects.Count; i++)
        {
            leader = spawnedObjects[i]
                .GetComponent<ChaserLeaderEnemy>();

            if (leader != null)
            {
                leaderIndex = i;
                break;
            }
        }

        if (leader == null)
            return;

        leader.BeginSpawnedFormation();

        // Assign each Chaser its exact position relative to the leader.
        for (int i = 0; i < spawnedObjects.Count; i++)
        {
            if (i == leaderIndex)
                continue;

            ChaserEnemy follower = spawnedObjects[i]
                .GetComponent<ChaserEnemy>();

            if (follower == null || follower is ChaserLeaderEnemy)
                continue;

            Vector2 formationOffset =
                encounter.members[i].offset -
                encounter.members[leaderIndex].offset;

            leader.AddSpawnedFollower(
                follower,
                formationOffset
            );
        }
    }


    // =========================================================
    // SPAWN VALIDATION
    // =========================================================

    private bool IsValidSpawnPosition(
        Vector2 position,
        float radius,
        List<Vector2> existingPositions)
    {
        if (!IsInsideSpawnArea(position, radius))
            return false;

        if (IsInsideCameraView(position, radius))
            return false;

        if (!HasEnoughSpacing(position, existingPositions))
            return false;

        // Prevent spawning inside environmental obstacles.
        if (Physics2D.OverlapCircle(
            position,
            radius,
            blockingLayers) != null)
        {
            return false;
        }

        return true;
    }


    private bool IsInsideSpawnArea(Vector2 position, float radius)
    {
        Vector2 center = spawnAreaCenter.position;
        Vector2 halfSize = spawnAreaSize * 0.5f;

        return
            position.x - radius >= center.x - halfSize.x &&
            position.x + radius <= center.x + halfSize.x &&
            position.y - radius >= center.y - halfSize.y &&
            position.y + radius <= center.y + halfSize.y;
    }


    private bool IsInsideCameraView(
        Vector2 worldPosition,
        float radius)
    {
        Vector3 viewportPosition =
            gameplayCamera.WorldToViewportPoint(worldPosition);

        float cameraHeight =
            gameplayCamera.orthographicSize * 2f;

        float cameraWidth =
            cameraHeight * gameplayCamera.aspect;

        // Account for enemy size, not just its centre.
        float horizontalPadding =
            offscreenPadding + radius / cameraWidth;

        float verticalPadding =
            offscreenPadding + radius / cameraHeight;

        return
            viewportPosition.z > 0f &&
            viewportPosition.x >= -horizontalPadding &&
            viewportPosition.x <= 1f + horizontalPadding &&
            viewportPosition.y >= -verticalPadding &&
            viewportPosition.y <= 1f + verticalPadding;
    }


    private bool HasEnoughSpacing(
        Vector2 candidate,
        List<Vector2> existingPositions)
    {
        foreach (Vector2 position in existingPositions)
        {
            if (Vector2.Distance(candidate, position) <
                minimumEnemySpacing)
            {
                return false;
            }
        }

        return true;
    }


    private bool HasValidGroupSpacing(
        SpawnEncounter encounter,
        List<Vector2> positions)
    {
        for (int i = 0; i < positions.Count; i++)
        {
            for (int j = i + 1; j < positions.Count; j++)
            {
                float requiredDistance =
                    encounter.members[i].clearanceRadius +
                    encounter.members[j].clearanceRadius;

                if (Vector2.Distance(
                    positions[i],
                    positions[j]) < requiredDistance)
                {
                    return false;
                }
            }
        }

        return true;
    }


    // =========================================================
    // HELPERS
    // =========================================================

    private Vector2 GetRandomPointInSpawnArea()
    {
        Vector2 center = spawnAreaCenter.position;
        Vector2 halfSize = spawnAreaSize * 0.5f;

        return new Vector2(
            Random.Range(
                center.x - halfSize.x,
                center.x + halfSize.x
            ),
            Random.Range(
                center.y - halfSize.y,
                center.y + halfSize.y
            )
        );
    }


    private List<Vector2> GetExistingEnemyPositions()
    {
        List<Vector2> positions = new List<Vector2>();

        if (enemyParent == null)
            return positions;

        BaseEnemy[] enemies =
            enemyParent.GetComponentsInChildren<BaseEnemy>();

        foreach (BaseEnemy enemy in enemies)
        {
            positions.Add(enemy.transform.position);
        }

        return positions;
    }


    private bool CanSpawn()
    {
        if (!activated)
            return false;

        if (gameplayCamera == null)
            gameplayCamera = Camera.main;

        if (spawnAreaCenter == null)
            spawnAreaCenter = transform;

        if (gameplayCamera == null ||
            !gameplayCamera.orthographic)
        {
            Debug.LogWarning(
                "SpawnManager requires an orthographic gameplay camera."
            );

            return false;
        }

        return encounters != null && encounters.Length > 0;
    }


    // =========================================================
    // DEBUG
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Vector3 center = spawnAreaCenter != null
            ? spawnAreaCenter.position
            : transform.position;

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireCube(
            center,
            new Vector3(
                spawnAreaSize.x,
                spawnAreaSize.y,
                0f
            )
        );
    }
}