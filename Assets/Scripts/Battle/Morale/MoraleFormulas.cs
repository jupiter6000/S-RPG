
// Morale math (Project Context 10.3 - 10.6). Pure functions.
public static class MoraleFormulas
{
    // Normal attack:
    //   EffectiveMoraleLoss = BaseMoraleLoss x Pressure x FacingMoraleLoss x ClassMoraleLoss
    // Can be a decimal number.
    public static float NormalMoraleLoss(
        MoraleConfig config,
        int attackingUnits,
        AttackDirection direction,
        float classMoraleLossMultiplier)
    {
        return config.BaseMoraleLoss
               * config.GetPressureMultiplier(attackingUnits)
               * config.GetFacingMoraleLossMultiplier(direction)
               * classMoraleLossMultiplier;
    }

    // State for a morale value (10.2).
    public static MoraleState GetState(MoraleConfig config, float morale)
    {
        if (morale < config.RoutedBelow)
            return MoraleState.Routed;

        if (morale < config.ShakenBelow)
            return MoraleState.Shaken;

        return MoraleState.Steady;
    }
}
