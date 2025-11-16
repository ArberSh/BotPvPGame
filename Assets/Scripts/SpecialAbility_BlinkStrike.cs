using UnityEngine;

/// <summary>
/// Blink Strike: teleport behind enemy and execute a prioritized hit
/// </summary>
public class SpecialAbility_BlinkStrike : MonoBehaviour
{
    [Header("Blink Strike Settings")]
    [SerializeField] private float cooldown = 10f;
    [SerializeField] private float blinkDistance = 0.7f;
    [SerializeField] private float damage = 25f;
    [SerializeField] private float executionDuration = 0.35f;

    [Header("Trigger Conditions")]
    [SerializeField, Range(0f, 1f)] private float lowHealthThreshold = 0.35f;
    [SerializeField] private float enemyCorneredDistance = 1.2f;

    private FighterState state;
    private MovementController movement;
    private float executionTimer = 0f;

    // Events
    public System.Action<Vector2> OnBlinkStart; // Target position
    public System.Action OnBlinkHit;

    void Awake()
    {
        state = GetComponent<FighterState>();
        movement = GetComponent<MovementController>();
    }

    void Update()
    {
        // Update cooldown
        if (state.specialCooldownRemaining > 0f)
        {
            state.specialCooldownRemaining -= Time.deltaTime;
        }

        // Update execution
        if (executionTimer > 0f)
        {
            executionTimer -= Time.deltaTime;
            if (executionTimer <= 0f)
            {
                state.isUsingSpecial = false;
            }
        }
    }

    /// <summary>
    /// Check if special can be used
    /// </summary>
    public bool CanUseSpecial()
    {
        return state.specialCooldownRemaining <= 0f &&
               !state.isUsingSpecial &&
               !state.isDashing &&
               !state.isDead;
    }

    /// <summary>
    /// Check if conditions favor using special
    /// </summary>
    public bool ShouldUseSpecial(FighterState enemy)
    {
        if (!CanUseSpecial()) return false;

        // Condition 1: Low health (desperate)
        if (state.GetHPPercent() < lowHealthThreshold)
        {
            return Random.value < 0.7f; // 70% chance when low HP
        }

        // Condition 2: Enemy cornered
        float distToEnemy = Vector2.Distance(state.position, enemy.position);
        if (distToEnemy < enemyCorneredDistance && movement.IsNearEdge())
        {
            return Random.value < 0.5f; // 50% chance when enemy cornered
        }

        // Condition 3: Off cooldown and random opportunity
        return Random.value < 0.15f; // 15% base chance per frame when available
    }

    /// <summary>
    /// Execute Blink Strike ability
    /// </summary>
    public void ExecuteBlinkStrike(FighterState enemy)
    {
        if (!CanUseSpecial()) return;

        // Calculate blink position (behind enemy, facing toward them)
        Vector2 toUs = (state.position - enemy.position).normalized;
        Vector2 blinkPos = enemy.position + toUs * blinkDistance;

        // Clamp to arena (simple approach)
        blinkPos.x = Mathf.Clamp(blinkPos.x, -3.5f, 3.5f);
        blinkPos.y = Mathf.Clamp(blinkPos.y, -3.5f, 3.5f);

        // Teleport
        transform.position = blinkPos;
        state.position = blinkPos;

        // Update state
        state.isUsingSpecial = true;
        state.specialCooldownRemaining = cooldown;
        executionTimer = executionDuration;

        // Stop movement during execution
        movement.StopMovement();

        // Fire events
        OnBlinkStart?.Invoke(blinkPos);

        // Schedule hit after short delay (animation window)
        Invoke(nameof(ExecuteHit), executionDuration * 0.6f);

        Debug.Log($"{state.fighterName}: Blink Strike executed on {enemy.fighterName}");
    }

    /// <summary>
    /// Apply damage to nearby enemy (called via Invoke)
    /// </summary>
    private void ExecuteHit()
    {
        // Find enemy in range
        FighterAI[] fighters = FindObjectsOfType<FighterAI>();
        foreach (var fighter in fighters)
        {
            if (fighter.GetState() == state) continue;

            float dist = Vector2.Distance(state.position, fighter.GetState().position);
            if (dist < 1.5f) // Hit range
            {
                fighter.GetState().TakeDamage(damage);
                OnBlinkHit?.Invoke();
                Debug.Log($"{state.fighterName}: Blink Strike HIT {fighter.GetState().fighterName} for {damage} damage");
                break;
            }
        }
    }
}