using UnityEngine;
using System.Collections;

/// <summary>
/// Manages arena state, camera effects, and match flow for Shorts-optimized clips
/// </summary>
public class ArenaManager : MonoBehaviour
{
    [Header("Fighter References")]
    [SerializeField] private FighterAI fighter1;
    [SerializeField] private FighterAI fighter2;

    [Header("Camera Effects")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private float baseOrthographicSize = 5f;
    [SerializeField] private float zoomAmount = 0.3f;
    [SerializeField] private float zoomDuration = 0.15f;
    [SerializeField] private float slowMoDuration = 0.10f;
    [SerializeField] private float slowMoScale = 0.4f;

    [Header("Match Settings")]
    [SerializeField] private float roundDuration = 15f;
    [SerializeField] private bool autoStartMatch = true;

    private float matchTimer;
    private bool matchActive = false;
    private Coroutine zoomCoroutine;

    void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        // Subscribe to dramatic events
        if (fighter1 != null)
        {
            SubscribeToFighter(fighter1);
        }
        if (fighter2 != null)
        {
            SubscribeToFighter(fighter2);
        }

        if (autoStartMatch)
        {
            StartMatch();
        }
    }

    void SubscribeToFighter(FighterAI fighter)
    {
        var special = fighter.GetComponent<SpecialAbility_BlinkStrike>();
        if (special != null)
        {
            special.OnBlinkStart += OnSpecialUsed;
        }

        var dash = fighter.GetComponent<DashController>();
        if (dash != null)
        {
            dash.OnDashAttempt += OnDashAttempt;
        }
    }

    void Update()
    {
        if (!matchActive) return;

        // Safety check
        if (fighter1 == null || fighter2 == null)
        {
            Debug.LogError("ArenaManager: Fighter1 or Fighter2 is not assigned!");
            return;
        }

        matchTimer -= Time.deltaTime;

        // Check win conditions
        FighterState state1 = fighter1.GetState();
        FighterState state2 = fighter2.GetState();

        if (state1 == null || state2 == null)
        {
            Debug.LogError("ArenaManager: Cannot get FighterState from fighters!");
            return;
        }

        if (state1.isDead || state2.isDead)
        {
            EndMatch();
        }

        if (matchTimer <= 0f)
        {
            EndMatch();
        }
    }

    // ========== MATCH CONTROL ==========

    public void StartMatch()
    {
        matchActive = true;
        matchTimer = roundDuration;
        Debug.Log("Match started!");
    }

    void EndMatch()
    {
        matchActive = false;

        if (fighter1 == null || fighter2 == null) return;

        FighterState state1 = fighter1.GetState();
        FighterState state2 = fighter2.GetState();

        if (state1 == null || state2 == null) return;

        if (state1.isDead && !state2.isDead)
        {
            Debug.Log($"{state2.fighterName} wins!");
        }
        else if (state2.isDead && !state1.isDead)
        {
            Debug.Log($"{state1.fighterName} wins!");
        }
        else
        {
            // HP comparison
            if (state1.HP > state2.HP)
                Debug.Log($"{state1.fighterName} wins by HP!");
            else if (state2.HP > state1.HP)
                Debug.Log($"{state2.fighterName} wins by HP!");
            else
                Debug.Log("Draw!");
        }
    }

    // ========== CAMERA EFFECTS ==========

    void OnSpecialUsed(Vector2 position)
    {
        TriggerCameraZoom();
        TriggerSlowMo();
    }

    void OnDashAttempt(bool success, float probability)
    {
        // Zoom on improbable failures or successes
        if (!success && probability > 0.7f)
        {
            TriggerCameraZoom();
        }
        else if (success && probability < 0.5f)
        {
            TriggerCameraZoom();
        }
    }

    void TriggerCameraZoom()
    {
        if (zoomCoroutine != null)
            StopCoroutine(zoomCoroutine);

        zoomCoroutine = StartCoroutine(CameraZoomEffect());
    }

    IEnumerator CameraZoomEffect()
    {
        float elapsed = 0f;
        float startSize = mainCamera.orthographicSize;
        float targetSize = baseOrthographicSize - zoomAmount;

        // Zoom in
        while (elapsed < zoomDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / zoomDuration;
            mainCamera.orthographicSize = Mathf.Lerp(startSize, targetSize, t);
            yield return null;
        }

        yield return new WaitForSecondsRealtime(0.08f);

        // Zoom out
        elapsed = 0f;
        while (elapsed < zoomDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / zoomDuration;
            mainCamera.orthographicSize = Mathf.Lerp(targetSize, baseOrthographicSize, t);
            yield return null;
        }

        mainCamera.orthographicSize = baseOrthographicSize;
    }

    void TriggerSlowMo()
    {
        StartCoroutine(SlowMoEffect());
    }

    IEnumerator SlowMoEffect()
    {
        Time.timeScale = slowMoScale;
        yield return new WaitForSecondsRealtime(slowMoDuration);
        Time.timeScale = 1f;
    }

    // ========== PUBLIC API ==========

    public float GetMatchTimer() => matchTimer;
    public bool IsMatchActive() => matchActive;

    public void RestartMatch()
    {
        if (fighter1 == null || fighter2 == null)
        {
            Debug.LogError("Cannot restart - fighters not assigned!");
            return;
        }

        FighterState state1 = fighter1.GetState();
        FighterState state2 = fighter2.GetState();

        if (state1 == null || state2 == null)
        {
            Debug.LogError("Cannot restart - FighterStates missing!");
            return;
        }

        // Reset fighters
        state1.HP = state1.maxHP;
        state1.isDead = false;
        state2.HP = state2.maxHP;
        state2.isDead = false;

        // Reset positions
        fighter1.transform.position = new Vector3(-2f, 0f, 0f);
        fighter2.transform.position = new Vector3(2f, 0f, 0f);

        StartMatch();
    }

    void OnDestroy()
    {
        // Ensure timescale reset
        Time.timeScale = 1f;
    }
}