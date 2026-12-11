using UnityEngine;

/// <summary>
/// Reveals a collectible weapon when the required
/// wave is reached.
///
/// The weapon only appears once per game session.
/// Collecting it does not cause it to respawn.
/// </summary>
public class WaveWeaponSpawner : MonoBehaviour
{
    #region Serialized Fields

    [Header("Game References")]
    [SerializeField]
    private WaveSpawner waveSpawner;

    [Header("Weapon Spawn Settings")]
    [SerializeField]
    private GameObject weaponPickup;

    [SerializeField, Min(1)]
    private int spawnWave = 3;

    [Header("Runtime Status")]
    [SerializeField]
    private bool hasSpawned;

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        hasSpawned = false;

        // Keep the weapon hidden until its
        // designated wave is reached.
        if (weaponPickup != null)
        {
            weaponPickup.SetActive(false);
        }
    }

    private void Update()
    {
        // Prevent the weapon from spawning again.
        if (hasSpawned ||
            waveSpawner == null ||
            weaponPickup == null)
        {
            return;
        }

        // Stop spawning after victory.
        if (waveSpawner.IsVictory ||
            !waveSpawner.isActiveAndEnabled)
        {
            return;
        }

        // Wait until the required wave is reached.
        if (waveSpawner.CurrentWave < spawnWave)
        {
            return;
        }

        SpawnWeapon();
    }

    #endregion

    #region Weapon Spawning

    /// <summary>
    /// Reveals the collectible weapon once.
    /// </summary>
    private void SpawnWeapon()
    {
        hasSpawned = true;

        weaponPickup.SetActive(true);
    }

    #endregion
}