using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// UI controller for individual fighter HUD (HP bar, portrait, cooldown ring, dash popup)
/// </summary>
public class UIFighterHUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FighterAI fighter;

    [Header("UI Elements")]
    [SerializeField] private Image portraitImage;
    [SerializeField] private Image hpBarFill;
    [SerializeField] private Image specialCooldownRing;
    [SerializeField] private TextMeshProUGUI dashPopupText;
    [SerializeField] private CanvasGroup dashPopupGroup;

    [Header("Settings")]
    [SerializeField] private Color hpColorHigh = Color.green;
    [SerializeField] private Color hpColorMid = Color.yellow;
    [SerializeField] private Color hpColorLow = Color.red;
    [SerializeField] private float dashPopupDuration = 1.2f;

    private FighterState state;
    private DashController dash;
    private SpecialAbility_BlinkStrike special;
    private Coroutine dashPopupCoroutine;

    void Start()
    {
        if (fighter == null)
        {
            Debug.LogError($"{gameObject.name}: No fighter assigned!");
            return;
        }

        state = fighter.GetState();
        dash = fighter.GetComponent<DashController>();
        special = fighter.GetComponent<SpecialAbility_BlinkStrike>();

        // Subscribe to events
        if (dash != null)
        {
            dash.OnDashAttempt += OnDashAttempt;
        }

        // Initialize UI
        if (dashPopupGroup != null)
        {
            dashPopupGroup.alpha = 0f;
        }
    }

    void Update()
    {
        if (state == null) return;

        UpdateHPBar();
        UpdateSpecialCooldown();
    }

    void UpdateHPBar()
    {
        if (hpBarFill == null) return;

        float hpPercent = state.GetHPPercent();
        hpBarFill.fillAmount = hpPercent;

        // Color based on HP
        if (hpPercent > 0.6f)
            hpBarFill.color = hpColorHigh;
        else if (hpPercent > 0.3f)
            hpBarFill.color = hpColorMid;
        else
            hpBarFill.color = hpColorLow;
    }

    void UpdateSpecialCooldown()
    {
        if (specialCooldownRing == null || special == null) return;

        float cooldownPercent = 1f - Mathf.Clamp01(state.specialCooldownRemaining / 10f);
        specialCooldownRing.fillAmount = cooldownPercent;

        // Pulse when ready
        if (cooldownPercent >= 1f)
        {
            float pulse = Mathf.PingPong(Time.time * 2f, 0.3f);
            specialCooldownRing.color = Color.Lerp(Color.white, Color.cyan, pulse);
        }
        else
        {
            specialCooldownRing.color = Color.gray;
        }
    }

    void OnDashAttempt(bool success, float probability)
    {
        if (dashPopupText == null || dashPopupGroup == null) return;

        // Format popup text
        string result = success ? "SUCCESS" : "FAIL";
        Color resultColor = success ? Color.green : Color.red;

        dashPopupText.text = $"Dash {(int)(probability * 100)}%\n<color=#{ColorUtility.ToHtmlStringRGB(resultColor)}>{result}</color>";

        // Show popup
        if (dashPopupCoroutine != null)
            StopCoroutine(dashPopupCoroutine);

        dashPopupCoroutine = StartCoroutine(ShowDashPopup());
    }

    IEnumerator ShowDashPopup()
    {
        // Fade in
        float elapsed = 0f;
        float fadeInTime = 0.15f;

        while (elapsed < fadeInTime)
        {
            elapsed += Time.deltaTime;
            dashPopupGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInTime);
            yield return null;
        }

        dashPopupGroup.alpha = 1f;

        // Hold
        yield return new WaitForSeconds(dashPopupDuration - fadeInTime - 0.3f);

        // Fade out
        elapsed = 0f;
        float fadeOutTime = 0.3f;

        while (elapsed < fadeOutTime)
        {
            elapsed += Time.deltaTime;
            dashPopupGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeOutTime);
            yield return null;
        }

        dashPopupGroup.alpha = 0f;
    }

    void OnDestroy()
    {
        if (dash != null)
        {
            dash.OnDashAttempt -= OnDashAttempt;
        }
    }
}