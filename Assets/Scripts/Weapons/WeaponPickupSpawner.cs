
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Randomizes weapon pickup locations at the beginning
/// of each new game.
///
/// Uses walkable NavMesh surfaces and validates floor,
/// wall, obstacle, and weapon clearance.
///
/// Preserves existing weapon pickup activation timing.
/// </summary>
public class WeaponPickupSpawner : MonoBehaviour
{
    #region Serialized Fields

    [Header("Game References")]
    [SerializeField] private WaveSpawner waveSpawner;
    [SerializeField] private Transform player;

    [Space(10)]
    [Header("Weapon Pickups")]
    [SerializeField] private GameObject shotgunPickup;
    [SerializeField] private GameObject laserPickup;

    [Space(10)]
    [Header("NavMesh Settings")]

    [SerializeField]
    private string allowedNavMeshArea = "Walkable";

    [SerializeField, Min(1)]
    private int maxSpawnAttempts = 250;

    [SerializeField, Min(0.1f)]
    private float navMeshSampleDistance = 2f;

    [SerializeField, Min(0f)]
    private float minNavMeshEdgeDistance = 0.75f;

    [SerializeField, Min(0f)]
    private float maxFloorHeightDifference = 0.5f;

    [Space(10)]
    [Header("Spawn Distance Settings")]

    [SerializeField, Min(0f)]
    private float minPlayerDistance = 3f;

    [SerializeField, Min(0f)]
    private float minWeaponDistance = 3f;

    [SerializeField, Min(0f)]
    private float minEnemySpawnDistance = 4f;

    [Space(10)]
    [Header("Wall and Obstacle Validation")]

    [SerializeField]
    private LayerMask environmentLayers = ~0;

    [SerializeField, Min(0.1f)]
    private float obstacleClearanceRadius = 0.85f;

    [SerializeField, Min(0.1f)]
    private float obstacleCheckHeight = 1.25f;

    [SerializeField, Range(0f, 1f)]
    private float minimumFloorNormal = 0.9f;

    [SerializeField, Min(0.01f)]
    private float floorSurfaceTolerance = 0.25f;

    [Space(10)]
    [Header("Runtime Status")]

    [SerializeField] private bool shotgunRandomized;
    [SerializeField] private bool laserRandomized;

    #endregion

    #region Private Fields

    private NavMeshTriangulation navMesh;
    private NavMeshPath weaponPath;

    private readonly List<int> triangleIndices =
        new List<int>();

    private readonly List<float> cumulativeAreas =
        new List<float>();

    private float totalTriangleArea;

    private int areaMask;

    private Vector3 navigationOrigin;

    #endregion

    #region Unity Lifecycle Methods

    private void Start()
    {
        weaponPath = new NavMeshPath();

        shotgunRandomized = false;
        laserRandomized = false;

        RandomizeWeaponLocations();

        // The shotgun is available at the start of the game.
        if (shotgunPickup != null)
        {
            shotgunPickup.SetActive(true);
        }

        // Laser activation is controlled by the existing
        // WaveWeaponSpawner component.
    }

    #endregion

    #region Weapon Randomization

    /// <summary>
    /// Selects separate locations for the existing weapons.
    /// Keeps their original positions if no valid locations
    /// can be found.
    /// </summary>
    private void RandomizeWeaponLocations()
    {
        if (shotgunPickup == null ||
            laserPickup == null ||
            shotgunPickup == laserPickup)
        {
            return;
        }

        int areaIndex =
            NavMesh.GetAreaFromName(allowedNavMeshArea);

        if (areaIndex < 0)
        {
            return;
        }

        areaMask = 1 << areaIndex;

        // Use the original shotgun location as the
        // reference point for the accessible combat arena.
        if (!NavMesh.SamplePosition(
            shotgunPickup.transform.position,
            out NavMeshHit originHit,
            navMeshSampleDistance,
            areaMask))
        {
            return;
        }

        navigationOrigin = originHit.position;

        if (!BuildNavMeshTriangles())
        {
            return;
        }

        // Reserve space around the laser's original
        // location in case it requires its fallback.
        shotgunRandomized = TryRandomizeWeapon(
            shotgunPickup,
            laserPickup
        );

        laserRandomized = TryRandomizeWeapon(
            laserPickup,
            shotgunPickup
        );
    }

    /// <summary>
    /// Moves an existing weapon without changing its
    /// rotation, scale, or active state.
    /// </summary>
    private bool TryRandomizeWeapon(
        GameObject weaponPickup,
        GameObject otherWeapon)
    {
        if (weaponPickup == null)
        {
            return false;
        }

        Vector3 originalPosition =
            weaponPickup.transform.position;

        // Preserve the weapon's original height above
        // the walkable floor.
        if (!NavMesh.SamplePosition(
            originalPosition,
            out NavMeshHit originalHit,
            navMeshSampleDistance,
            areaMask))
        {
            return false;
        }

        float originalFloorHeight =
            originalHit.position.y;

        if (TryGetFloorPosition(
            originalHit.position,
            out Vector3 originalFloor))
        {
            originalFloorHeight = originalFloor.y;
        }

        float heightOffset =
            originalPosition.y - originalFloorHeight;

        if (!TryFindSpawnPosition(
            otherWeapon,
            out Vector3 floorPosition))
        {
            return false;
        }

        Vector3 spawnPosition =
            floorPosition + Vector3.up * heightOffset;

        // Preserve the original weapon rotation.
        weaponPickup.transform.position =
            spawnPosition;

        // Update the physics position when a Rigidbody
        // is attached to the pickup.
        Rigidbody pickupRigidbody =
            weaponPickup.GetComponent<Rigidbody>();

        if (pickupRigidbody != null)
        {
            pickupRigidbody.position = spawnPosition;
        }

        Physics.SyncTransforms();

        return true;
    }

    #endregion

    #region NavMesh Triangle Sampling

    /// <summary>
    /// Collects walkable NavMesh triangles and their
    /// surface areas for weighted random selection.
    /// </summary>
    private bool BuildNavMeshTriangles()
    {
        navMesh = NavMesh.CalculateTriangulation();

        triangleIndices.Clear();
        cumulativeAreas.Clear();

        totalTriangleArea = 0f;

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
            int triangle = i / 3;

            if (triangle >= navMesh.areas.Length)
            {
                continue;
            }

            int triangleArea =
                navMesh.areas[triangle];

            // Exclude enemy-only and other restricted areas.
            if ((areaMask & (1 << triangleArea)) == 0)
            {
                continue;
            }

            Vector3 a =
                navMesh.vertices[navMesh.indices[i]];

            Vector3 b =
                navMesh.vertices[navMesh.indices[i + 1]];

            Vector3 c =
                navMesh.vertices[navMesh.indices[i + 2]];

            float surfaceArea =
                Vector3.Cross(
                    b - a,
                    c - a
                ).magnitude * 0.5f;

            if (surfaceArea <= 0.0001f)
            {
                continue;
            }

            totalTriangleArea += surfaceArea;

            triangleIndices.Add(i);

            cumulativeAreas.Add(totalTriangleArea);
        }

        return triangleIndices.Count > 0 &&
               totalTriangleArea > 0f;
    }

    /// <summary>
    /// Returns a random point from an eligible NavMesh
    /// triangle using area-weighted sampling.
    /// </summary>
    private Vector3 GetRandomNavMeshPoint()
    {
        float randomArea =
            Random.value * totalTriangleArea;

        int selectedIndex =
            cumulativeAreas.BinarySearch(randomArea);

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

        Vector3 a = navMesh.vertices[
            navMesh.indices[triangleIndex]
        ];

        Vector3 b = navMesh.vertices[
            navMesh.indices[triangleIndex + 1]
        ];

        Vector3 c = navMesh.vertices[
            navMesh.indices[triangleIndex + 2]
        ];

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

    /// <summary>
    /// Searches for a reachable and unobstructed
    /// weapon pickup location.
    /// </summary>
    private bool TryFindSpawnPosition(
        GameObject otherWeapon,
        out Vector3 spawnPosition)
    {
        spawnPosition = Vector3.zero;

        for (int i = 0; i < maxSpawnAttempts; i++)
        {
            Vector3 candidatePosition =
                GetRandomNavMeshPoint();

            // Avoid elevated platforms or other floors.
            if (Mathf.Abs(
                candidatePosition.y -
                navigationOrigin.y) >
                maxFloorHeightDifference)
            {
                continue;
            }

            // Confirm the candidate remains on the NavMesh.
            if (!NavMesh.SamplePosition(
                candidatePosition,
                out NavMeshHit candidateHit,
                0.15f,
                areaMask))
            {
                continue;
            }

            candidatePosition =
                candidateHit.position;

            if (!IsValidSpawnPosition(
                candidatePosition,
                otherWeapon))
            {
                continue;
            }

            // Reject locations too close to NavMesh edges.
            if (!NavMesh.FindClosestEdge(
                candidatePosition,
                out NavMeshHit edgeHit,
                areaMask))
            {
                continue;
            }

            if (edgeHit.distance <
                minNavMeshEdgeDistance)
            {
                continue;
            }

            // Confirm a physical floor exists.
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

            // Verify the location can be reached from
            // the original combat arena.
            if (!NavMesh.CalculatePath(
                navigationOrigin,
                candidatePosition,
                areaMask,
                weaponPath) ||
                weaponPath.status !=
                NavMeshPathStatus.PathComplete)
            {
                continue;
            }

            spawnPosition = floorPosition;

            return true;
        }

        // Preserve the original working location if
        // no valid random location can be found.
        return false;
    }

    #endregion

    #region Spawn Validation

    /// <summary>
    /// Maintains safe distances from the player,
    /// other weapon, and enemy spawn locations.
    /// </summary>
    private bool IsValidSpawnPosition(
        Vector3 position,
        GameObject otherWeapon)
    {
        if (player != null &&
            GetHorizontalDistance(
                position,
                player.position) <
            minPlayerDistance)
        {
            return false;
        }

        // Prevent the weapons from overlapping.
        if (otherWeapon != null &&
            GetHorizontalDistance(
                position,
                otherWeapon.transform.position) <
            minWeaponDistance)
        {
            return false;
        }

        // Avoid enemy spawn locations.
        if (waveSpawner != null &&
            waveSpawner.SpawnPoints != null)
        {
            foreach (Transform spawnPoint
                     in waveSpawner.SpawnPoints)
            {
                if (spawnPoint == null)
                {
                    continue;
                }

                if (GetHorizontalDistance(
                    position,
                    spawnPoint.position) <
                    minEnemySpawnDistance)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Calculates distance across the horizontal plane.
    /// </summary>
    private float GetHorizontalDistance(
        Vector3 first,
        Vector3 second)
    {
        first.y = 0f;
        second.y = 0f;

        return Vector3.Distance(first, second);
    }

    #endregion

    #region Floor Validation

    /// <summary>
    /// Confirms the NavMesh candidate has a valid
    /// physical floor underneath it.
    /// </summary>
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

        // Reject steep or vertical surfaces.
        if (floorHit.normal.y <
            minimumFloorNormal)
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

    /// <summary>
    /// Checks the surrounding space for walls,
    /// furniture, crates, and other solid obstacles.
    /// </summary>
    private bool HasObstacleClearance(
        Vector3 floorPosition)
    {
        Vector3 bottom =
            floorPosition +
            Vector3.up *
            (obstacleClearanceRadius + 0.05f);

        Vector3 top =
            floorPosition +
            Vector3.up *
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
}
