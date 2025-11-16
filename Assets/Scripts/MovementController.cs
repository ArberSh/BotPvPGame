using UnityEngine;

/// <summary>
/// Handles smooth 2D movement with velocity interpolation
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
public class MovementController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f; // Increased from 3
    [SerializeField] private float acceleration = 25f; // Increased from 15
    [SerializeField] private float deceleration = 30f; // Increased from 20

    [Header("Arena Bounds")]
    [SerializeField] private Vector2 arenaMin = new Vector2(-4f, -4f);
    [SerializeField] private Vector2 arenaMax = new Vector2(4f, 4f);

    private Rigidbody2D rb;
    private Vector2 targetVelocity;
    private Vector2 currentVelocity;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        // Setup collider
        CircleCollider2D collider = GetComponent<CircleCollider2D>();
        if (collider != null)
        {
            collider.radius = 0.4f; // Adjust based on sprite size
            collider.isTrigger = false; // Physical collision
        }
    }

    /// <summary>
    /// Set movement direction (0-1 input, will be normalized)
    /// </summary>
    public void SetMoveDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude > 0.01f)
        {
            targetVelocity = direction.normalized * moveSpeed;
        }
        else
        {
            targetVelocity = Vector2.zero;
        }
    }

    /// <summary>
    /// Stop all movement immediately
    /// </summary>
    public void StopMovement()
    {
        targetVelocity = Vector2.zero;
    }

    /// <summary>
    /// Apply dash impulse with direction
    /// </summary>
    public void ApplyDashImpulse(Vector2 direction, float dashSpeed)
    {
        if (direction.sqrMagnitude > 0.01f)
        {
            rb.linearVelocity = direction.normalized * dashSpeed;
        }
    }

    void FixedUpdate()
    {
        // Smooth velocity interpolation
        float lerpSpeed = (targetVelocity.sqrMagnitude > currentVelocity.sqrMagnitude)
            ? acceleration
            : deceleration;

        currentVelocity = Vector2.Lerp(currentVelocity, targetVelocity, lerpSpeed * Time.fixedDeltaTime);
        rb.linearVelocity = currentVelocity;

        // Clamp to arena bounds
        Vector2 clampedPos = transform.position;
        clampedPos.x = Mathf.Clamp(clampedPos.x, arenaMin.x, arenaMax.x);
        clampedPos.y = Mathf.Clamp(clampedPos.y, arenaMin.y, arenaMax.y);
        transform.position = clampedPos;
    }

    /// <summary>
    /// Check if position is near arena edge (for cornered detection)
    /// </summary>
    public bool IsNearEdge(float margin = 0.5f)
    {
        Vector2 pos = transform.position;
        return pos.x <= arenaMin.x + margin || pos.x >= arenaMax.x - margin ||
               pos.y <= arenaMin.y + margin || pos.y >= arenaMax.y - margin;
    }

    /// <summary>
    /// Get valid direction that doesn't exit arena
    /// </summary>
    public Vector2 GetValidDirection(Vector2 desiredDir)
    {
        Vector2 futurePos = (Vector2)transform.position + desiredDir.normalized * 0.5f;

        if (futurePos.x < arenaMin.x || futurePos.x > arenaMax.x)
            desiredDir.x = -desiredDir.x;
        if (futurePos.y < arenaMin.y || futurePos.y > arenaMax.y)
            desiredDir.y = -desiredDir.y;

        return desiredDir.normalized;
    }
}