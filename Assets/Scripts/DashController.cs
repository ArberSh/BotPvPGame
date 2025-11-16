using UnityEngine;

/// <summary>
/// Handles dash mechanics with probabilistic direction selection
/// </summary>
[RequireComponent(typeof(FighterState))]
[RequireComponent(typeof(MovementController))]
public class DashController : MonoBehaviour
{
    [Header("Dash Settings")]
    [SerializeField] private float dashSpeed = 12f;
    [SerializeField] private float dashDuration = 0.18f;
    [SerializeField] private float dashCooldown = 1.5f;
    [SerializeField] private float invulnerabilityDuration = 0.12f;

    [Header("Dash Probability")]
    [SerializeField, Range(0f, 1f)] private float pAttemptDash = 0.8f;

    [Header("Direction Weights (must sum to ~1.0)")]
    [SerializeField, Range(0f, 1f)] private float pBack = 0.5f;
    [SerializeField, Range(0f, 1f)] private float pSideLeft = 0.2f;
    [SerializeField, Range(0f, 1f)] private float pSideRight = 0.2f;
    [SerializeField, Range(0f, 1f)] private float pForward = 0.1f;

    private FighterState state;
    private MovementController movement;
    private float dashTimer = 0f;
    private float invulnTimer = 0f;

    // Events for UI/feedback
    public System.Action<bool, float> OnDashAttempt; // (success, probability)

    void Awake()
    {
        state = GetComponent<FighterState>();
        movement = GetComponent<MovementController>();
    }

    void Update()
    {
        // Update cooldowns
        if (state.dashCooldownRemaining > 0f)
        {
            state.dashCooldownRemaining -= Time.deltaTime;
        }

        // Update dash duration
        if (dashTimer > 0f)
        {
            dashTimer -= Time.deltaTime;
            if (dashTimer <= 0f)
            {
                state.isDashing = false;
            }
        }

        // Update invulnerability
        if (invulnTimer > 0f)
        {
            invulnTimer -= Time.deltaTime;
            state.isInvulnerable = invulnTimer > 0f;
        }
    }

    /// <summary>
    /// Attempt a dash with probabilistic roll. Returns true if dash executed.
    /// </summary>
    public bool TryDash(Vector2 enemyPosition)
    {
        // Check cooldown
        if (state.dashCooldownRemaining > 0f || state.isDashing || state.isUsingSpecial)
        {
            return false;
        }

        // Roll for dash attempt
        float roll = Random.value;
        bool success = roll <= pAttemptDash;

        // Fire event for UI
        OnDashAttempt?.Invoke(success, pAttemptDash);

        if (!success)
        {
            Debug.Log($"{state.fighterName}: Dash roll FAILED ({roll:F2} > {pAttemptDash:F2})");
            return false;
        }

        Debug.Log($"{state.fighterName}: Dash roll SUCCESS ({roll:F2} <= {pAttemptDash:F2})");

        // Choose direction based on weighted probabilities
        Vector2 dashDir = ChooseDashDirection(enemyPosition);
        dashDir = movement.GetValidDirection(dashDir);

        // Execute dash
        ExecuteDash(dashDir);
        return true;
    }

    /// <summary>
    /// Choose dash direction using weighted probabilities
    /// </summary>
    private Vector2 ChooseDashDirection(Vector2 enemyPosition)
    {
        // Normalize weights
        float total = pBack + pSideLeft + pSideRight + pForward;
        float normBack = pBack / total;
        float normLeft = pSideLeft / total;
        float normRight = pSideRight / total;
        float normForward = pForward / total;

        // Roll for direction
        float dirRoll = Random.value;

        Vector2 toEnemy = (enemyPosition - state.position).normalized;
        Vector2 perpendicular = new Vector2(-toEnemy.y, toEnemy.x);

        if (dirRoll < normBack)
        {
            return -toEnemy; // Away from enemy
        }
        else if (dirRoll < normBack + normLeft)
        {
            return -perpendicular; // Left side
        }
        else if (dirRoll < normBack + normLeft + normRight)
        {
            return perpendicular; // Right side
        }
        else
        {
            return toEnemy; // Toward enemy (risky)
        }
    }

    /// <summary>
    /// Execute the dash with given direction
    /// </summary>
    private void ExecuteDash(Vector2 direction)
    {
        state.isDashing = true;
        dashTimer = dashDuration;
        state.dashCooldownRemaining = dashCooldown;

        // Apply invulnerability
        invulnTimer = invulnerabilityDuration;
        state.isInvulnerable = true;

        // Apply impulse
        movement.ApplyDashImpulse(direction, dashSpeed);

        Debug.Log($"{state.fighterName}: Dashing {direction}");
    }

    /// <summary>
    /// Editor helper to visualize dash weights
    /// </summary>
    void OnValidate()
    {
        float sum = pBack + pSideLeft + pSideRight + pForward;
        if (Mathf.Abs(sum - 1f) > 0.05f)
        {
            Debug.LogWarning($"{gameObject.name}: Dash direction weights sum to {sum:F2}, should be ~1.0");
        }
    }
}