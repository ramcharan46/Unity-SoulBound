using UnityEngine;
using UnityEngine.SceneManagement; // Required for loading scenes

/// <summary>
/// When the player touches this portal, it loads the Shop scene.
/// </summary>
public class PortalGate : MonoBehaviour
{
    [Header("Level Settings")]
    [Tooltip("The build name of the scene this portal leads to (e.g., 'Level_2')")]
    public string nextLevelName;
    
    [Tooltip("The build name of your shop/upgrade scene (e.g., 'ShopScene')")]
    public string shopSceneName = "ShopScene";

    private bool hasBeenTriggered = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Check if the player (with the PlayerController) entered
        if (other.GetComponent<PlayerController>() != null && !hasBeenTriggered)
        {
            hasBeenTriggered = true; // Prevent multiple triggers

            // --- IMPORTANT ---
            // We need to tell the game what level to load *after* the shop.
            // We'll store this name in a simple static variable.
            LevelTransitionData.nextLevelName = nextLevelName;
            
            // Load the shop
            SceneManager.LoadScene(shopSceneName);
        }
    }
}

/// <summary>
/// A simple static class to hold data between scene loads.
/// </summary>
public static class LevelTransitionData
{
    public static string nextLevelName;
}