
// The shared rule configs a unit needs, passed together at spawn.
public readonly struct BattleRules
{
    public readonly BattleBalanceConfig Balance;
    public readonly MoraleConfig Morale;
    public readonly VeteranConfig Veteran;

    public BattleRules(BattleBalanceConfig balance, MoraleConfig morale, VeteranConfig veteran)
    {
        Balance = balance;
        Morale = morale;
        Veteran = veteran;
    }

    public bool IsComplete => Balance != null && Morale != null && Veteran != null;
}
