using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the UI in the Death Scene.
/// </summary>
public class DeathSceneUI : MonoBehaviour
{
    public Button restartButton;

    void Start()
    {
        // Add listener to the restart button
        restartButton.onClick.AddListener(RestartGame);

        // Ensure the DeathManager instance exists for restart functionality
        if (DeathManager.instance == null)
        {
            Debug.LogError("DeathManager not found! Restart functionality will not work. Ensure GameManager with DeathManager is in your starting scene.");
        }
    }

    void RestartGame()
    {
        if (DeathManager.instance != null)
        {
            DeathManager.instance.RestartGame();
        }
    }
}