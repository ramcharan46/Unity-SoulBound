using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Controls the UI and logic for the Ability Shop scene.
/// </summary>
public class ShopManager : MonoBehaviour
{
    [Header("UI References")]
    public Text currentSoulsText;
    public Button buyDoubleJumpButton;
    public Button buyDashButton;
    public Button advanceLevelButton;

    [Header("Ability Costs")]
    public int doubleJumpCost = 50;
    public int dashCost = 75;

    void Start()
    {
        // Set up the button listeners
        buyDoubleJumpButton.onClick.AddListener(BuyDoubleJump);
        buyDashButton.onClick.AddListener(BuyDash);
        advanceLevelButton.onClick.AddListener(AdvanceLevel);

        UpdateUI();
    }

    /// <summary>
    /// Updates all UI elements, checking costs and owned abilities.
    /// </summary>
    void UpdateUI()
    {
        // Update soul text
        currentSoulsText.text = "Souls: " + SoulManager.instance.GetCurrentSouls();

        // --- Check Double Jump Button ---
        if (PlayerAbilityManager.instance.hasDoubleJump)
        {
            buyDoubleJumpButton.interactable = false; // Can't buy it again
            buyDoubleJumpButton.GetComponentInChildren<Text>().text = "Owned";
        }
        else
        {
            // Check if we can afford it
            buyDoubleJumpButton.interactable = (SoulManager.instance.GetCurrentSouls() >= doubleJumpCost);
            buyDoubleJumpButton.GetComponentInChildren<Text>().text = "";
        }

        // --- Check Dash Button ---
        if (PlayerAbilityManager.instance.hasDash)
        {
            buyDashButton.interactable = false;
            buyDashButton.GetComponentInChildren<Text>().text = "Owned";
        }
        else
        {
            buyDashButton.interactable = (SoulManager.instance.GetCurrentSouls() >= dashCost);
            buyDashButton.GetComponentInChildren<Text>().text = "";
        }
    }

    public void BuyDoubleJump()
    {
        // Try to spend the souls
        if (SoulManager.instance.SpendSouls(doubleJumpCost))
        {
            // Success! Grant the ability.
            PlayerAbilityManager.instance.hasDoubleJump = true;
            UpdateUI(); // Refresh all buttons
        }
    }

    public void BuyDash()
    {
        if (SoulManager.instance.SpendSouls(dashCost))
        {
            PlayerAbilityManager.instance.hasDash = true;
            UpdateUI();
        }
    }

    public void AdvanceLevel()
    {
        // Load the next level we stored in the static class
        if (!string.IsNullOrEmpty(LevelTransitionData.nextLevelName))
        {
            SceneManager.LoadScene(LevelTransitionData.nextLevelName);
        }
        else
        {
            Debug.LogError("No nextLevelName was set! Returning to main menu.");
            // SceneManager.LoadScene("MainMenu"); // Fallback
        }
    }
}