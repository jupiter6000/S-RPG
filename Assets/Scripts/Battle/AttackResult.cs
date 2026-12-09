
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

    public AttackResult(
        ArmyController attacker,
        ArmyController target,
        int damage,
        AttackDirection direction,
        float facingMultiplier,
        bool isMelee)
    {
        Attacker = attacker;
        Target = target;
        Damage = damage;
        Direction = direction;
        FacingMultiplier = facingMultiplier;
        IsMelee = isMelee;
    }
}
