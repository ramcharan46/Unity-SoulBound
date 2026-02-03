using UnityEngine;

/// <summary>
/// A persistent singleton to track which abilities the player has unlocked.
/// </summary>
public class PlayerAbilityManager : MonoBehaviour
{
    // --- Singleton Setup ---
    public static PlayerAbilityManager instance;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    // -------------------------

    // --- Ability Flags ---
    // Add a boolean for every ability you want to sell
    public bool hasDoubleJump = false;
    public bool hasDash = false;
    public bool hasWallSlide = false;

    public void ResetAbilities() // NEW FUNCTION
    {
        hasDoubleJump = false;
        hasDash = false;
        hasWallSlide = false;
    }
}