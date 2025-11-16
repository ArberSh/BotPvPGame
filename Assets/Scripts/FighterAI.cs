using UnityEngine;

/// <summary>
/// FSM-based AI controller for fighter bots. Reads enemy state to make decisions.
/// </summary>
[RequireComponent(typeof(FighterState), typeof(MovementController), typeof(DashController))]
public class FighterAI : MonoBehaviour
{
    public enum AIState
    {
        Idle,
        Move,
        Attack,
        Dodge,
        Special
    }

    [Header("References")]
    [SerializeField] private FighterAI enemyFighter;

    [Header("Combat Settings")]
    [SerializeField] private float attackRange = 1.2f;
    [SerializeField] private float dangerRange = 2.0f;
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float attackWindupTime = 0.14f;
    [SerializeField] private float attackHitWindow = 0.10f;
    [SerializeField] private float attackRecoveryTime = 0.20f;
    [SerializeField] private float attackCooldown = 0.8f;

    [Header("AI Behavior")]
    [SerializeField] private float decisionDelay = 0.10f; // Simulates "reading" enemy
    [SerializeField] private float idleTimeMin = 0.15f;
    [SerializeField] private float idleTimeMax = 0.35f;
    [SerializeField, Range(0f, 0.3f)] private float randomTimerVariance = 0.15f;

    private FighterState state;
    private FighterState enemyState;
    private MovementController movement;
    private DashController dash;
    private SpecialAbility_BlinkStrike special;

    private AIState currentState = AIState.Idle;
    private float stateTimer = 0f;
    private float attackTimer = 0f;
    private float decisionTimer = 0f;

    // Animation events
    public System.Action<AIState> OnStateChanged;
    public System.Action OnAttackHit;

    void Awake()
    {
        state = GetComponent<FighterState>();
        movement = GetComponent<MovementController>();
        dash = GetComponent<DashController>();
        special = GetComponent<SpecialAbility_BlinkStrike>();
    }

    void Start()
    {
        if (enemyFighter != null)
        {
            enemyState = enemyFighter.GetState();
        }

        ChangeState(AIState.Idle);
    }

    void Update()
    {
        if (state.isDead) return;

        // Update state from physics
        state.UpdateFromTransform(transform, GetComponent<Rigidbody2D>());

        // Update cooldowns
        if (state.attackCooldownRemaining > 0f)
            state.attackCooldownRemaining -= Time.deltaTime;

        // Decrement decision delay
        if (decisionTimer > 0f)
        {
            decisionTimer -= Time.deltaTime;
            return; // Wait before next decision
        }

        // State machine
        switch (currentState)
        {
            case AIState.Idle:
                UpdateIdle();
                break;
            case AIState.Move:
                UpdateMove();
                break;
            case AIState.Attack:
                UpdateAttack();
                break;
            case AIState.Dodge:
                UpdateDodge();
                break;
            case AIState.Special:
                UpdateSpecial();
                break;
        }

        stateTimer -= Time.deltaTime;
    }

    // ========== STATE UPDATES ==========

    void UpdateIdle()
    {
        movement.StopMovement();

        if (stateTimer <= 0f)
        {
            DecideNextAction();
        }
    }

    void UpdateMove()
    {
        if (enemyState == null) return;

        float distToEnemy = Vector2.Distance(state.position, enemyState.position);

        // Check if should attack
        if (distToEnemy <= attackRange && state.attackCooldownRemaining <= 0f)
        {
            ChangeState(AIState.Attack);
            return;
        }

        // Check if should dodge
        if (ShouldDodge())
        {
            ChangeState(AIState.Dodge);
            return;
        }

        // Check if should use special
        if (special != null && special.ShouldUseSpecial(enemyState))
        {
            ChangeState(AIState.Special);
            return;
        }

        // Move toward enemy with small random offset
        Vector2 toEnemy = (enemyState.position - state.position).normalized;
        Vector2 randomOffset = Random.insideUnitCircle * 0.3f;
        Vector2 moveDir = (toEnemy + randomOffset).normalized;

        movement.SetMoveDirection(moveDir);

        if (stateTimer <= 0f)
        {
            ChangeState(AIState.Idle);
        }
    }

    void UpdateAttack()
    {
        movement.StopMovement();

        // Attack sequence timing
        if (attackTimer > attackWindupTime + attackHitWindow)
        {
            // Windup phase
            state.isAttacking = true;
        }
        else if (attackTimer > attackWindupTime)
        {
            // Hit window
            TryHitEnemy();
        }
        else if (attackTimer > 0f)
        {
            // Recovery phase
            state.isAttacking = false;
        }
        else
        {
            // Attack complete
            state.isAttacking = false;
            state.attackCooldownRemaining = attackCooldown;
            ChangeState(AIState.Idle);
        }

        attackTimer -= Time.deltaTime;
    }

    void UpdateDodge()
    {
        if (!state.isDashing)
        {
            ChangeState(AIState.Idle);
        }
    }

    void UpdateSpecial()
    {
        if (!state.isUsingSpecial)
        {
            ChangeState(AIState.Idle);
        }
    }

    // ========== DECISION LOGIC ==========

    void DecideNextAction()
    {
        if (enemyState == null)
        {
            ChangeState(AIState.Idle);
            return;
        }

        float distToEnemy = Vector2.Distance(state.position, enemyState.position);

        // Priority 1: Dodge if in danger
        if (ShouldDodge())
        {
            ChangeState(AIState.Dodge);
            return;
        }

        // Priority 2: Use special if conditions met
        if (special != null && special.ShouldUseSpecial(enemyState))
        {
            ChangeState(AIState.Special);
            return;
        }

        // Priority 3: Attack if in range
        if (distToEnemy <= attackRange && state.attackCooldownRemaining <= 0f)
        {
            ChangeState(AIState.Attack);
            return;
        }

        // Priority 4: Move toward enemy
        if (distToEnemy > attackRange * 0.8f)
        {
            ChangeState(AIState.Move);
            return;
        }

        // Default: Idle
        ChangeState(AIState.Idle);
    }

    bool ShouldDodge()
    {
        if (enemyState == null) return false;

        float distToEnemy = Vector2.Distance(state.position, enemyState.position);

        // Dodge if enemy attacking and close
        if (enemyState.isAttacking && distToEnemy < dangerRange)
        {
            return true;
        }

        // Dodge if enemy entering danger range and moving toward us
        if (distToEnemy < dangerRange)
        {
            Vector2 enemyToUs = (state.position - enemyState.position).normalized;
            float dot = Vector2.Dot(enemyState.velocity.normalized, enemyToUs);
            if (dot > 0.5f) // Enemy moving toward us
            {
                return Random.value < 0.4f; // 40% chance to preemptive dodge
            }
        }

        return false;
    }

    void TryHitEnemy()
    {
        if (enemyState == null) return;

        float distToEnemy = Vector2.Distance(state.position, enemyState.position);
        if (distToEnemy <= attackRange * 1.1f) // Slight leniency
        {
            enemyState.TakeDamage(attackDamage);
            OnAttackHit?.Invoke();
            Debug.Log($"{state.fighterName}: Hit {enemyState.fighterName} for {attackDamage} damage");
        }
    }

    // ========== STATE MANAGEMENT ==========

    void ChangeState(AIState newState)
    {
        currentState = newState;
        OnStateChanged?.Invoke(newState);

        // Add decision delay for natural feel
        decisionTimer = decisionDelay * Random.Range(0.8f, 1.2f);

        switch (newState)
        {
            case AIState.Idle:
                float idleTime = Random.Range(idleTimeMin, idleTimeMax);
                stateTimer = idleTime * Random.Range(1f - randomTimerVariance, 1f + randomTimerVariance);
                break;

            case AIState.Move:
                stateTimer = Random.Range(0.5f, 1.2f);
                break;

            case AIState.Attack:
                attackTimer = attackWindupTime + attackHitWindow + attackRecoveryTime;
                stateTimer = attackTimer;
                break;

            case AIState.Dodge:
                if (dash != null)
                {
                    dash.TryDash(enemyState.position);
                }
                break;

            case AIState.Special:
                if (special != null)
                {
                    special.ExecuteBlinkStrike(enemyState);
                }
                break;
        }
    }

    // ========== PUBLIC API ==========

    public FighterState GetState() => state;
    public AIState GetAIState() => currentState;

    /// <summary>
    /// Force a specific state (for testing)
    /// </summary>
    public void ForceState(AIState newState)
    {
        ChangeState(newState);
    }
}