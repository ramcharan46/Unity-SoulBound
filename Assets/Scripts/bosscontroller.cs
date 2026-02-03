using UnityEngine;
using System.Collections;

/// <summary>
/// Controls the movement, attack patterns, and animations of the boss.
/// (REVISED: Boss Health & Attack scaled by SoulManager.TotalSoulsEverCollected)
/// </summary>
public class BossController : MonoBehaviour
{
    [Header("Boss References")]
    public Rigidbody2D rb;
    public Animator animator;
    public Transform playerTransform;
    public SpriteRenderer spriteRenderer;
    public GameObject attackHitbox; // Assign the AttackHitbox child here

    [Header("Boss Health & Difficulty Scaling")]
    public int baseBossHealth = 5;
    [Tooltip("Multiplier for boss health based on total souls. e.g., 0.4 means 40% of total souls added to base health.")]
    public float healthSoulMultiplier = 0.4f; 
    private int maxBossHealth;
    private int currentBossHealth;
    public int BaseBossAttackPower = 10;
    [Tooltip("Multiplier for boss attack power based on total souls. e.g., 0.05 means 5% of total souls added to base attack.")]
    public float attackSoulMultiplier = 0.05f;
    private int calculatedBossAttackPower;

    [Header("Movement Settings")]
    public float runSpeed = 3f;
    [Tooltip("The outer range where the boss will start chasing the player (or break patrol).")]
    public float detectionRange = 8f; 
    [Tooltip("The inner range where the boss will stop moving towards the player and potentially idle/attack.")]
    public float stopChaseDistance = 3.5f; 
    [Tooltip("The innermost range where the boss will initiate an attack.")]
    public float attackRange = 3f; 

    [Header("Attack Settings")]
    [Tooltip("Time between the start of an attack animation and when the hitbox becomes active.")]
    public float attackDelay = 0.5f; 
    [Tooltip("Duration the attack hitbox stays active.")]
    public float attackActiveDuration = 0.2f; 
    [Tooltip("Cooldown time between attacks.")]
    public float attackCooldown = 2f;
    private float lastAttackTime = -Mathf.Infinity; 

    [Header("Patrol Settings")]
    public bool enablePatrol = false;
    public Transform[] patrolPoints; 
    public float patrolSpeed = 2f;
    public float patrolWaitTime = 1f;
    private int currentPatrolPointIndex = 0;
    private Coroutine patrolCoroutine; 
    private Coroutine attackCoroutine; 
    private Coroutine hitStunCoroutine; 

    // --- Boss States ---
    public enum BossState
    {
        Idle,
        Patrol,
        Chase,
        Attack,
        Hit, 
        Dead 
    }
    public BossState currentState = BossState.Idle;

    private bool isFacingRight = true;
    private bool isStunned = false; 

    void Awake() 
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (animator == null) animator = GetComponent<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (attackHitbox != null)
        {
            attackHitbox.SetActive(false); 
        } else {
            Debug.LogError("BossController: Attack Hitbox not assigned! Boss won't be able to deal damage.");
        }

        if (attackRange > stopChaseDistance)
        {
            Debug.LogWarning("BossController: attackRange is greater than stopChaseDistance. Adjusting attackRange to be equal to stopChaseDistance. Please review Inspector values.");
            attackRange = stopChaseDistance;
        }
    }

    void Start()
    {
        FindPlayer(); 
        InitializeBossStats(); // NEW: Calculate health and attack based on player's total souls
        ChangeState(BossState.Idle); // Start in Idle, then patrol if enabled
    }

    void InitializeBossStats()
    {
        if (SoulManager.instance != null)
        {
            int totalSouls = SoulManager.instance.TotalSoulsEverCollected;
            
            // Calculate Max Health
            maxBossHealth = baseBossHealth + Mathf.FloorToInt(totalSouls * healthSoulMultiplier);
            currentBossHealth = maxBossHealth;
            Debug.Log($"Boss Initialized: Total Souls Ever Collected = {totalSouls}, Max Health = {maxBossHealth}");

            // Calculate Attack Power
            calculatedBossAttackPower = BaseBossAttackPower + Mathf.FloorToInt(totalSouls * attackSoulMultiplier);
            Debug.Log($"Boss Initialized: Base Attack = {BaseBossAttackPower}, Scaled Attack Power = {calculatedBossAttackPower}");

            // Pass attack power to the hitbox script
            BossAttackHitbox hitboxScript = attackHitbox.GetComponent<BossAttackHitbox>();
            if (hitboxScript != null)
            {
                hitboxScript.SetAttackPower(calculatedBossAttackPower);
            }
            else
            {
                Debug.LogError("BossController: BossAttackHitbox script not found on attackHitbox GameObject!");
            }
        }
        else
        {
            Debug.LogError("BossController: SoulManager instance not found! Boss stats will not scale.");
            maxBossHealth = baseBossHealth;
            currentBossHealth = maxBossHealth;
            calculatedBossAttackPower = BaseBossAttackPower;
        }
    }

    void Update()
    {
        if (playerTransform == null)
        {
            FindPlayer();
            if (playerTransform == null) return; 
        }

        if (isStunned || currentState == BossState.Attack || currentState == BossState.Dead) return; 

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

        switch (currentState)
        {
            case BossState.Idle:
                if (enablePatrol && patrolPoints.Length > 0 && patrolCoroutine == null) 
                {
                    ChangeState(BossState.Patrol);
                }
                else if (distanceToPlayer < detectionRange) 
                {
                    ChangeState(BossState.Chase);
                }
                break;

            case BossState.Patrol:
                if (distanceToPlayer < detectionRange) 
                {
                    ChangeState(BossState.Chase);
                }
                break;

            case BossState.Chase:
                if (distanceToPlayer <= attackRange && Time.time >= lastAttackTime + attackCooldown)
                {
                    ChangeState(BossState.Attack);
                }
                else if (distanceToPlayer <= stopChaseDistance && Time.time < lastAttackTime + attackCooldown)
                {
                    ChangeState(BossState.Idle); 
                }
                else if (distanceToPlayer > detectionRange + 1f) 
                {
                    if (enablePatrol && patrolPoints.Length > 0)
                    {
                        ChangeState(BossState.Patrol);
                    }
                    else
                    {
                        ChangeState(BossState.Idle);
                    }
                }
                break;
            case BossState.Hit:
                // Handled by HitStunRoutine
                break;
        }
    }

    void FixedUpdate()
    {
        if (isStunned || currentState == BossState.Attack || currentState == BossState.Dead)
        {
            rb.linearVelocity = Vector2.zero; 
            return;
        }

        switch (currentState)
        {
            case BossState.Chase:
                MoveTowardsPlayer();
                break;
            case BossState.Patrol:
                // Movement is handled by PatrolRoutine coroutine
                break;
            case BossState.Idle:
                rb.linearVelocity = Vector2.zero; 
                break;
            default:
                rb.linearVelocity = Vector2.zero;
                break;
        }
    }

    void ChangeState(BossState newState)
    {
        if (currentState == newState) return;

        Debug.Log($"<color=orange>BOSS STATE CHANGE: {currentState} -> {newState}</color>");

        // --- Exit Current State ---
        switch (currentState)
        {
            case BossState.Patrol:
                if (patrolCoroutine != null)
                {
                    StopCoroutine(patrolCoroutine);
                    patrolCoroutine = null;
                }
                rb.linearVelocity = Vector2.zero; 
                animator.SetTrigger("b_idle"); 
                break;
            case BossState.Attack:
                if (attackCoroutine != null)
                {
                    StopCoroutine(attackCoroutine);
                    attackCoroutine = null;
                }
                if (attackHitbox != null) attackHitbox.SetActive(false); 
                rb.linearVelocity = Vector2.zero; 
                break;
            case BossState.Hit:
                if (hitStunCoroutine != null)
                {
                    StopCoroutine(hitStunCoroutine);
                    hitStunCoroutine = null;
                }
                isStunned = false; 
                rb.linearVelocity = Vector2.zero; 
                animator.SetTrigger("b_idle"); 
                break;
            case BossState.Dead:
                // Nothing specific to exit from Death, as it's typically a final state
                break;
        }

        currentState = newState;
        // --- Enter New State ---
        switch (currentState)
        {
            case BossState.Idle:
                animator.SetTrigger("b_idle");
                rb.linearVelocity = Vector2.zero;
                break;
            case BossState.Patrol:
                animator.SetTrigger("b_run"); 
                patrolCoroutine = StartCoroutine(PatrolRoutine());
                break;
            case BossState.Chase:
                animator.SetTrigger("b_run");
                break;
            case BossState.Attack:
                attackCoroutine = StartCoroutine(AttackRoutine());
                break;
            case BossState.Hit:
                isStunned = true;
                animator.SetTrigger("b_hit");
                hitStunCoroutine = StartCoroutine(HitStunRoutine(0.5f)); 
                break;
            case BossState.Dead:
                rb.linearVelocity = Vector2.zero;
                rb.isKinematic = true; // Stop all physics movement
                if (animator != null) animator.SetTrigger("b_dead"); 
                Debug.Log("<color=red>BOSS HAS DIED!</color>");
                // Optionally disable colliders, renderers, or destroy GameObject after a delay
                GetComponent<Collider2D>().enabled = false;
                enabled = false; // Disable this script
                break;
        }
    }

    void FindPlayer()
    {
        if (playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerTransform = player.transform;
            else Debug.LogWarning("BossController: Player GameObject not found with 'Player' tag!");
        }
    }

    void MoveTowardsPlayer()
    {
        if (playerTransform == null || isStunned || currentState == BossState.Attack || currentState == BossState.Dead) return;

        Vector2 direction = (playerTransform.position - transform.position).normalized;
        rb.linearVelocity = new Vector2(direction.x * runSpeed, rb.linearVelocity.y); 

        FlipSprite(direction.x);
    }

    void FlipSprite(float horizontalMovement)
    {
        if (spriteRenderer == null) return;

        if (horizontalMovement > 0.05f && !isFacingRight) 
        {
            isFacingRight = true;
            spriteRenderer.flipX = false;
        }
        else if (horizontalMovement < -0.05f && isFacingRight) 
        {
            isFacingRight = false;
            spriteRenderer.flipX = true;
        }
    }

    // --- Coroutines for State Management ---

    IEnumerator PatrolRoutine()
    {
        Debug.Log("<color=blue>Starting Patrol Routine.</color>");
        while (currentState == BossState.Patrol)
        {
            if (patrolPoints.Length == 0)
            {
                Debug.LogWarning("BossController: No patrol points assigned for Patrol state. Transitioning to Idle.");
                ChangeState(BossState.Idle);
                yield break;
            }

            Vector2 targetPoint = patrolPoints[currentPatrolPointIndex].position;
            float distanceToPoint = Vector2.Distance(transform.position, targetPoint);

            if (distanceToPoint < 0.5f) 
            {
                rb.linearVelocity = Vector2.zero; 
                animator.SetTrigger("b_idle");
                yield return new WaitForSeconds(patrolWaitTime);
                if (currentState != BossState.Patrol) yield break; 
                currentPatrolPointIndex = (currentPatrolPointIndex + 1) % patrolPoints.Length; 
                animator.SetTrigger("b_run"); 
            }
            else
            {
                Vector2 direction = (targetPoint - (Vector2)transform.position).normalized;
                rb.linearVelocity = new Vector2(direction.x * patrolSpeed, rb.linearVelocity.y);
                FlipSprite(direction.x);
            }
            yield return null; 
        }
        rb.linearVelocity = Vector2.zero;
        animator.SetTrigger("b_idle");
        patrolCoroutine = null; 
        Debug.Log("<color=blue>Patrol Routine Ended.</color>");
    }

    IEnumerator AttackRoutine()
    {
        Debug.Log("<color=red>STARTING ATTACK ROUTINE!</color>");
        lastAttackTime = Time.time;
        rb.linearVelocity = Vector2.zero; 
        animator.SetTrigger("b_attack"); 

        yield return new WaitForSeconds(attackDelay); 
        if (currentState != BossState.Attack) { Debug.LogWarning("Attack Routine interrupted during delay!"); yield break; }

        if (attackHitbox != null)
        {
            attackHitbox.SetActive(true); 
            Debug.Log("<color=red>ATTACK HITBOX ACTIVE!</color>");
        }

        yield return new WaitForSeconds(attackActiveDuration); 
        if (currentState != BossState.Attack) { Debug.LogWarning("Attack Routine interrupted during active duration!"); yield break; }

        if (attackHitbox != null)
        {
            attackHitbox.SetActive(false); 
            Debug.Log("<color=red>ATTACK HITBOX INACTIVE!</color>");
        }

        Debug.Log("<color=red>AttackRoutine finished. Deciding next state...</color>");
        if (playerTransform == null) 
        {
            ChangeState(BossState.Idle);
            yield break;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);
        if (distanceToPlayer <= stopChaseDistance)
        {
            ChangeState(BossState.Idle);
        }
        else if (distanceToPlayer > attackRange)
        {
            ChangeState(BossState.Chase);
        }
        else 
        {
            ChangeState(BossState.Idle); 
        }
        attackCoroutine = null; 
    }

    IEnumerator HitStunRoutine(float stunDuration)
    {
        Debug.Log("<color=green>Boss is hit and stunned!</color>");
        rb.linearVelocity = Vector2.zero; 
        yield return new WaitForSeconds(stunDuration);
        Debug.Log("<color=green>Boss stun ended.</color>");

        isStunned = false; 
        if (playerTransform == null) 
        {
            ChangeState(BossState.Idle);
            yield break;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);
        if (distanceToPlayer > detectionRange) 
        {
            if (enablePatrol && patrolPoints.Length > 0) ChangeState(BossState.Patrol);
            else ChangeState(BossState.Idle);
        }
        else if (distanceToPlayer <= stopChaseDistance) 
        {
            ChangeState(BossState.Idle);
        }
        else 
        {
            ChangeState(BossState.Chase);
        }
        hitStunCoroutine = null; 
    }

    // --- Public methods for external interaction (e.g., player attack) ---
    public void TakeDamage(int damageAmount) // Now takes damageAmount as argument
    {
        if (currentState == BossState.Dead || currentState == BossState.Attack || isStunned)
        {
            Debug.Log($"Boss currently immune or busy, no damage taken. Current State: {currentState}");
            return;
        }
        
        currentBossHealth -= damageAmount;
        Debug.Log($"Boss took {damageAmount} damage! Current Health: {currentBossHealth}/{maxBossHealth}");

        if (currentBossHealth <= 0)
        {
            currentBossHealth = 0; // Ensure health doesn't go negative
            ChangeState(BossState.Dead);
        }
        else 
        {
            ChangeState(BossState.Hit); 
        }
    }

    // Visual debugging for ranges
    void OnDrawGizmosSelected()
    {
        if (transform == null) return; 

        // Attack Range (Red)
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // Stop Chase Distance (Yellow)
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, stopChaseDistance);

        // Detection Range (Cyan)
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        // Patrol points (Blue)
        if (enablePatrol && patrolPoints != null)
        {
            Gizmos.color = Color.blue;
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                if (patrolPoints[i] != null)
                {
                    Gizmos.DrawSphere(patrolPoints[i].position, 0.5f);
                    if (i < patrolPoints.Length - 1 && patrolPoints[i + 1] != null)
                    {
                        Gizmos.DrawLine(patrolPoints[i].position, patrolPoints[i + 1].position);
                    }
                }
            }
            if (patrolPoints.Length > 1 && patrolPoints[0] != null && patrolPoints[patrolPoints.Length - 1] != null)
            {
                Gizmos.DrawLine(patrolPoints[patrolPoints.Length - 1].position, patrolPoints[0].position);
            }
        }
    }
}