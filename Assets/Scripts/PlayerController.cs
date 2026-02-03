using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

/// <summary>
/// A comprehensive controller for a 2D slime protagonist.
/// (VERSION 13: Player Red Flicker on Damage)
/// - Player's sprite now flickers red when taking damage.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 7f;
    public float jumpForce = 14f;
    public float doubleJumpForce = 12f;

    [Header("Jump Settings")]
    public float jumpCooldown = 0.5f;
    private float lastJumpTime = -1f;
    
    public float doubleJumpCooldown = 0.3f;
    private float lastDoubleJumpTime = -1f;

    private bool jumpRequested = false;
    private bool canPerformDoubleJump = false;

    [Header("Dash Settings")]
    public float dashForce = 20f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 1.0f;
    private float lastDashTime = -1f;
    private bool isDashing = false;

    [Header("Slime Visuals")]
    public Transform spriteTransform; 
    public Animator animator; 
    public float visualLerpSpeed = 20f;
    public float airStretchFactor = 0.08f;
    public Vector2 dashStretchScale = new Vector2(2.0f, 0.5f);
    public float walkWobbleSpeed = 20f;
    public float walkWobbleAmount = 0.1f;
    
    [Header("Attack Hitbox")]
    public Transform attackPoint;
    public float attackRadius = 0.5f;
    public LayerMask enemyLayer;
    public float attackDuration = 0.3f; 

    [Header("Audio Settings")] 
    public AudioSource audioSource; 
    public AudioClip swipeSoundClip; 

    // --- DEATH SETTINGS ---
    [Header("Death Settings")]
    [Tooltip("The TAG (e.g., 'Obstacle') that will instantly kill the player upon collision/trigger.")]
    public string obstacleTag = "Obstacle"; 
    [Tooltip("The Y-coordinate below which the player will instantly die (e.g., falling off the world).")]
    public float deathYBoundary = -10f;
    [Tooltip("Set to true to instantly deactivate the player GameObject upon death.")]
    public bool deactivateOnDeath = true; 

    [Header("Damage Settings")]
    [Tooltip("Time in seconds player is invulnerable after taking damage.")]
    public float invulnerabilityDuration = 0.5f;
    private float lastDamageTime = -Mathf.Infinity; 
    
    [Tooltip("Duration the player flickers red after taking damage.")] // NEW
    public float damageFlickerDuration = 0.5f; // Should ideally match invulnerabilityDuration
    [Tooltip("How fast the player flickers (color change interval).")] // NEW
    public float flickerInterval = 0.1f; // NEW

    // --- Private State Variables ---
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer; // We already have this reference
    public float horizontalInput;
    private Vector3 originalScale;
    private bool isAttacking = false;
    private Vector3 visualTargetScale = Vector3.one;
    private bool isDead = false;
    private Color originalSpriteColor; // NEW: Store the player's original sprite color

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        if (spriteTransform != null)
        {
            spriteRenderer = spriteTransform.GetComponent<SpriteRenderer>();
            animator = spriteTransform.GetComponent<Animator>(); 
            originalScale = spriteTransform.localScale;
            visualTargetScale = originalScale;

            if (spriteRenderer != null) // NEW: Store original color
            {
                originalSpriteColor = spriteRenderer.color;
            }

            if (animator == null)
            {
                Debug.LogError("PlayerController: Animator not found on spriteTransform! Attack animation will not play.");
            }
        }
        else
        {
            Debug.LogError("PlayerController: Sprite Transform not assigned!");
        }
        
        if (attackPoint == null)
            Debug.LogError("PlayerController: Attack Point Transform not assigned!");
        
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                Debug.LogWarning("PlayerController: No AudioSource found on player. Adding one automatically.");
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }
        audioSource.playOnAwake = false; 
        audioSource.spatialBlend = 0; 

        if (PlayerAbilityManager.instance == null)
        {
            Debug.LogWarning("PlayerAbilityManager not found! Abilities may not work. Make sure it's on a GameManager.");
        }
        if (DeathManager.instance == null)
        {
            Debug.LogError("DeathManager not found! Player death will not be handled.");
        }
        if (SoulManager.instance == null) 
        {
            Debug.LogError("SoulManager not found! Player health (souls) will not be tracked.");
        }
    }

    void Update()
    {
        if (isDead) return;

        if (transform.position.y < deathYBoundary)
        {
            Debug.Log("Player fell off the map!");
            Die();
            return;
        }

        if (isAttacking || isDashing)
        {
            horizontalInput = 0; 
            return;
        }

        horizontalInput = Input.GetAxis("Horizontal");

        if (Input.GetButtonDown("Jump"))
        {
            if (Time.time >= lastJumpTime + jumpCooldown)
            {
                jumpRequested = true;
                lastJumpTime = Time.time;
                canPerformDoubleJump = true;
            }
            else if (PlayerAbilityManager.instance != null && PlayerAbilityManager.instance.hasDoubleJump && canPerformDoubleJump && Time.time >= lastDoubleJumpTime + doubleJumpCooldown)
            {
                jumpRequested = true;
                canPerformDoubleJump = false;
                lastDoubleJumpTime = Time.time;
            }
        }

        if (Input.GetButtonUp("Jump") && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f);
        }

        if (Input.GetButtonDown("Fire2") && PlayerAbilityManager.instance != null && PlayerAbilityManager.instance.hasDash && Time.time >= lastDashTime + dashCooldown)
        {
            StartCoroutine(Dash());
        }

        if (Input.GetButtonDown("Fire1"))
        {
            StartCoroutine(AttackBasic());
        }
    }

    void FixedUpdate()
    {
        if (isDead)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (isAttacking || isDashing)
        {
            if (isDashing)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0); 
            }
            else
            {
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y); 
            }
            return;
        }
        
        float targetVelocityX = horizontalInput * moveSpeed;
        rb.linearVelocity = new Vector2(targetVelocityX, rb.linearVelocity.y);

        if (jumpRequested)
        {
            float currentJumpForce = jumpForce;

            if (PlayerAbilityManager.instance.hasDoubleJump && !canPerformDoubleJump && Time.time >= lastJumpTime + jumpCooldown + 0.05f)
            {
                currentJumpForce = doubleJumpForce;
            }
            
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f); 
            rb.AddForce(new Vector2(0f, currentJumpForce), ForceMode2D.Impulse);
            
            jumpRequested = false;
        }

        if (spriteRenderer != null && animator != null && !isAttacking && !isDashing) 
        {
            if (horizontalInput > 0.1f)
                spriteRenderer.flipX = false;
            else if (horizontalInput < -0.1f)
                spriteRenderer.flipX = true;
        }
    }

    void LateUpdate()
    {
        if (spriteTransform == null) return;
        if (isDead) return;

        if (isAttacking || isDashing) return; 
        
        // Only apply visual changes if not currently flickering from damage
        if (spriteRenderer != null && spriteRenderer.color == originalSpriteColor) 
        {
            visualTargetScale = originalScale;

            if (Mathf.Abs(rb.linearVelocity.y) > 0.1f) 
            {
                float stretch = 1.0f + Mathf.Abs(rb.linearVelocity.y) * airStretchFactor;
                float squash = 1.0f - Mathf.Abs(rb.linearVelocity.y) * (airStretchFactor * 0.5f);
                visualTargetScale = new Vector3(
                    originalScale.x * squash,
                    originalScale.y * stretch,
                    originalScale.z
                );
            }
            else if (Mathf.Abs(horizontalInput) > 0.1f) 
            {
                float wobble = 1.0f + (Mathf.Sin(Time.time * walkWobbleSpeed) * walkWobbleAmount);
                float antiWobble = 1.0f + (Mathf.Sin(Time.time * walkWobbleSpeed) * -walkWobbleAmount * 0.5f);
                visualTargetScale = new Vector3(
                    originalScale.x * antiWobble,
                    originalScale.y * wobble,
                    originalScale.z
                );
            }

            spriteTransform.localScale = Vector3.Lerp(
                spriteTransform.localScale,
                visualTargetScale,
                Time.deltaTime * visualLerpSpeed
            );
        }
    }
    
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead) return;

        if (collision.gameObject.CompareTag(obstacleTag))
        {
            Debug.Log("Instant Death: Collided with Tagged Obstacle!");
            Die();
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead) return;

        if (other.gameObject.CompareTag(obstacleTag))
        {
            Debug.Log("Instant Death: Triggered Tagged Obstacle!");
            Die();
        }
    }

    public void TakeDamage(int damageAmount) 
    {
        if (isDead || Time.time < lastDamageTime + invulnerabilityDuration) return; 

        lastDamageTime = Time.time; 

        if (SoulManager.instance != null)
        {
            bool playerAlive = SoulManager.instance.SpendSoulsAsHealth(damageAmount);
            if (!playerAlive)
            {
                Die(); 
            }
            else // Player is still alive, start flicker
            {
                StartCoroutine(DamageFlickerRoutine()); // NEW: Start flicker coroutine
            }
        }
        else
        {
            Debug.LogError("PlayerController: SoulManager instance not found. Cannot process damage.");
            Die(); 
        }
    }

    private IEnumerator DamageFlickerRoutine() // NEW: Coroutine for visual feedback
    {
        if (spriteRenderer == null) yield break;

        float flickerEndTime = Time.time + damageFlickerDuration;
        Color redFlickerColor = Color.red; // Or a custom dark red: new Color(0.7f, 0, 0, 1f);

        while (Time.time < flickerEndTime)
        {
            spriteRenderer.color = (spriteRenderer.color == originalSpriteColor) ? redFlickerColor : originalSpriteColor;
            yield return new WaitForSeconds(flickerInterval);
        }

        spriteRenderer.color = originalSpriteColor; // Ensure sprite is reset to original color
    }

    private void Die()
    {
        if (isDead) return;

        isDead = true;
        Debug.Log("Player has died!");
        
        rb.linearVelocity = Vector2.zero;
        rb.isKinematic = true; 
        
        if (deactivateOnDeath)
        {
            gameObject.SetActive(false); 
        }
        else
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = originalSpriteColor; // Reset color on death
                spriteTransform.localScale = originalScale; 
            }
        }

        if (DeathManager.instance != null)
        {
            DeathManager.instance.PlayerDied();
        }
        else
        {
            Debug.LogError("DeathManager instance not found! Cannot handle player death correctly.");
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); 
        }
    }

    // --- COROUTINES (Attacks and Dashes) ---

    private IEnumerator AttackBasic()
    {
        isAttacking = true;
        horizontalInput = 0; 

        if (animator != null)
        {
            animator.SetTrigger("attack"); 
        }

        if (audioSource != null && swipeSoundClip != null)
        {
            audioSource.PlayOneShot(swipeSoundClip);
        }
        else if (audioSource == null)
        {
            Debug.LogWarning("PlayerController: AudioSource not assigned/found for playing swipe sound.");
        }
        else if (swipeSoundClip == null)
        {
            Debug.LogWarning("PlayerController: Swipe sound clip not assigned.");
        }

        CheckAttackHitbox();

        yield return new WaitForSeconds(attackDuration);

        isAttacking = false;
    }

    private IEnumerator Dash()
    {
        isDashing = true;
        lastDashTime = Time.time;
        horizontalInput = 0;
        rb.linearVelocity = Vector2.zero;

        float dashDirection = spriteRenderer.flipX ? -1f : 1f;
        Vector2 dashVelocity = new Vector2(dashDirection * dashForce, 0f);

        rb.linearVelocity = dashVelocity;

        Vector3 stretch = new Vector3(originalScale.x * dashStretchScale.x, originalScale.y * dashStretchScale.y, originalScale.z);
        if (spriteRenderer.flipX)
            stretch.x = -stretch.x;
        spriteTransform.localScale = stretch;

        yield return new WaitForSeconds(dashDuration);

        rb.linearVelocity = Vector2.zero;
        spriteTransform.localScale = originalScale;
        isDashing = false;
    }
    
    // --- UTILITY FUNCTIONS ---

    private void CheckAttackHitbox()
    {
        if (attackPoint == null) return;

        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(attackPoint.position, attackRadius, enemyLayer);
        
        foreach(Collider2D enemy in hitEnemies)
        {
            ShadeWisp wisp = enemy.GetComponent<ShadeWisp>();
            if (wisp != null)
            {
                wisp.Die();
            }
            
            BossController boss = enemy.GetComponent<BossController>();
            if (boss != null)
            {
                int playerDamageToBoss = 5; 
                boss.TakeDamage(playerDamageToBoss);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        if (attackPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
        }
    }
}