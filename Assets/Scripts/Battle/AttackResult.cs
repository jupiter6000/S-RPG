
// Which side of the defender an attack hits, based on the defender's facing.
public enum AttackDirection
{
    Front,
    Flank,
    Rear
}

// Everything about one resolved attack. Passed with the AttackResolved /
// AttackReceived events so skills (M2.5), morale (M3) and UI can react
// without changing combat code.
public readonly struct AttackResult
{
    public readonly ArmyController Attacker;
    public readonly ArmyController Target;
    public readonly int Damage;
    public readonly AttackDirection Direction;
    public readonly float FacingMultiplier;
    public readonly bool IsMelee;

    // Morale lost by the target from this hit (0 if the hit eliminated it).
    public readonly float MoraleLoss;

    // True when this hit consumed a Charge (morale loss = ChargeShock).
    public readonly bool IsChargeAttack;

    // Units actively attacking the target when the hit landed (Pressure, 10.4).
    public readonly int AttackingUnits;

    // How the damage was split on the target (6.1). Used for Veteran EXP.
    public readonly int WoundedGain;
    public readonly int CasualtyGain;

    public AttackResult(
        ArmyController attacker,
        ArmyController target,
        int damage,
        AttackDirection direction,
        float facingMultiplier,
        bool isMelee,
        float moraleLoss,
        bool isChargeAttack,
        int attackingUnits,
        int woundedGain,
        int casualtyGain)
    {
        Attacker = attacker;
        Target = target;
        Damage = damage;
        Direction = direction;
        FacingMultiplier = facingMultiplier;
        IsMelee = isMelee;
        MoraleLoss = moraleLoss;
        IsChargeAttack = isChargeAttack;
        AttackingUnits = attackingUnits;
        WoundedGain = woundedGain;
        CasualtyGain = casualtyGain;
    }
}
