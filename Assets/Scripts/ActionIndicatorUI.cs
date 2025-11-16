using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Shows what each fighter is doing (ATTACKING, DODGING, etc.) above their head
/// </summary>
public class ActionIndicatorUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FighterAI fighter;
    [SerializeField] private Canvas worldCanvas;
    [SerializeField] private TextMeshProUGUI actionText;
    [SerializeField] private Image actionIcon;

    [Header("Settings")]
    [SerializeField] private float heightOffset = 1.5f;
    [SerializeField] private float displayDuration = 0.8f;

    [Header("Action Colors")]
    [SerializeField] private Color attackColor = new Color(1f, 0.3f, 0.3f);
    [SerializeField] private Color dodgeColor = new Color(0.3f, 0.8f, 1f);
    [SerializeField] private Color specialColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color moveColor = new Color(0.7f, 0.7f, 0.7f);

    private FighterState state;
    private Coroutine hideCoroutine;
    private CanvasGroup canvasGroup;

    void Awake()
    {
        if (fighter == null)
            fighter = GetComponentInParent<FighterAI>();

        state = fighter.GetState();

        // Create world canvas if not provided
        if (worldCanvas == null)
        {
            CreateWorldCanvas();
        }

        // Get or create canvas group
        canvasGroup = worldCanvas.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = worldCanvas.gameObject.AddComponent<CanvasGroup>();
        }

        // Subscribe to state changes
        fighter.OnStateChanged += OnActionChanged;

        // Initially hidden
        canvasGroup.alpha = 0f;
    }

    void CreateWorldCanvas()
    {
        GameObject canvasObj = new GameObject("ActionIndicatorCanvas");
        canvasObj.transform.SetParent(transform);
        canvasObj.transform.localPosition = Vector3.up * heightOffset;

        worldCanvas = canvasObj.AddComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.WorldSpace;
        worldCanvas.sortingOrder = 100;

        RectTransform rt = worldCanvas.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(2f, 0.5f);
        rt.localScale = Vector3.one * 0.01f;

        // Add text
        GameObject textObj = new GameObject("ActionText");
        textObj.transform.SetParent(canvasObj.transform);

        actionText = textObj.AddComponent<TextMeshProUGUI>();
        actionText.alignment = TextAlignmentOptions.Center;
        actionText.fontSize = 48;
        actionText.fontStyle = FontStyles.Bold;
        actionText.enableAutoSizing = false;

        RectTransform textRT = actionText.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.sizeDelta = Vector2.zero;
        textRT.anchoredPosition = Vector2.zero;

        // Optional: Add icon
        GameObject iconObj = new GameObject("ActionIcon");
        iconObj.transform.SetParent(canvasObj.transform);
        actionIcon = iconObj.AddComponent<Image>();

        RectTransform iconRT = actionIcon.GetComponent<RectTransform>();
        iconRT.anchorMin = new Vector2(0.5f, 0.5f);
        iconRT.anchorMax = new Vector2(0.5f, 0.5f);
        iconRT.sizeDelta = new Vector2(100f, 100f);
        iconRT.anchoredPosition = new Vector2(-120f, 0f);

        actionIcon.enabled = false; // Hide until we have icons
    }

    void OnActionChanged(FighterAI.AIState newState)
    {
        switch (newState)
        {
            case FighterAI.AIState.Attack:
                ShowAction("⚔ ATTACKING!", attackColor);
                break;

            case FighterAI.AIState.Dodge:
                ShowAction("↔ DODGE!", dodgeColor);
                break;

            case FighterAI.AIState.Special:
                ShowAction("★ SPECIAL!", specialColor);
                break;

            case FighterAI.AIState.Move:
                // Don't show move constantly, too spammy
                break;

            case FighterAI.AIState.Idle:
                HideAction();
                break;
        }
    }

    void ShowAction(string text, Color color)
    {
        if (actionText == null) return;

        actionText.text = text;
        actionText.color = color;

        // Cancel previous hide
        if (hideCoroutine != null)
            StopCoroutine(hideCoroutine);

        // Fade in
        StartCoroutine(FadeIn());

        // Auto-hide after duration
        hideCoroutine = StartCoroutine(HideAfterDelay(displayDuration));
    }

    void HideAction()
    {
        if (hideCoroutine != null)
            StopCoroutine(hideCoroutine);

        StartCoroutine(FadeOut());
    }

    IEnumerator FadeIn()
    {
        float elapsed = 0f;
        float duration = 0.1f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / duration);
            yield return null;
        }

        canvasGroup.alpha = 1f;
    }

    IEnumerator FadeOut()
    {
        float elapsed = 0f;
        float duration = 0.2f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / duration);
            yield return null;
        }

        canvasGroup.alpha = 0f;
    }

    IEnumerator HideAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        StartCoroutine(FadeOut());
    }

    void Update()
    {
        // Keep canvas facing camera
        if (worldCanvas != null && Camera.main != null)
        {
            worldCanvas.transform.rotation = Camera.main.transform.rotation;
        }
    }

    void OnDestroy()
    {
        if (fighter != null)
        {
            fighter.OnStateChanged -= OnActionChanged;
        }
    }
}