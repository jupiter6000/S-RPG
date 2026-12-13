
using UnityEngine;

// Shared morale numbers (Project Context 10, 17.2).
[CreateAssetMenu(
    fileName = "MoraleConfig",
    menuName = "SRPG/Morale Config"
)]
public class MoraleConfig : ScriptableObject
{
    [Header("Morale states (10.2)")]
    [Tooltip("Below this value the unit is Shaken (Steady = this value up to MaxMorale).")]
    [SerializeField, Min(0f)] private float shakenBelow = 60f;

    [Tooltip("Below this value the unit is Routed (Shaken = this value up to shakenBelow).")]
    [SerializeField, Min(0f)] private float routedBelow = 20f;

    [Header("Morale loss (10.3)")]
    [Tooltip("Fixed morale loss per successful damaging hit, before multipliers.")]
    [SerializeField, Min(0f)] private float baseMoraleLoss = 1f;

    [Header("PressureMultiplier (10.4)")]
    [Tooltip("Index 0 = 1 attacker, 1 = 2 attackers, ... More attackers than entries use the last entry.")]
    [SerializeField] private float[] pressureMultipliers = { 1f, 3f, 7f, 7f };

    [Header("FacingMoraleLossMultiplier (10.4)")]
    [SerializeField, Min(0f)] private float frontMoraleLossMultiplier = 1f;
    [SerializeField, Min(0f)] private float flankMoraleLossMultiplier = 1f;
    [SerializeField, Min(0f)] private float rearMoraleLossMultiplier = 1.5f;

    [Header("Routed (10.7)")]
    [Tooltip("Seconds between retries when a routed unit cannot find a path to the map edge.")]
    [SerializeField, Min(0.05f)] private float routedRetreatRetryInterval = 0.5f;

    public float ShakenBelow => shakenBelow;
    public float RoutedBelow => routedBelow;
    public float BaseMoraleLoss => baseMoraleLoss;
    public float RoutedRetreatRetryInterval => routedRetreatRetryInterval;

    public float GetPressureMultiplier(int attackingUnits)
    {
        if (pressureMultipliers == null || pressureMultipliers.Length == 0)
            return 1f;

        int index = Mathf.Clamp(attackingUnits - 1, 0, pressureMultipliers.Length - 1);
        return pressureMultipliers[index];
    }

    public float GetFacingMoraleLossMultiplier(AttackDirection direction)
    {
        return direction switch
        {
            AttackDirection.Flank => flankMoraleLossMultiplier,
            AttackDirection.Rear => rearMoraleLossMultiplier,
            _ => frontMoraleLossMultiplier
        };
    }
}
