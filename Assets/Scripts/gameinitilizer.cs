using UnityEngine;

/// <summary>
/// Ensures this GameObject (and its children/components) persists across scenes.
/// Should be placed on a top-level GameManager object in your very first scene.
/// </summary>
public class GameManagerInitializer : MonoBehaviour
{
    public static GameManagerInitializer instance; // Optional: if you need a ref to the GameManager itself

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject); // THIS IS THE KEY!
        }
        else
        {
            Destroy(gameObject); // Destroy duplicates if another one tries to load
        }
    }
}