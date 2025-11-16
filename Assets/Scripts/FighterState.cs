using UnityEngine;

/// <summary>
/// Exposes public state for each bot. Read by opponent AI to make decisions.
/// THIS MUST BE A COMPONENT - attach to fighter GameObject!
/// </summary>
public class FighterState : MonoBehaviour
{
    [Header("Identity")]
    public string fighterName = "Bot";

    [Header("Transform State")]
    public Vector2 position;
    public Vector2 velocity;
    public Vector2 facingDirection = Vector2.right;

    [Header("Combat State")]
    [Range(0f, 100f)]
    public float HP = 100f;
    public float maxHP = 100f;
    public bool isAttacking = false;
    public bool isDashing = false;
    public bool isUsingSpecial = false;
    public bool isDead = false;

    [Header("Timers (read-only)")]
    public float attackCooldownRemaining = 0f;
    public float dashCooldownRemaining = 0f;
    public float specialCooldownRemaining = 0f;

    // Internal invulnerability tracking
    [HideInInspector]
    public bool isInvulnerable = false;

    /// <summary>
    /// Initialize on enable to ensure proper starting values
    /// </summary>
    void OnEnable()
    {
        // Ensure HP starts at max if not manually set
        if (HP <= 0f && maxHP > 0f)
        {
            HP = maxHP;
        }
        isDead = false;
    }

    /// <summary>
    /// Update position and velocity from Rigidbody2D
    /// </summary>
    public void UpdateFromTransform(Transform transform, Rigidbody2D rb)
    {
        position = transform.position;
        velocity = rb.linearVelocity;

        // Update facing direction based on velocity
        if (velocity.sqrMagnitude > 0.01f)
        {
            facingDirection = velocity.normalized;
        }
    }

    /// <summary>
    /// Decrease HP and clamp
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (isInvulnerable || isDead) return;

        HP = Mathf.Max(0f, HP - damage);
        isDead = (HP <= 0f);
    }

    /// <summary>
    /// Get HP as percentage (0-1)
    /// </summary>
    public float GetHPPercent()
    {
        return HP / maxHP;
    }
}