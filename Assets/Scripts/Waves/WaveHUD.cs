
using TMPro;
using UnityEngine;

/// <summary>
/// Updates the gameplay HUD with the starting objective,
/// current wave, and number of enemies remaining.
/// Gets wave information from the WaveSpawner.
/// </summary>
public class WaveHUD : MonoBehaviour
{
    #region Serialized Fields

    [Header("Wave Manager")]
    [SerializeField] private WaveSpawner waveSpawner;

    [Header("HUD Text References")]
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text enemiesRemainingText;

    #endregion

    #region Private Fields

    private int lastWave = -1;
    private int lastTotalWaves = -1;
    private int lastEnemyCount = -1;
    private bool lastVictoryState;
    private bool lastWaveSpawnerActive;

    #endregion

    #region Unity Lifecycle Methods

    private void Awake()
    {
        // Find the WaveSpawner if one was not assigned.
        // Include inactive objects because the Wave Manager
        // remains disabled until the security door opens.
        if (waveSpawner == null)
        {
            waveSpawner = FindFirstObjectByType<WaveSpawner>(
                FindObjectsInactive.Include
            );
        }
    }

    private void Update()
    {
        // Stop updating if the WaveSpawner is missing.
        if (waveSpawner == null)
        {
            return;
        }

        UpdateWaveText();
        UpdateEnemyCount();
    }

    #endregion

    #region Wave Display

    /// <summary>
    /// Displays the starting objective, current wave,
    /// total waves, and victory message.
    /// </summary>
    private void UpdateWaveText()
    {
        if (waveText == null)
        {
            return;
        }

        int currentWave = waveSpawner.CurrentWave;
        int totalWaves = waveSpawner.TotalWaves;
        bool isVictory = waveSpawner.IsVictory;
        bool isWaveSpawnerActive =
            waveSpawner.isActiveAndEnabled;

        // Only update the text when the gameplay state changes.
        if (currentWave == lastWave &&
            totalWaves == lastTotalWaves &&
            isVictory == lastVictoryState &&
            isWaveSpawnerActive == lastWaveSpawnerActive)
        {
            return;
        }

        lastWave = currentWave;
        lastTotalWaves = totalWaves;
        lastVictoryState = isVictory;
        lastWaveSpawnerActive = isWaveSpawnerActive;

        if (isVictory)
        {
            waveText.text = "VICTORY!";
        }
        else if (!isWaveSpawnerActive)
        {
            // Guide the player toward the security door
            // before the Wave Manager becomes active.
            waveText.text =
                "GET READY!\n" +
                "<size=60%>Open the security door to begin.</size>";
        }
        else if (currentWave == 0)
        {
            // The door is open, but combat has not started.
            waveText.text = "GET READY!";
        }
        else
        {
            // Display the active wave and total wave count.
            waveText.text =
                "WAVE " + currentWave + " / " + totalWaves;
        }
    }

    #endregion

    #region Enemy Counter

    /// <summary>
    /// Displays the number of living enemies
    /// currently tracked by the WaveSpawner.
    /// </summary>
    private void UpdateEnemyCount()
    {
        if (enemiesRemainingText == null)
        {
            return;
        }

        // Display a completion message after victory.
        if (waveSpawner.IsVictory)
        {
            enemiesRemainingText.text = "ALL ENEMIES DEFEATED!";
            return;
        }

        int enemyCount = waveSpawner.EnemiesRemaining;

        // Avoid updating the text when the count has not changed.
        if (enemyCount == lastEnemyCount)
        {
            return;
        }

        lastEnemyCount = enemyCount;

        // Keep the enemy counter short for the HUD corner.
        enemiesRemainingText.text = "ENEMIES: " + enemyCount;
    }

    #endregion
}
