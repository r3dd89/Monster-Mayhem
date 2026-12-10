using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Spawns health and ammunition pickups at random,
/// reachable NavMesh locations during eligible waves.
///
/// Avoids the player's current position, living enemies,
/// enemy spawn points, and existing pickups.
///
/// Uncollected pickups remain available between waves.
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

    [Header("Spawn Settings")]
    [SerializeField, Min(0)] private int healthPickupsPerWave = 1;
    [SerializeField, Min(0)] private int ammoPickupsPerWave = 1;
    [SerializeField, Min(1)] private int maxActivePickups = 4;

    [Header("Spawn Timing")]
    [Tooltip("The first wave that allows health pickups to spawn.")]
    [SerializeField, Min(1)] private int healthStartingWave = 2;

    [Tooltip("The first wave that allows ammunition pickups to spawn.")]
    [SerializeField, Min(1)] private int ammoStartingWave = 2;

    [Header("Random Spawn Area")]
    [Tooltip("Maximum search distance from the player's current position.")]
    [SerializeField, Min(1f)] private float spawnRadius = 20f;

    [Tooltip("Maximum distance used to locate a nearby NavMesh surface.")]
    [SerializeField, Min(0.1f)] private float navMeshSampleDistance = 2f;

    [Tooltip("Maximum attempts to locate a valid pickup position.")]
    [SerializeField, Min(1)] private int maxSpawnAttempts = 100;

    [Tooltip("Height above the walkable surface.")]
    [SerializeField, Min(0f)] private float spawnHeightOffset = 0.25f;

    [Tooltip("Use a player-accessible NavMesh area, not enemy-only areas.")]
    [SerializeField] private string allowedNavMeshArea = "Walkable";

    [Header("Minimum Spawn Distances")]
    [Tooltip("Minimum distance from the player's current position.")]
    [SerializeField, Min(0f)] private float minPlayerDistance = 3f;

    [Tooltip("Minimum distance from living enemies.")]
    [SerializeField, Min(0f)] private float minEnemyDistance = 2.5f;

    [Tooltip("Minimum distance from existing enemy spawn points.")]
    [SerializeField, Min(0f)] private float minEnemySpawnDistance = 3f;

    [Tooltip("Minimum distance between active pickups.")]
    [SerializeField, Min(0f)] private float minPickupDistance = 2f;

    [Header("Player Starting Location")]
    [Tooltip("Optional existing player spawn marker. No new marker is required.")]
    [SerializeField] private Transform playerSpawnPoint;

    [Tooltip("Minimum distance from the player's original starting location.")]
    [SerializeField, Min(0f)] private float minPlayerSpawnDistance = 2f;

    #endregion

    #region Private Fields

    private int lastProcessedWave;

    private NavMeshPath pickupPath;

    private Vector3 initialPlayerPosition;
    private bool hasInitialPlayerPosition;

    private readonly List<GameObject> activePickups =
        new List<GameObject>();

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        // Create a reusable path for validating pickup locations.
        pickupPath = new NavMeshPath();

        // Remember the player's original starting location.
        // A dedicated spawn point GameObject is not required.
        if (playerSpawnPoint != null || playerHealth != null)
        {
            initialPlayerPosition = playerSpawnPoint != null
                ? playerSpawnPoint.position
                : playerHealth.transform.position;

            hasInitialPlayerPosition = true;
        }
    }

    private void LateUpdate()
    {
        // Stop if required gameplay references are missing.
        if (waveSpawner == null || playerHealth == null)
        {
            return;
        }

        // Remove collected, destroyed, or disabled pickups.
        RefreshActivePickups();

        // Prevent pickups from spawning before the arena door
        // activates WaveSpawner or after defeat or victory.
        if (!waveSpawner.isActiveAndEnabled ||
            playerHealth.IsDead ||
            waveSpawner.IsVictory)
        {
            return;
        }

        int currentWave = waveSpawner.CurrentWave;

        // Reset tracking if the wave sequence has reset.
        if (currentWave <= 0)
        {
            lastProcessedWave = 0;
            return;
        }

        if (currentWave < lastProcessedWave)
        {
            lastProcessedWave = 0;
        }

        // Wait until all enemies for the current wave have spawned.
        // This allows their current positions to be checked.
        if (!waveSpawner.IsWaveFighting ||
            currentWave == lastProcessedWave)
        {
            return;
        }

        // Record the wave before spawning to prevent duplicates.
        lastProcessedWave = currentWave;

        SpawnWavePickups(currentWave);
    }

    #endregion

    #region Pickup Spawning

    /// <summary>
    /// Spawns ammunition and health pickups according to
    /// the current wave and maximum active pickup limit.
    /// </summary>
    private void SpawnWavePickups(int currentWave)
    {
        // Prioritize ammunition when only one pickup slot remains.
        if (currentWave >= ammoStartingWave)
        {
            for (int i = 0; i < ammoPickupsPerWave; i++)
            {
                SpawnPickup(ammoPickupPrefab);
            }
        }

        // Spawn health after its configured starting wave.
        if (currentWave >= healthStartingWave)
        {
            for (int i = 0; i < healthPickupsPerWave; i++)
            {
                SpawnPickup(healthPickupPrefab);
            }
        }
    }

    /// <summary>
    /// Instantiates a pickup at a valid random NavMesh location.
    /// </summary>
    private void SpawnPickup(GameObject pickupPrefab)
    {
        // Stop if the prefab is missing.
        if (pickupPrefab == null)
        {
            return;
        }

        // Respect the maximum number of active pickups.
        if (activePickups.Count >= maxActivePickups)
        {
            return;
        }

        // Find a valid location before creating the pickup.
        if (!TryFindSpawnPosition(out Vector3 spawnPosition))
        {
            // Do not spawn if a safe location cannot be found.
            return;
        }

        // Create the pickup without requiring a spawn point.
        GameObject spawnedPickup = Instantiate(
            pickupPrefab,
            spawnPosition,
            Quaternion.identity
        );

        // Activate instances of inactive prefab assets.
        if (!spawnedPickup.activeSelf)
        {
            spawnedPickup.SetActive(true);
        }

        // Track the pickup until it is collected or destroyed.
        activePickups.Add(spawnedPickup);

        // TODO: Add a pickup spawning visual effect.
    }

    #endregion

    #region Random Spawn Position

    /// <summary>
    /// Searches the NavMesh for a random,
    /// accessible pickup location.
    /// </summary>
    private bool TryFindSpawnPosition(out Vector3 spawnPosition)
    {
        spawnPosition = Vector3.zero;

        // Find the configured NavMesh area.
        int areaIndex =
            NavMesh.GetAreaFromName(allowedNavMeshArea);

        // Stop if the configured area does not exist.
        if (areaIndex < 0)
        {
            return false;
        }

        int areaMask = 1 << areaIndex;

        // Use the player's CURRENT position as the search origin.
        Vector3 playerPosition = playerHealth.transform.position;

        // Locate the nearest permitted walkable surface
        // underneath or near the player.
        if (!NavMesh.SamplePosition(
            playerPosition,
            out NavMeshHit playerHit,
            navMeshSampleDistance,
            areaMask))
        {
            return false;
        }

        // Continue searching until a valid position is found
        // or the maximum number of attempts is reached.
        for (int i = 0; i < maxSpawnAttempts; i++)
        {
            // Generate a random horizontal position.
            Vector2 randomOffset =
                Random.insideUnitCircle * spawnRadius;

            Vector3 randomPosition =
                playerHit.position + new Vector3(
                    randomOffset.x,
                    0f,
                    randomOffset.y
                );

            // Find the nearest permitted NavMesh surface.
            if (!NavMesh.SamplePosition(
                randomPosition,
                out NavMeshHit navMeshHit,
                navMeshSampleDistance,
                areaMask))
            {
                continue;
            }

            Vector3 candidatePosition = navMeshHit.position;

            // Reject locations outside the configured spawn radius.
            if (GetHorizontalDistance(
                candidatePosition,
                playerPosition) > spawnRadius)
            {
                continue;
            }

            // Reject locations that violate minimum distances.
            if (!IsValidSpawnPosition(candidatePosition))
            {
                continue;
            }

            // Verify that a complete NavMesh path exists
            // between the player and the pickup location.
            if (!NavMesh.CalculatePath(
                playerHit.position,
                candidatePosition,
                areaMask,
                pickupPath))
            {
                continue;
            }

            if (pickupPath.status != NavMeshPathStatus.PathComplete)
            {
                continue;
            }

            // Raise the pickup slightly above the floor.
            spawnPosition =
                candidatePosition + Vector3.up * spawnHeightOffset;

            return true;
        }

        // No valid position was found within the attempt limit.
        return false;
    }

    #endregion

    #region Spawn Validation

    /// <summary>
    /// Determines whether a candidate position is far enough
    /// away from the player, enemies, spawn points, and pickups.
    /// </summary>
    private bool IsValidSpawnPosition(Vector3 position)
    {
        // Avoid the player's CURRENT position.
        if (GetHorizontalDistance(
            position,
            playerHealth.transform.position) < minPlayerDistance)
        {
            return false;
        }

        // Also avoid the player's original starting location.
        if (hasInitialPlayerPosition &&
            GetHorizontalDistance(
                position,
                initialPlayerPosition) < minPlayerSpawnDistance)
        {
            return false;
        }

        // Access living enemies directly from WaveSpawner.
        foreach (EnemyHealth enemy in waveSpawner.ActiveEnemies)
        {
            // Ignore destroyed or defeated enemies.
            if (enemy == null || enemy.IsDead)
            {
                continue;
            }

            // Check each enemy's CURRENT position.
            if (GetHorizontalDistance(
                position,
                enemy.transform.position) < minEnemyDistance)
            {
                return false;
            }
        }

        // Reuse the existing enemy spawn locations.
        // No additional Inspector assignments are required.
        if (waveSpawner.SpawnPoints != null)
        {
            foreach (Transform spawnPoint in waveSpawner.SpawnPoints)
            {
                if (spawnPoint == null)
                {
                    continue;
                }

                if (GetHorizontalDistance(
                    position,
                    spawnPoint.position) < minEnemySpawnDistance)
                {
                    return false;
                }
            }
        }

        // Prevent pickups from spawning too close to each other.
        foreach (GameObject pickup in activePickups)
        {
            if (pickup == null)
            {
                continue;
            }

            if (GetHorizontalDistance(
                position,
                pickup.transform.position) < minPickupDistance)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Calculates distance using the horizontal X and Z axes.
    /// Vertical differences do not affect spawn clearance.
    /// </summary>
    private float GetHorizontalDistance(
        Vector3 firstPosition,
        Vector3 secondPosition)
    {
        firstPosition.y = 0f;
        secondPosition.y = 0f;

        return Vector3.Distance(
            firstPosition,
            secondPosition
        );
    }

    #endregion

    #region Pickup Tracking

    /// <summary>
    /// Removes collected, destroyed, or disabled pickups
    /// from the active pickup list.
    /// </summary>
    private void RefreshActivePickups()
    {
        activePickups.RemoveAll(
            pickup => pickup == null || !pickup.activeInHierarchy
        );
    }

    #endregion
}