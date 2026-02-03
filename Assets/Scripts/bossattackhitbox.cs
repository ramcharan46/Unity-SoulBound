using UnityEngine;

/// <summary>
/// Handles damage dealt by the boss's attack hitbox.
/// (UPDATED: Attack power is set by BossController for difficulty scaling)
/// </summary>
public class BossAttackHitbox : MonoBehaviour
{
    private int attackPower; // This is now set externally by BossController

    // Public method to set the attack power from BossController
    public void SetAttackPower(int power)
    {
        attackPower = power;
        Debug.Log($"BossAttackHitbox: Attack power set to {attackPower}");
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // Only deal damage if the hitbox is currently active (controlled by BossController)
        if (!gameObject.activeSelf) return;

        if (other.CompareTag("Player")) 
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                player.TakeDamage(attackPower);
                Debug.Log($"<color=red>Boss attack hit Player for {attackPower} damage!</color>");
                // gameObject.SetActive(false); // Optionally, disable after one hit
            }
            else
            {
                Debug.LogWarning("BossAttackHitbox: Hit object tagged 'Player' but no PlayerController found!");
            }
        }
    }
}