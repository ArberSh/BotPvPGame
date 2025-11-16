using UnityEngine;
using System.Collections;

/// <summary>
/// Handles all visual effects: hit impacts, dash trails, special VFX
/// </summary>
[RequireComponent(typeof(FighterAI))]
public class VisualEffectsManager : MonoBehaviour
{
    [Header("Hit Effects")]
    [SerializeField] private GameObject hitEffectPrefab;
    [SerializeField] private float hitKnockbackForce = 8f; // Increased from 3
    [SerializeField] private float hitStunDuration = 0.25f; // Increased from 0.15
    [SerializeField] private float screenShakeAmount = 0.15f; // Increased from 0.1

    [Header("Dash Effects")]
    [SerializeField] private TrailRenderer dashTrail;
    [SerializeField] private GameObject dashGhostPrefab;
    [SerializeField] private float ghostSpawnInterval = 0.05f;

    [Header("Attack Telegraph")]
    [SerializeField] private SpriteRenderer attackTelegraphSprite;
    [SerializeField] private Color telegraphColor = new Color(1f, 0.3f, 0.3f, 0.3f);

    [Header("Flash Effects")]
    [SerializeField] private SpriteRenderer mainSprite;
    [SerializeField] private Color hitFlashColor = Color.white;
    [SerializeField] private float flashDuration = 0.1f;

    private FighterAI fighterAI;
    private FighterState state;
    private Rigidbody2D rb;
    private Color originalColor;
    private Coroutine dashGhostCoroutine;
    private Camera mainCamera;

    void Awake()
    {
        fighterAI = GetComponent<FighterAI>();
        state = GetComponent<FighterState>();
        rb = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;

        if (mainSprite == null)
            mainSprite = GetComponent<SpriteRenderer>();

        if (mainSprite != null)
            originalColor = mainSprite.color;

        // Subscribe to events
        fighterAI.OnAttackHit += OnAttackHit;
        fighterAI.OnStateChanged += OnStateChanged;

        var dash = GetComponent<DashController>();
        if (dash != null)
        {
            dash.OnDashAttempt += OnDashAttempt;
        }

        var special = GetComponent<SpecialAbility_BlinkStrike>();
        if (special != null)
        {
            special.OnBlinkStart += OnBlinkStart;
            special.OnBlinkHit += OnSpecialHit;
        }

        // Setup attack telegraph
        if (attackTelegraphSprite != null)
        {
            attackTelegraphSprite.enabled = false;
            attackTelegraphSprite.color = telegraphColor;
        }

        // Setup dash trail
        if (dashTrail != null)
        {
            dashTrail.enabled = false;
        }
    }

    void OnAttackHit()
    {
        if (this == null || !gameObject.activeInHierarchy) return;

        // Spawn hit effect at impact point
        Vector2 hitPosition = (Vector2)transform.position + (Vector2)transform.right * 0.5f;
        SpawnHitEffect(hitPosition);

        // Screen shake
        if (mainCamera != null)
            StartCoroutine(ScreenShake());
    }

    void OnStateChanged(FighterAI.AIState newState)
    {
        switch (newState)
        {
            case FighterAI.AIState.Attack:
                ShowAttackTelegraph();
                break;
            case FighterAI.AIState.Dodge:
                StartDashEffects();
                break;
            default:
                HideAttackTelegraph();
                break;
        }
    }

    void OnDashAttempt(bool success, float probability)
    {
        if (success)
        {
            StartDashEffects();
        }
    }

    void OnBlinkStart(Vector2 targetPos)
    {
        StartCoroutine(BlinkEffect(targetPos));
    }

    void OnSpecialHit()
    {
        Vector2 hitPosition = transform.position + transform.right * 0.5f;
        SpawnHitEffect(hitPosition, 1.5f); // Bigger effect for special
        StartCoroutine(ScreenShake(0.2f, 0.15f));
    }

    // ========== HIT EFFECTS ==========

    void SpawnHitEffect(Vector2 position, float scale = 1f)
    {
        if (this == null) return;

        if (hitEffectPrefab != null)
        {
            GameObject effect = Instantiate(hitEffectPrefab, position, Quaternion.identity);
            effect.transform.localScale = Vector3.one * scale;
            Destroy(effect, 1f);
        }
        else
        {
            // Fallback: Create simple particle burst
            try
            {
                CreateSimpleHitParticles(position, scale);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Could not create hit particles: {e.Message}");
            }
        }
    }

    void CreateSimpleHitParticles(Vector2 position, float scale)
    {
        for (int i = 0; i < 8; i++)
        {
            GameObject particle = new GameObject("HitParticle");
            particle.transform.position = position;
            particle.transform.localScale = Vector3.one * 0.15f * scale;

            SpriteRenderer sr = particle.AddComponent<SpriteRenderer>();
            sr.sprite = CreateCircleSprite();
            sr.color = new Color(1f, 0.8f, 0.2f, 1f); // Yellow-orange
            sr.sortingOrder = 10;

            Rigidbody2D particleRb = particle.AddComponent<Rigidbody2D>();
            particleRb.gravityScale = 0;
            particleRb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;

            Vector2 dir = Random.insideUnitCircle.normalized;
            particleRb.linearVelocity = dir * Random.Range(2f, 4f);

            // Fade out
            StartCoroutine(FadeParticle(sr, particle));
        }
    }

    Sprite CreateCircleSprite()
    {
        // Create a simple white circle sprite
        Texture2D texture = new Texture2D(32, 32);
        Color[] pixels = new Color[32 * 32];

        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                float dx = x - 16f;
                float dy = y - 16f;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);

                if (distance <= 14f)
                    pixels[y * 32 + x] = Color.white;
                else
                    pixels[y * 32 + x] = Color.clear;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        return Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100f);
    }

    IEnumerator FadeParticle(SpriteRenderer sr, GameObject particle)
    {
        float elapsed = 0f;
        float duration = 0.3f;
        Color startColor = sr.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, elapsed / duration);
            sr.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
            yield return null;
        }

        Destroy(particle);
    }

    /// <summary>
    /// Apply knockback when hit
    /// </summary>
    public void ApplyHitKnockback(Vector2 direction)
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.AddForce(direction * hitKnockbackForce, ForceMode2D.Impulse);

            // Brief stun - disable movement temporarily
            StartCoroutine(StunEffect());
        }

        StartCoroutine(FlashSprite());
    }

    IEnumerator StunEffect()
    {
        var movement = GetComponent<MovementController>();
        var ai = GetComponent<FighterAI>();

        if (movement != null && ai != null)
        {
            // Disable AI temporarily
            ai.enabled = false;
            movement.StopMovement();

            yield return new WaitForSeconds(hitStunDuration);

            // Re-enable
            ai.enabled = true;
        }
    }

    IEnumerator FlashSprite()
    {
        if (mainSprite == null) yield break;

        mainSprite.color = hitFlashColor;
        yield return new WaitForSeconds(flashDuration);
        mainSprite.color = originalColor;
    }

    IEnumerator ScreenShake(float duration = 0.1f, float magnitude = 0.1f)
    {
        if (mainCamera == null) yield break;

        Vector3 originalPos = mainCamera.transform.position;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;

            mainCamera.transform.position = originalPos + new Vector3(x, y, 0);

            elapsed += Time.deltaTime;
            yield return null;
        }

        mainCamera.transform.position = originalPos;
    }

    // ========== DASH EFFECTS ==========

    void StartDashEffects()
    {
        if (dashTrail != null)
        {
            dashTrail.enabled = true;
            dashTrail.Clear();
        }

        if (dashGhostPrefab != null && dashGhostCoroutine == null)
        {
            dashGhostCoroutine = StartCoroutine(SpawnDashGhosts());
        }

        StartCoroutine(DisableDashEffectsAfterDelay(0.3f));
    }

    IEnumerator SpawnDashGhosts()
    {
        float elapsed = 0f;

        while (elapsed < 0.25f && state.isDashing)
        {
            SpawnGhost();
            yield return new WaitForSeconds(ghostSpawnInterval);
            elapsed += ghostSpawnInterval;
        }

        dashGhostCoroutine = null;
    }

    void SpawnGhost()
    {
        if (mainSprite == null) return;

        GameObject ghost = new GameObject("DashGhost");
        ghost.transform.position = transform.position;
        ghost.transform.rotation = transform.rotation;

        SpriteRenderer ghostSR = ghost.AddComponent<SpriteRenderer>();
        ghostSR.sprite = mainSprite.sprite;
        ghostSR.color = new Color(mainSprite.color.r, mainSprite.color.g, mainSprite.color.b, 0.5f);
        ghostSR.sortingOrder = mainSprite.sortingOrder - 1;

        StartCoroutine(FadeGhost(ghostSR));
    }

    IEnumerator FadeGhost(SpriteRenderer ghostSR)
    {
        float duration = 0.3f;
        float elapsed = 0f;
        Color startColor = ghostSR.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(0.5f, 0f, elapsed / duration);
            ghostSR.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
            yield return null;
        }

        Destroy(ghostSR.gameObject);
    }

    IEnumerator DisableDashEffectsAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (dashTrail != null)
        {
            dashTrail.enabled = false;
        }
    }

    // ========== ATTACK TELEGRAPH ==========

    void ShowAttackTelegraph()
    {
        if (attackTelegraphSprite == null) return;

        attackTelegraphSprite.enabled = true;
        StartCoroutine(PulseAttackTelegraph());
    }

    void HideAttackTelegraph()
    {
        if (attackTelegraphSprite == null) return;
        attackTelegraphSprite.enabled = false;
    }

    IEnumerator PulseAttackTelegraph()
    {
        float elapsed = 0f;
        float duration = 0.2f;

        while (attackTelegraphSprite.enabled && elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.PingPong(elapsed * 10f, 0.3f) + 0.2f;
            attackTelegraphSprite.color = new Color(telegraphColor.r, telegraphColor.g, telegraphColor.b, alpha);
            yield return null;
        }
    }

    // ========== BLINK EFFECT ==========

    IEnumerator BlinkEffect(Vector2 targetPos)
    {
        // Flash out
        if (mainSprite != null)
        {
            for (int i = 0; i < 3; i++)
            {
                mainSprite.enabled = false;
                yield return new WaitForSeconds(0.03f);
                mainSprite.enabled = true;
                yield return new WaitForSeconds(0.03f);
            }
        }

        // Spawn effect at arrival
        CreateSimpleHitParticles(targetPos, 1.2f);
    }

    void OnDestroy()
    {
        if (fighterAI != null)
        {
            fighterAI.OnAttackHit -= OnAttackHit;
            fighterAI.OnStateChanged -= OnStateChanged;
        }
    }
}