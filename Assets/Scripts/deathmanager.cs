using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages player death, scene transitions to the death screen,
/// and resetting persistent data.
/// </summary>
public class DeathManager : MonoBehaviour
{
    public static DeathManager instance;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            // No DontDestroyOnLoad(gameObject); here if GameManagerInitializer handles it for the parent.
            // If this script is NOT on a GameManagerInitializer, then THIS script needs DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    [Header("Scene References")]
    [Tooltip("The name of your Death Screen scene (e.g., 'DeathScene').")]
    public string deathSceneName = "DeathScene";
    [Tooltip("The name of your first playable level (e.g., 'Level_1').")]
    public string firstLevelName = "Level_1"; // Used for restarting the game

    /// <summary>
    /// Call this function when the player dies.
    /// </summary>
    public void PlayerDied()
    {
        Debug.Log("Player has died! Initiating death sequence...");
        
        // Reset all persistent player data
        ResetGameData();

        // Load the Death Scene
        SceneManager.LoadScene(deathSceneName);
    }

    /// <summary>
    /// Resets all game-specific data that should not persist after death.
    /// </summary>
    private void ResetGameData()
    {
        // Reset SoulManager values
        if (SoulManager.instance != null)
        {
            SoulManager.instance.ResetCurrentSouls(); // NEW FUNCTION we need to add to SoulManager
        }

        // Reset PlayerAbilityManager values
        if (PlayerAbilityManager.instance != null)
        {
            PlayerAbilityManager.instance.ResetAbilities(); // NEW FUNCTION we need to add to PlayerAbilityManager
        }
        
        // If there are other managers or persistent data, reset them here too.
    }

    /// <summary>
    /// Call this from your DeathScene UI to restart the game.
    /// </summary>
    public void RestartGame()
    {
        SceneManager.LoadScene(firstLevelName);
    }
}