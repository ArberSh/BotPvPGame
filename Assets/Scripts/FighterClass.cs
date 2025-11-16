using UnityEngine;

/// <summary>
/// Defines fighter classes with unique stats and abilities
/// </summary>
public class FighterClass : MonoBehaviour
{
    public enum ClassType
    {
        Warrior,    // Balanced, high HP
        Berserker,  // High damage, risky
        Archer,     // Fast, low HP, ranged
        Mage        // Special abilities, medium stats
    }

    [Header("Class Settings")]
    [SerializeField] private ClassType classType = ClassType.Warrior;
    [SerializeField] private Color classColor = Color.white;

    [Header("Class Icon")]
    [SerializeField] private Sprite classIcon;

    private FighterState state;
    private FighterAI ai;
    private DashController dash;
    private SpriteRenderer spriteRenderer;

    void Awake()
    {
        state = GetComponent<FighterState>();
        ai = GetComponent<FighterAI>();
        dash = GetComponent<DashController>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        ApplyClassStats();
    }

    void ApplyClassStats()
    {
        if (state == null || ai == null) return;

        switch (classType)
        {
            case ClassType.Warrior:
                ApplyWarriorStats();
                break;
            case ClassType.Berserker:
                ApplyBerserkerStats();
                break;
            case ClassType.Archer:
                ApplyArcherStats();
                break;
            case ClassType.Mage:
                ApplyMageStats();
                break;
        }

        // Apply class color
        if (spriteRenderer != null)
        {
            spriteRenderer.color = classColor;
        }

        // Update fighter name with class
        state.fighterName = $"{classType} {state.fighterName}";

        Debug.Log($"{state.fighterName} initialized with {classType} class stats");
    }

    void ApplyWarriorStats()
    {
        // Balanced fighter with high HP
        state.maxHP = 120f;
        state.HP = 120f;

        // Access private fields through reflection or make them public
        // For now, we'll set values directly in inspector
        // Warrior: Standard damage, good defense

        classColor = new Color(0.8f, 0.2f, 0.2f); // Red
    }

    void ApplyBerserkerStats()
    {
        // High damage, low HP, risky playstyle
        state.maxHP = 80f;
        state.HP = 80f;

        // Berserker: High damage, aggressive
        // attackDamage should be higher (set in inspector: 22)
        // dashProbability lower (more risky: 0.65)

        classColor = new Color(0.9f, 0.3f, 0.1f); // Orange-red
    }

    void ApplyArcherStats()
    {
        // Fast, low HP, prefers distance
        state.maxHP = 70f;
        state.HP = 70f;

        // Archer: Fast movement, high dash probability
        // moveSpeed higher (set in inspector: 4.5)
        // dashProbability higher (safer: 0.9)
        // attackRange longer (1.8)

        classColor = new Color(0.2f, 0.8f, 0.3f); // Green
    }

    void ApplyMageStats()
    {
        // Special ability focused
        state.maxHP = 90f;
        state.HP = 90f;

        // Mage: More special ability usage
        // specialCooldown shorter (7s)
        // attackDamage lower (12)

        classColor = new Color(0.3f, 0.3f, 0.9f); // Blue
    }

    public ClassType GetClassType() => classType;
    public Color GetClassColor() => classColor;
    public Sprite GetClassIcon() => classIcon;

    /// <summary>
    /// Get class description for UI
    /// </summary>
    public string GetClassDescription()
    {
        switch (classType)
        {
            case ClassType.Warrior:
                return "Balanced fighter with high HP and steady damage";
            case ClassType.Berserker:
                return "High damage output but fragile - high risk, high reward";
            case ClassType.Archer:
                return "Fast and evasive with longer attack range";
            case ClassType.Mage:
                return "Special ability focused with magical attacks";
            default:
                return "Unknown class";
        }
    }

    /// <summary>
    /// Get stat modifiers as string for UI
    /// </summary>
    public string GetStatSummary()
    {
        switch (classType)
        {
            case ClassType.Warrior:
                return "HP: 120 | DMG: 15 | SPD: Normal";
            case ClassType.Berserker:
                return "HP: 80 | DMG: 22 | SPD: Normal";
            case ClassType.Archer:
                return "HP: 70 | DMG: 13 | SPD: Fast";
            case ClassType.Mage:
                return "HP: 90 | DMG: 12 | SPD: Normal";
            default:
                return "";
        }
    }
}