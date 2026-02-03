using UnityEngine;

/// <summary>
/// Moves a background layer based on the PLAYER'S INPUT to create a parallax effect.
/// This version is driven by the PlayerController's input, not its position.
/// This allows the background to scroll even if the player is pushing against a wall.
/// It moves in the REVERSE direction and tiles INFINITELY.
///
/// !! CRITICAL SETUP !!
/// 1. Attach this script to each background layer you want to scroll.
/// 2. This GameObject MUST have a SpriteRenderer component.
/// 3. The Sprite used must be seamless/tileable for the effect to look right.
/// 4. Set the "Parallax Effect" value.
/// 5. It will automatically find your PlayerController, but it's best to drag it
///    into the "Player Controller" slot in the Inspector.
/// </summary>
public class ParallaxBackground : MonoBehaviour
{
    [Tooltip("How much this layer scrolls relative to the player. (0=None, 1=Moves with player)")]
    public float parallaxEffect;
    [Tooltip("Drag your Player GameObject (with the PlayerController script) here.")]
    public PlayerController playerController;

    private float startPosX; // The initial X position of this background
    private float startPosY; // The initial Y position of this background
    private float spriteWidth; // The width of this background sprite
    
    private float virtualScrollX = 0f; // This will track the "intended" scroll
    private float playerMoveSpeed = 7f; // Default speed, will update from player

    void Start()
    {
        // Try to find the player controller if not assigned
        if (playerController == null)
        {
            playerController = FindFirstObjectByType<PlayerController>();
        }
        
        if (playerController == null)
        {
            Debug.LogError("ParallaxBackground: PlayerController not found! Please assign it in the Inspector.");
            this.enabled = false;
            return;
        }
        
        // Store the player's speed to make the scroll feel correct
        playerMoveSpeed = playerController.moveSpeed;

        // Get the SpriteRenderer to find the width
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            Debug.LogError("ParallaxBackground: No SpriteRenderer found on this GameObject! Infinite scrolling requires a SpriteRenderer.");
            this.enabled = false;
            return;
        }
        spriteWidth = sr.bounds.size.x;

        // Store the starting positions
        startPosX = transform.position.x;
        startPosY = transform.position.y;
    }

    void LateUpdate()
    {
        if (playerController == null) return;

        // --- Virtual Scroll ---
        // Accumulate the player's *input* (not position) to create a virtual scroll value.
        // We multiply by player's speed to make the parallax match their "intended" speed.
        virtualScrollX += playerController.horizontalInput * Time.deltaTime * playerMoveSpeed;
        
        // --- NEW Infinite Tiling & Movement Logic ---
        
        // 1. Calculate the total distance the background *should* have moved.
        float distance = virtualScrollX * parallaxEffect;

        // 2. Use the modulo (%) operator to get just the "remainder" of that distance
        //    after dividing by the sprite's width. This is what creates the loop!
        float offset = distance % spriteWidth;

        // 3. Apply the position. We subtract the offset from the start position
        //    to move it in the reverse direction.
        transform.position = new Vector3(startPosX - offset, startPosY, transform.position.z);
    }
}