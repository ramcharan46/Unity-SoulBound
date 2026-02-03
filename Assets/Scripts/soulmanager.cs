using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement; 

/// <summary>
/// A persistent singleton manager to track player souls.
/// 'currentSouls' is spendable currency and now also acts as player health.
/// 'totalSouls' is the permanent score for boss difficulty.
/// (UPDATED: Current souls persist across level progression, reset on same-scene retry)
/// </summary>
public class SoulManager : MonoBehaviour
{
    // --- Singleton Setup ---
    public static SoulManager instance;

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

    [Tooltip("The UI Text element that displays the soul count. Will be re-assigned dynamically.")]
    public Text soulTextUI; 

    [Tooltip("Initial souls granted to the player at the start of a new run or on reset.")]
    public int startingSouls = 100;

    private int currentSouls; 
    private int totalSoulsEverCollected = 0; 
    private int lastSceneIndex = -1; // NEW: To track the last loaded scene's index

    private const int BASE_HEALTH_PER_SOUL = 1; 

    // --- Public Properties ---
    public int CurrentSouls
    {
        get { return currentSouls; }
        private set 
        { 
            currentSouls = Mathf.Max(0, value); 
            UpdateSoulUI(); 
        }
    }

    public int TotalSoulsEverCollected 
    {
        get { return totalSoulsEverCollected; }
        private set { totalSoulsEverCollected = value; }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
        LoadSoulData();
        // Set initial current souls if it's the very first time the game starts
        // or if it was explicitly reset.
        if (currentSouls == 0 && totalSoulsEverCollected == 0 && lastSceneIndex == -1)
        {
             CurrentSouls = startingSouls; 
        }
        // If currentSouls is 0 here, it means the player died but totalSouls are present.
        // This is handled better by OnSceneLoaded, so we don't force a reset here anymore.

        // Initialize lastSceneIndex to the current scene after initial setup
        lastSceneIndex = SceneManager.GetActiveScene().buildIndex;
        UpdateSoulUI(); 
    }

    /// <summary>
    /// This method is called every time a new scene is loaded.
    /// </summary>
    /// <param name="scene">The loaded scene.</param>
    /// <param name="mode">The LoadSceneMode.</param>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log($"SoulManager: Scene loaded: {scene.name} (Index: {scene.buildIndex}).");
        
        // Try to find the Soul Text UI in the newly loaded scene
        FindSoulTextUI();

        // --- NEW: Logic to determine if it's a retry or level progression ---
        if (scene.buildIndex == lastSceneIndex) // Same scene loaded, likely a retry
        {
            Debug.Log("SoulManager: Same scene reloaded (retry). Resetting current souls to starting amount.");
            CurrentSouls = startingSouls; // Reset current souls to starting amount for a retry
        }
        else // Different scene loaded, likely a new level progression
        {
            Debug.Log("SoulManager: New scene loaded (level progression). Keeping current souls.");
            // CurrentSouls value is preserved; no reset needed.
            // Ensure UI is updated in case currentSouls changed internally (e.g., from damage)
            UpdateSoulUI();
        }
        
        lastSceneIndex = scene.buildIndex; // Update for the next scene load
    }

    /// <summary>
    /// Attempts to find the Soul Text UI in the current scene.
    /// </summary>
    private void FindSoulTextUI()
    {
        GameObject uiObject = GameObject.FindWithTag("SoulTextUI"); 
        if (uiObject != null)
        {
            Text foundText = uiObject.GetComponent<Text>();
            if (foundText != null)
            {
                soulTextUI = foundText;
                Debug.Log("SoulManager: Successfully re-assigned soulTextUI.");
                UpdateSoulUI(); 
            }
            else
            {
                Debug.LogWarning("SoulManager: Found GameObject with 'SoulTextUI' tag, but it has no Text component.");
            }
        }
        else
        {
            Debug.LogWarning("SoulManager: Could not find GameObject with 'SoulTextUI' tag in the current scene. UI will not update.");
        }
    }

    public void AddSouls(int amount)
    {
        if (amount < 0)
        {
            Debug.LogWarning("Attempted to add negative souls. Use SpendSouls/SpendSoulsAsHealth instead.");
            return;
        }
        CurrentSouls += amount;
        TotalSoulsEverCollected += amount; 
        SaveSoulData(); 
        Debug.Log($"Souls added: {amount}. Current: {CurrentSouls}. Total Ever: {TotalSoulsEverCollected}");
    }

    public bool SpendSouls(int amount)
    {
        if (amount < 0)
        {
            Debug.LogWarning("Attempted to spend negative souls. Use AddSouls instead.");
            return false;
        }
        if (CurrentSouls >= amount)
        {
            CurrentSouls -= amount;
            Debug.Log($"Souls spent: {amount}. Remaining: {CurrentSouls}");
            return true;
        }
        Debug.Log("Not enough souls to spend.");
        return false;
    }

    public int GetCurrentSouls()
    {
        return CurrentSouls;
    }

    public bool SpendSoulsAsHealth(int damageAmount)
    {
        if (damageAmount < 0)
        {
            Debug.LogWarning("Attempted to deal negative damage. Use AddSouls for healing.");
            return true; 
        }

        CurrentSouls -= damageAmount;
        Debug.Log($"Player took {damageAmount} damage. Current Souls (Health): {CurrentSouls}");
        
        if (CurrentSouls <= 0)
        {
            CurrentSouls = 0; 
            Debug.Log("Player souls depleted. Player is dead.");
            return false; 
        }
        return true; 
    }

    void UpdateSoulUI()
    {
        if (soulTextUI != null)
        {
            soulTextUI.text = $"Souls: {CurrentSouls}";
        }
        else
        {
            // Attempt to find it if it's null before warning
            FindSoulTextUI(); 
            if (soulTextUI != null) 
            {
                soulTextUI.text = $"Souls: {CurrentSouls}";
            }
        }
    }

    public void ResetCurrentSouls()
    {
        CurrentSouls = startingSouls;
        UpdateSoulUI();
    }

    public void ResetAllSoulData()
    {
        currentSouls = startingSouls;
        totalSoulsEverCollected = 0;
        SaveSoulData();
        UpdateSoulUI();
        Debug.Log("All soul data reset.");
    }

    // --- Persistence ---
    private const string TOTAL_SOULS_KEY = "TotalSoulsEverCollected";

    void SaveSoulData()
    {
        PlayerPrefs.SetInt(TOTAL_SOULS_KEY, TotalSoulsEverCollected);
        PlayerPrefs.Save();
    }

    void LoadSoulData()
    {
        TotalSoulsEverCollected = PlayerPrefs.GetInt(TOTAL_SOULS_KEY, 0);
        // CurrentSouls is not loaded here; it's managed by Start() and OnSceneLoaded based on game state.
    }
}