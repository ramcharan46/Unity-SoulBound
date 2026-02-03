using UnityEngine;

/// <summary>
/// Controls the Shade-Wisp enemy.
/// - Wanders back and forth.
/// - When it hits a wall, it stops and "idles" for a random time.
/// - After idling, it picks a new direction.
/// - Can be "killed" by the player.
/// </summary>
public class ShadeWisp : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("How fast the wisp floats.")]
    public float moveSpeed = 2f;
    [Tooltip("The layer the wisp considers a 'wall'.")]
    public LayerMask groundLayer;
    [Tooltip("The point where the wisp checks for walls.")]
    public Transform wallCheck;
    [Tooltip("How far the wall check raycast goes.")]
    public float wallCheckDistance = 0.2f;

    [Header("Wandering AI")]
    [Tooltip("The minimum time the wisp will idle after hitting a wall.")]
    public float minIdleTime = 0.5f;
    [Tooltip("The maximum time the wisp will idle after hitting a wall.")]
    public float maxIdleTime = 2.0f;

    // --- Private State ---
    private enum State
    {
        Moving,
        Idle
    }
    private State currentState;
    private float idleTimer;
    
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private bool movingRight = true;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (rb == null)
            Debug.LogError("ShadeWisp: Rigidbody2D not found!");
        if (spriteRenderer == null)
            Debug.LogError("ShadeWisp: SpriteRenderer not found!");
        if (wallCheck == null)
            Debug.LogError("ShadeWisp: WallCheck transform not assigned!");
        
        rb.gravityScale = 0; // Make sure it floats
        currentState = State.Moving; // Start by moving
    }

    void Update()
    {
        // Handle the Idle state timer
        if (currentState == State.Idle)
        {
            idleTimer -= Time.deltaTime;
            if (idleTimer <= 0f)
            {
                // Time to move again. Flip to a new direction.
                Flip();
                currentState = State.Moving;
            }
        }
    }

    void FixedUpdate()
    {
        if (currentState == State.Moving)
        {
            // 1. Move the wisp
            rb.linearVelocity = new Vector2(movingRight ? moveSpeed : -moveSpeed, 0);

            // 2. Check for a wall
            RaycastHit2D wallInfo = Physics2D.Raycast(wallCheck.position, Vector2.right * (movingRight ? 1 : -1), wallCheckDistance, groundLayer);

            if (wallInfo.collider != null)
            {
                // 3. If wall hit, stop and go to Idle state
                currentState = State.Idle;
                idleTimer = Random.Range(minIdleTime, maxIdleTime); // Set random idle time
                rb.linearVelocity = Vector2.zero; // Stop moving
            }
        }
        else
        {
            // Make sure we are stopped
            rb.linearVelocity = Vector2.zero;
        }
    }

    /// <summary>
    /// Flips the wisp's direction and sprite.
    /// </summary>
    private void Flip()
    {
        movingRight = !movingRight;
        spriteRenderer.flipX = !spriteRenderer.flipX;
        
        // Also flip the wallCheck object so it's always in front
        wallCheck.localPosition = new Vector3(-wallCheck.localPosition.x, wallCheck.localPosition.y, wallCheck.localPosition.z);
    }

    /// <summary>
    /// This function is called by the PlayerController when the wisp is hit.
    /// </summary>
    public void Die()
    {
        // Tell the SoulManager to add one soul
        if (SoulManager.instance != null)
        {
            SoulManager.instance.AddSouls(1);
        }

        // Play a particle effect, sound, etc. (For later)

        // Destroy the wisp
        Destroy(gameObject);
    }
}