// Incoming Damage Aggregation for one player unit card (Phase 1.5, 6.4).
// Presentation state only: gameplay damage is applied per hit, elsewhere.
//
// Rule 1: the first hit opens the window, shows the number and flashes.
// Rule 2: each further hit adds to the total and resets the timeout.
// Rule 3: the strongest facing (Rear > Flank > Front) never decreases in a window.
// Rule 4: no damage for `timeout` seconds closes the window and hides the number.
public sealed class IncomingDamageAggregator
{
    private readonly float timeout;

    public IncomingDamageAggregator(float timeout)
    {
        this.timeout = timeout;
    }

    public int LastHitDamage { get; private set; }
    public int AccumulatedDamage { get; private set; }
    public AttackDirection StrongestFacing { get; private set; }
    public float AggregationTimer { get; private set; }
    public bool IsAggregating { get; private set; }

    // Seconds left before the window closes (0 when closed).
    public float Remaining => IsAggregating ? AggregationTimer : 0f;

    // Returns true if this hit opened a new window.
    public bool AddHit(int damage, AttackDirection facing)
    {
        bool opened = !IsAggregating;

        if (opened)
        {
            IsAggregating = true;
            AccumulatedDamage = 0;
            StrongestFacing = facing;
        }
        else if (Priority(facing) > Priority(StrongestFacing))
        {
            StrongestFacing = facing;
        }

        LastHitDamage = damage;
        AccumulatedDamage += damage;
        AggregationTimer = timeout;
        return opened;
    }

    // Advances the window in game time. Returns true when it just closed.
    public bool Tick(float deltaTime)
    {
        if (!IsAggregating)
            return false;

        AggregationTimer -= deltaTime;
        if (AggregationTimer > 0f)
            return false;

        Clear();
        return true;
    }

    public void Clear()
    {
        IsAggregating = false;
        LastHitDamage = 0;
        AccumulatedDamage = 0;
        StrongestFacing = AttackDirection.Front;
        AggregationTimer = 0f;
    }

    public static int Priority(AttackDirection facing) => facing switch
    {
        AttackDirection.Rear => 2,
        AttackDirection.Flank => 1,
        _ => 0
    };
}
