using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Spawns health, ammunition, and armor across the accessible
/// NavMesh using area-weighted triangle sampling.
///
/// Maintains independent pickup limits and timers.
/// Provides additional ammunition between completed waves.
/// Prefers open areas while maintaining random spawn locations.
/// </summary>
public class PickupSpawner : MonoBehaviour
{
    #region Serialized Fields

    [Header("Game References")]
    [SerializeField] private WaveSpawner waveSpawner;
    [SerializeField] private PlayerHealth playerHealth;

    [Header("Pickup Prefabs")]
    [SerializeField] private GameObject healthPickupPrefab;
    [SerializeField] private GameObject ammoPickupPrefab;
    [SerializeField] private GameObject armorPickupPrefab;

    [Header("Spawn Settings")]
    [SerializeField, Min(0)]
    private int healthPickupsPerWave = 3;

    [SerializeField, Min(0)]
    private int ammoPickupsPerWave = 2;

    [SerializeField, Min(0)]
    private int armorPickupsPerWave = 1;

    [SerializeField, Min(1)]
    private int maxActivePickups = 6;

    [Header("Between Wave Ammunition")]
    [SerializeField]
    private bool enableBetweenWaveAmmo = true;

    [SerializeField, Min(0)]
    private int startingBonusAmmo = 2;

    [SerializeField, Min(0)]
    private int additionalBonusAmmoPerWave = 1;

    [SerializeField, Min(1)]
    private int maxActiveBonusAmmo = 5;

    [SerializeField, Min(0.1f)]
    private float bonusAmmoSpawnInterval = 0.5f;

    [Header("Spawn Timing")]
    [SerializeField, Min(1)]
    private int healthStartingWave = 1;

    [SerializeField, Min(1)]
    private int ammoStartingWave = 1;

    [SerializeField, Min(1)]
    private int armorStartingWave = 3;

    [SerializeField, Min(1f)]
    private float respawnInterval = 15f;

    [SerializeField, Min(1f)]
    private float ammoRespawnInterval = 12f;

    [SerializeField, Min(1f)]
    private float armorRespawnInterval = 20f;

    [SerializeField, Min(0.5f)]
    private float failedSpawnRetryInterval = 2f;

    [Header("Random Spawn Area")]
    [Tooltip("Leave empty to use the entire eligible NavMesh.")]
    [SerializeField]
    private Transform spawnAreaCenter;

    [Tooltip("Only used when a Spawn Area Center is assigned.")]
    [SerializeField, Min(1f)]
    private float spawnRadius = 35f;

    [SerializeField, Min(0.1f)]
    private float navMeshSampleDistance = 2f;

    [SerializeField, Min(1)]
    private int maxSpawnAttempts = 250;

    [SerializeField, Min(0f)]
    private float spawnHeightOffset = 0.25f;

    [SerializeField]
    private string allowedNavMeshArea = "Walkable";

    [Header("Open Area Preference")]
    [Tooltip("Chance of preferring wider open spaces.")]
    [SerializeField, Range(0f, 1f)]
    private float openAreaSpawnChance = 0.7f;

    [Tooltip("Preferred distance from NavMesh boundaries.")]
    [SerializeField, Min(0f)]
    private float preferredOpenAreaDistance = 1.5f;

    [Header("Minimum Spawn Distances")]
    [SerializeField, Min(0f)]
    private float minPlayerDistance = 3f;

    [SerializeField, Min(0f)]
    private float minEnemyDistance = 2f;

    [SerializeField, Min(0f)]
    private float minEnemySpawnDistance = 3f;

    [SerializeField, Min(0f)]
    private float minPickupDistance = 1.5f;

    [Header("Player Starting Location")]
    [SerializeField]
    private Transform playerSpawnPoint;

    [SerializeField, Min(0f)]
    private float minPlayerSpawnDistance = 2f;

    [Header("Spawn Variety Settings")]
    [SerializeField, Min(1)]
    private int recentSpawnHistorySize = 8;

    [SerializeField, Min(1)]
    private int candidateLocations = 20;

    [Header("Floor Validation Settings")]
    [SerializeField]
    private LayerMask environmentLayers = ~0;

    [SerializeField, Min(0.1f)]
    private float maxFloorHeightDifference = 0.75f;

    [SerializeField, Min(0.01f)]
    private float floorSurfaceTolerance = 0.2f;

    [SerializeField, Range(0f, 1f)]
    private float minimumFloorNormal = 0.9f;

    [Header("Wall and Obstacle Clearance")]
    [SerializeField, Min(0.1f)]
    private float obstacleClearanceRadius = 0.4f;

    [SerializeField, Min(0.1f)]
    private float obstacleCheckHeight = 1f;

    [SerializeField, Min(0f)]
    private float minNavMeshEdgeDistance = 0.25f;

    [Header("Pickup Inventory - Runtime Status")]
    [SerializeField] private int activeHealthCount;
    [SerializeField] private int activeAmmoCount;
    [SerializeField] private int activeArmorCount;
    [SerializeField] private int totalActivePickups;

    [Header("Bonus Ammunition - Runtime Status")]
    [SerializeField] private int activeBonusAmmoCount;
    [SerializeField] private int pendingBonusAmmo;
    [SerializeField] private int lastRewardedWave;

    [Header("Navigation - Runtime Status")]
    [SerializeField] private int eligibleTriangleCount;
    [SerializeField] private int lastValidCandidateCount;
    [SerializeField] private int lastPathRejectionCount;

    #endregion

    #region Private Fields

    private float nextHealthSpawnTime;
    private float nextAmmoSpawnTime;
    private float nextArmorSpawnTime;
    private float nextBonusAmmoSpawnTime;

    private NavMeshPath pickupPath;

    private Vector3 initialPlayerPosition;
    private bool hasInitialPlayerPosition;

    private NavMeshTriangulation navMesh;

    private float totalTriangleArea;

    private readonly List<int> triangleIndices =
        new List<int>();

    private readonly List<float> cumulativeAreas =
        new List<float>();

    private readonly List<GameObject> activeHealthPickups =
        new List<GameObject>();

    private readonly List<GameObject> activeAmmoPickups =
        new List<GameObject>();

    private readonly List<GameObject> activeArmorPickups =
        new List<GameObject>();

    private readonly List<GameObject> activeBonusAmmoPickups =
        new List<GameObject>();

    private readonly List<Vector3> recentSpawnPositions =
        new List<Vector3>();

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        pickupPath = new NavMeshPath();

        lastRewardedWave = 0;
        pendingBonusAmmo = 0;

        // Remember the original player spawn position.
        if (playerSpawnPoint != null ||
            playerHealth != null)
        {
            initialPlayerPosition =
                playerSpawnPoint != null
                    ? playerSpawnPoint.position
                    : playerHealth.transform.position;

            hasInitialPlayerPosition = true;
        }

        UpdateRuntimeStatus();
    }

    private void LateUpdate()
    {
        if (waveSpawner == null ||
            playerHealth == null ||
            Time.timeScale <= 0f)
        {
            return;
        }

        RemoveCollectedPickups();
        UpdateRuntimeStatus();

        // Stop spawning after death or victory.
        if (!waveSpawner.isActiveAndEnabled ||
            playerHealth.IsDead ||
            waveSpawner.IsVictory)
        {
            pendingBonusAmmo = 0;
            return;
        }

        int currentWave = waveSpawner.CurrentWave;

        if (currentWave <= 0)
        {
            return;
        }

        // Generate additional ammunition during
        // the recovery period between waves.
        if (waveSpawner.IsBetweenWaves)
        {
            HandleBetweenWaveAmmo();
            UpdateRuntimeStatus();
            return;
        }

        // Unused rewards expire when the break ends.
        // Previously spawned pickups remain available.
        pendingBonusAmmo = 0;

        // Regular pickups begin after enemy spawning.
        if (!waveSpawner.IsWaveFighting)
        {
            return;
        }

        GetPickupTargets(
            currentWave,
            out int healthTarget,
            out int ammoTarget,
            out int armorTarget
        );

        // Preserve armor and ammunition priority.
        ReplenishArmor(currentWave, armorTarget);
        ReplenishAmmo(currentWave, ammoTarget);
        ReplenishHealth(currentWave, healthTarget);

        UpdateRuntimeStatus();
    }

    #endregion

    #region Pickup Management

    private int RegularPickupCount =>
        activeHealthPickups.Count +
        activeAmmoPickups.Count +
        activeArmorPickups.Count;

    private int ActivePickupCount =>
        RegularPickupCount +
        activeBonusAmmoPickups.Count;

    private void RemoveCollectedPickups()
    {
        activeHealthPickups.RemoveAll(
            pickup => pickup == null ||
            !pickup.activeInHierarchy
        );

        activeAmmoPickups.RemoveAll(
            pickup => pickup == null ||
            !pickup.activeInHierarchy
        );

        activeArmorPickups.RemoveAll(
            pickup => pickup == null ||
            !pickup.activeInHierarchy
        );

        activeBonusAmmoPickups.RemoveAll(
            pickup => pickup == null ||
            !pickup.activeInHierarchy
        );
    }

    private void UpdateRuntimeStatus()
    {
        activeHealthCount = activeHealthPickups.Count;

        activeAmmoCount =
            activeAmmoPickups.Count +
            activeBonusAmmoPickups.Count;

        activeArmorCount = activeArmorPickups.Count;

        activeBonusAmmoCount =
            activeBonusAmmoPickups.Count;

        totalActivePickups = ActivePickupCount;
    }

    /// <summary>
    /// Calculates independent regular pickup targets.
    /// Bonus ammunition uses separate capacity.
    /// </summary>
    private void GetPickupTargets(
        int currentWave,
        out int healthTarget,
        out int ammoTarget,
        out int armorTarget)
    {
        healthTarget = 0;
        ammoTarget = 0;
        armorTarget = 0;

        int remainingSlots = maxActivePickups;

        // Reserve armor capacity before its starting wave.
        int reservedArmorSlots = 0;

        if (armorPickupPrefab != null &&
            armorPickupsPerWave > 0)
        {
            reservedArmorSlots = Mathf.Min(
                armorPickupsPerWave,
                remainingSlots
            );

            remainingSlots -= reservedArmorSlots;
        }

        if (currentWave >= armorStartingWave)
        {
            armorTarget = reservedArmorSlots;
        }

        // Reserve space for regular ammunition.
        if (ammoPickupPrefab != null &&
            ammoPickupsPerWave > 0)
        {
            int reservedAmmoSlots = Mathf.Min(
                ammoPickupsPerWave,
                remainingSlots
            );

            remainingSlots -= reservedAmmoSlots;

            if (currentWave >= ammoStartingWave)
            {
                ammoTarget = reservedAmmoSlots;
            }
        }

        // Allocate remaining capacity to health.
        if (currentWave >= healthStartingWave &&
            healthPickupPrefab != null)
        {
            healthTarget = Mathf.Min(
                healthPickupsPerWave,
                remainingSlots
            );
        }
    }

    #endregion

    #region Between Wave Ammunition

    /// <summary>
    /// Provides additional ammunition once after
    /// each successfully completed non-final wave.
    /// </summary>
    private void HandleBetweenWaveAmmo()
    {
        if (!enableBetweenWaveAmmo ||
            ammoPickupPrefab == null ||
            waveSpawner.CurrentWave < ammoStartingWave)
        {
            return;
        }

        int completedWave = waveSpawner.CompletedWaves;

        if (completedWave <= 0 ||
            completedWave >= waveSpawner.TotalWaves)
        {
            return;
        }

        // Create a new reward only once per completed wave.
        if (completedWave > lastRewardedWave)
        {
            lastRewardedWave = completedWave;

            int rewardAmount =
                startingBonusAmmo +
                (completedWave - 1) *
                additionalBonusAmmoPerWave;

            pendingBonusAmmo = Mathf.Min(
                rewardAmount,
                maxActiveBonusAmmo
            );

            // Allow the first reward to spawn immediately.
            nextBonusAmmoSpawnTime = Time.time;
        }

        if (pendingBonusAmmo <= 0 ||
            Time.time < nextBonusAmmoSpawnTime ||
            activeBonusAmmoPickups.Count >=
            maxActiveBonusAmmo)
        {
            return;
        }

        bool spawned = SpawnPickup(
            ammoPickupPrefab,
            activeBonusAmmoPickups,
            true
        );

        if (spawned)
        {
            pendingBonusAmmo--;

            nextBonusAmmoSpawnTime =
                Time.time + bonusAmmoSpawnInterval;
        }
        else
        {
            nextBonusAmmoSpawnTime =
                Time.time + failedSpawnRetryInterval;
        }
    }

    #endregion

    #region Health Replenishment

    private void ReplenishHealth(
        int currentWave,
        int healthTarget)
    {
        if (currentWave < healthStartingWave ||
            healthPickupPrefab == null)
        {
            return;
        }

        ReplenishPickup(
            healthPickupPrefab,
            activeHealthPickups,
            healthTarget,
            respawnInterval,
            ref nextHealthSpawnTime
        );
    }

    #endregion

    #region Ammunition Replenishment

    private void ReplenishAmmo(
        int currentWave,
        int ammoTarget)
    {
        if (currentWave < ammoStartingWave ||
            ammoPickupPrefab == null)
        {
            return;
        }

        ReplenishPickup(
            ammoPickupPrefab,
            activeAmmoPickups,
            ammoTarget,
            ammoRespawnInterval,
            ref nextAmmoSpawnTime
        );
    }

    #endregion

    #region Armor Replenishment

    private void ReplenishArmor(
        int currentWave,
        int armorTarget)
    {
        if (currentWave < armorStartingWave ||
            armorPickupPrefab == null)
        {
            return;
        }

        ReplenishPickup(
            armorPickupPrefab,
            activeArmorPickups,
            armorTarget,
            armorRespawnInterval,
            ref nextArmorSpawnTime
        );
    }

    #endregion

    #region Pickup Spawning

    private void ReplenishPickup(
        GameObject pickupPrefab,
        List<GameObject> pickupList,
        int targetCount,
        float interval,
        ref float nextSpawnTime)
    {
        if (targetCount <= 0)
        {
            return;
        }

        // Maintain the replacement delay while
        // the pickup inventory is full.
        if (pickupList.Count >= targetCount)
        {
            nextSpawnTime = Time.time + interval;
            return;
        }

        if (Time.time < nextSpawnTime ||
            RegularPickupCount >= maxActivePickups)
        {
            return;
        }

        bool spawned = SpawnPickup(
            pickupPrefab,
            pickupList,
            false
        );

        nextSpawnTime = Time.time +
            (spawned
                ? interval
                : failedSpawnRetryInterval);
    }

    private bool SpawnPickup(
        GameObject pickupPrefab,
        List<GameObject> pickupList,
        bool isBonusAmmo)
    {
        if (pickupPrefab == null)
        {
            return false;
        }

        // Bonus ammunition does not consume regular slots.
        if (isBonusAmmo)
        {
            if (activeBonusAmmoPickups.Count >=
                maxActiveBonusAmmo)
            {
                return false;
            }
        }
        else if (RegularPickupCount >= maxActivePickups)
        {
            return false;
        }

        // Prefer open spaces for most pickup spawns.
        bool preferOpenArea =
            Random.value < openAreaSpawnChance;

        if (!TryFindSpawnPosition(
            minPickupDistance,
            preferOpenArea,
            out Vector3 spawnPosition))
        {
            // Preserve the existing fallback spacing.
            float fallbackDistance =
                Mathf.Min(minPickupDistance, 0.75f);

            if (!TryFindSpawnPosition(
                fallbackDistance,
                preferOpenArea,
                out spawnPosition))
            {
                return false;
            }
        }

        GameObject spawnedPickup = Instantiate(
            pickupPrefab,
            spawnPosition,
            Quaternion.identity
        );

        if (!spawnedPickup.activeSelf)
        {
            spawnedPickup.SetActive(true);
        }

        pickupList.Add(spawnedPickup);

        RememberSpawnPosition(spawnPosition);

        return true;
    }

    #endregion

    #region NavMesh Triangle Sampling

    /// <summary>
    /// Collects eligible NavMesh triangles and calculates
    /// their surface areas for weighted random selection.
    /// </summary>
    private bool BuildNavMeshTriangles(int areaMask)
    {
        navMesh = NavMesh.CalculateTriangulation();

        triangleIndices.Clear();
        cumulativeAreas.Clear();

        totalTriangleArea = 0f;
        eligibleTriangleCount = 0;

        if (navMesh.vertices == null ||
            navMesh.indices == null ||
            navMesh.areas == null)
        {
            return false;
        }

        for (int i = 0;
             i + 2 < navMesh.indices.Length;
             i += 3)
        {
            int triangleAreaIndex =
                navMesh.areas[i / 3];

            // Exclude disallowed navigation areas.
            if ((areaMask & (1 << triangleAreaIndex)) == 0)
            {
                continue;
            }

            Vector3 a =
                navMesh.vertices[navMesh.indices[i]];

            Vector3 b =
                navMesh.vertices[navMesh.indices[i + 1]];

            Vector3 c =
                navMesh.vertices[navMesh.indices[i + 2]];

            float area = Vector3.Cross(
                b - a,
                c - a
            ).magnitude * 0.5f;

            if (area <= 0.0001f)
            {
                continue;
            }

            totalTriangleArea += area;

            triangleIndices.Add(i);
            cumulativeAreas.Add(totalTriangleArea);
        }

        eligibleTriangleCount = triangleIndices.Count;

        return eligibleTriangleCount > 0 &&
               totalTriangleArea > 0f;
    }

    /// <summary>
    /// Selects a random point directly on a NavMesh triangle.
    /// Larger triangles receive proportionally more chances.
    /// </summary>
    private Vector3 GetRandomNavMeshPoint()
    {
        float selection = Random.Range(
            0f,
            totalTriangleArea
        );

        int selectedIndex =
            cumulativeAreas.BinarySearch(selection);

        if (selectedIndex < 0)
        {
            selectedIndex = ~selectedIndex;
        }

        selectedIndex = Mathf.Clamp(
            selectedIndex,
            0,
            triangleIndices.Count - 1
        );

        int triangleIndex =
            triangleIndices[selectedIndex];

        Vector3 a =
            navMesh.vertices[
                navMesh.indices[triangleIndex]
            ];

        Vector3 b =
            navMesh.vertices[
                navMesh.indices[triangleIndex + 1]
            ];

        Vector3 c =
            navMesh.vertices[
                navMesh.indices[triangleIndex + 2]
            ];

        // Generate uniformly distributed points
        // inside the selected triangle.
        float u = Random.value;
        float v = Random.value;

        if (u + v > 1f)
        {
            u = 1f - u;
            v = 1f - v;
        }

        return a +
               u * (b - a) +
               v * (c - a);
    }

    #endregion

    #region Random Spawn Position

    private bool TryFindSpawnPosition(
        float requiredPickupDistance,
        bool preferOpenArea,
        out Vector3 spawnPosition)
    {
        spawnPosition = Vector3.zero;

        lastValidCandidateCount = 0;
        lastPathRejectionCount = 0;

        int areaIndex =
            NavMesh.GetAreaFromName(allowedNavMeshArea);

        if (areaIndex < 0)
        {
            return false;
        }

        int areaMask = 1 << areaIndex;

        // Locate the player's current walkable surface.
        if (!NavMesh.SamplePosition(
            playerHealth.transform.position,
            out NavMeshHit playerHit,
            navMeshSampleDistance,
            areaMask))
        {
            return false;
        }

        // Refresh the available NavMesh when spawning.
        if (!BuildNavMeshTriangles(areaMask))
        {
            return false;
        }

        bool foundPosition = false;
        bool foundPreferredPosition = false;

        float bestScore =
            float.NegativeInfinity;

        for (int i = 0; i < maxSpawnAttempts; i++)
        {
            Vector3 candidatePosition =
                GetRandomNavMeshPoint();

            // Apply the optional spawn radius.
            if (spawnAreaCenter != null &&
                GetHorizontalDistance(
                    candidatePosition,
                    spawnAreaCenter.position) > spawnRadius)
            {
                continue;
            }

            // Avoid elevated or different floor levels.
            if (Mathf.Abs(
                candidatePosition.y -
                playerHit.position.y) >
                maxFloorHeightDifference)
            {
                continue;
            }

            if (!IsValidSpawnPosition(
                candidatePosition,
                requiredPickupDistance))
            {
                continue;
            }

            // Confirm that the candidate remains on the NavMesh.
            if (!NavMesh.SamplePosition(
                candidatePosition,
                out NavMeshHit candidateHit,
                0.15f,
                areaMask))
            {
                continue;
            }

            candidatePosition = candidateHit.position;

            if (!IsValidSpawnPosition(
                candidatePosition,
                requiredPickupDistance))
            {
                continue;
            }

            // Determine distance from navigation boundaries.
            float edgeDistance = 0f;

            if (NavMesh.FindClosestEdge(
                candidatePosition,
                out NavMeshHit edgeHit,
                areaMask))
            {
                edgeDistance = edgeHit.distance;

                if (edgeDistance < minNavMeshEdgeDistance)
                {
                    continue;
                }
            }

            // Confirm the presence of a physical floor.
            if (!TryGetFloorPosition(
                candidatePosition,
                out Vector3 floorPosition))
            {
                continue;
            }

            // Reject walls and obstacles.
            if (!HasObstacleClearance(floorPosition))
            {
                continue;
            }

            // Prevent pickups from spawning in areas
            // that the player cannot reach.
            if (!NavMesh.CalculatePath(
                playerHit.position,
                candidatePosition,
                areaMask,
                pickupPath) ||
                pickupPath.status !=
                NavMeshPathStatus.PathComplete)
            {
                lastPathRejectionCount++;
                continue;
            }

            float score =
                GetSpawnVarietyScore(floorPosition);

            // Wider spaces are more likely to be rooms.
            bool isPreferredPosition =
                preferOpenArea &&
                edgeDistance >= preferredOpenAreaDistance;

            // Keep a valid fallback when no preferred
            // open area can be found.
            bool shouldReplacePosition =
                !foundPosition ||
                (isPreferredPosition &&
                 !foundPreferredPosition) ||
                (isPreferredPosition ==
                 foundPreferredPosition &&
                 score > bestScore);

            if (shouldReplacePosition)
            {
                bestScore = score;

                spawnPosition =
                    floorPosition +
                    Vector3.up * spawnHeightOffset;

                foundPosition = true;
                foundPreferredPosition =
                    isPreferredPosition;
            }

            lastValidCandidateCount++;

            // Continue searching for open areas when
            // the preferred spawn mode is selected.
            if (lastValidCandidateCount >=
                candidateLocations &&
                (!preferOpenArea ||
                 foundPreferredPosition))
            {
                break;
            }
        }

        return foundPosition;
    }

    #endregion

    #region Spawn Variety

    private void RememberSpawnPosition(Vector3 position)
    {
        recentSpawnPositions.Add(position);

        while (recentSpawnPositions.Count >
               recentSpawnHistorySize)
        {
            recentSpawnPositions.RemoveAt(0);
        }
    }

    /// <summary>
    /// Prefers locations farther from recent spawns
    /// and currently available pickups.
    /// </summary>
    private float GetSpawnVarietyScore(Vector3 position)
    {
        float closestDistance = float.MaxValue;

        foreach (Vector3 previousPosition
                 in recentSpawnPositions)
        {
            closestDistance = Mathf.Min(
                closestDistance,
                GetHorizontalDistance(
                    position,
                    previousPosition
                )
            );
        }

        closestDistance = GetClosestPickupDistance(
            position,
            activeHealthPickups,
            closestDistance
        );

        closestDistance = GetClosestPickupDistance(
            position,
            activeAmmoPickups,
            closestDistance
        );

        closestDistance = GetClosestPickupDistance(
            position,
            activeArmorPickups,
            closestDistance
        );

        closestDistance = GetClosestPickupDistance(
            position,
            activeBonusAmmoPickups,
            closestDistance
        );

        if (closestDistance == float.MaxValue)
        {
            return Random.value;
        }

        return closestDistance +
               Random.Range(0f, 1f);
    }

    private float GetClosestPickupDistance(
        Vector3 position,
        List<GameObject> pickups,
        float closestDistance)
    {
        foreach (GameObject pickup in pickups)
        {
            if (pickup != null)
            {
                closestDistance = Mathf.Min(
                    closestDistance,
                    GetHorizontalDistance(
                        position,
                        pickup.transform.position
                    )
                );
            }
        }

        return closestDistance;
    }

    #endregion

    #region Floor Validation

    private bool TryGetFloorPosition(
        Vector3 candidatePosition,
        out Vector3 floorPosition)
    {
        floorPosition = Vector3.zero;

        Vector3 rayOrigin =
            candidatePosition +
            Vector3.up * 0.6f;

        if (!Physics.Raycast(
            rayOrigin,
            Vector3.down,
            out RaycastHit floorHit,
            1.2f,
            environmentLayers,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        if (floorHit.normal.y < minimumFloorNormal)
        {
            return false;
        }

        if (Mathf.Abs(
            floorHit.point.y -
            candidatePosition.y) >
            floorSurfaceTolerance)
        {
            return false;
        }

        floorPosition = floorHit.point;

        return true;
    }

    #endregion

    #region Wall and Obstacle Validation

    private bool HasObstacleClearance(
        Vector3 floorPosition)
    {
        Vector3 bottom =
            floorPosition + Vector3.up *
            (obstacleClearanceRadius + 0.05f);

        Vector3 top =
            floorPosition + Vector3.up *
            Mathf.Max(
                obstacleCheckHeight,
                obstacleClearanceRadius + 0.05f
            );

        return !Physics.CheckCapsule(
            bottom,
            top,
            obstacleClearanceRadius,
            environmentLayers,
            QueryTriggerInteraction.Ignore
        );
    }

    #endregion

    #region Spawn Validation

    private bool IsValidSpawnPosition(
        Vector3 position,
        float requiredPickupDistance)
    {
        // Avoid the player's current position.
        if (GetHorizontalDistance(
            position,
            playerHealth.transform.position) <
            minPlayerDistance)
        {
            return false;
        }

        // Avoid the original player spawn point.
        if (hasInitialPlayerPosition &&
            GetHorizontalDistance(
                position,
                initialPlayerPosition) <
                minPlayerSpawnDistance)
        {
            return false;
        }

        // Avoid living enemies.
        foreach (EnemyHealth enemy
                 in waveSpawner.ActiveEnemies)
        {
            if (enemy == null || enemy.IsDead)
            {
                continue;
            }

            if (GetHorizontalDistance(
                position,
                enemy.transform.position) <
                minEnemyDistance)
            {
                return false;
            }
        }

        // Avoid existing enemy spawn locations.
        if (waveSpawner.SpawnPoints != null)
        {
            foreach (Transform spawnPoint
                     in waveSpawner.SpawnPoints)
            {
                if (spawnPoint != null &&
                    GetHorizontalDistance(
                        position,
                        spawnPoint.position) <
                    minEnemySpawnDistance)
                {
                    return false;
                }
            }
        }

        // Avoid overlapping regular and bonus pickups.
        return HasPickupClearance(
                   position,
                   activeHealthPickups,
                   requiredPickupDistance
               ) &&
               HasPickupClearance(
                   position,
                   activeAmmoPickups,
                   requiredPickupDistance
               ) &&
               HasPickupClearance(
                   position,
                   activeArmorPickups,
                   requiredPickupDistance
               ) &&
               HasPickupClearance(
                   position,
                   activeBonusAmmoPickups,
                   requiredPickupDistance
               );
    }

    private bool HasPickupClearance(
        Vector3 position,
        List<GameObject> pickups,
        float requiredDistance)
    {
        foreach (GameObject pickup in pickups)
        {
            if (pickup != null &&
                GetHorizontalDistance(
                    position,
                    pickup.transform.position) <
                requiredDistance)
            {
                return false;
            }
        }

        return true;
    }

    private float GetHorizontalDistance(
        Vector3 first,
        Vector3 second)
    {
        first.y = 0f;
        second.y = 0f;

        return Vector3.Distance(first, second);
    }

    #endregion
}