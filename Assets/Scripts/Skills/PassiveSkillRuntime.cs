
// Runtime part of a passive skill for one unit in battle.
//
// The definition (ScriptableObject) holds the numbers; this object holds
// the temporary state (timers, stacks, buildup) and reacts to the owner's
// gameplay events. It never touches UI or animation.
public abstract class PassiveSkillRuntime
{
    protected ArmyController Owner { get; private set; }

    public void Attach(ArmyController owner)
    {
        Owner = owner;
        Owner.AttackResolved += OnAttackResolved;
        Owner.Moved += OnMoved;
        OnAttached();
    }

    public void Detach()
    {
        if (Owner == null)
            return;

        Owner.AttackResolved -= OnAttackResolved;
        Owner.Moved -= OnMoved;
        OnDetached();
        Owner = null;
    }

    // Called every frame with Time.deltaTime (0 while paused).
    public virtual void Tick(float deltaTime) { }

    // Charge (10.5): if this skill replaces the morale loss of the owner's
    // current hit, consume it and return the value. Called once per hit,
    // before the result is published.
    public virtual bool TryConsumeMoraleShock(
        ArmyController target,
        AttackDirection direction,
        out float moraleShock)
    {
        moraleShock = 0f;
        return false;
    }

    // Offensive damage multiplier for the owner's next attack on this target
    // (17.6 step 7, e.g. Focus Fire). 1 = no change.
    public virtual float GetOutgoingDamageMultiplier(ArmyController target)
    {
        return 1f;
    }

    protected virtual void OnAttached() { }
    protected virtual void OnDetached() { }

    // The owner finished an attack.
    protected virtual void OnAttackResolved(AttackResult result) { }

    // The owner fully entered a new cell.
    protected virtual void OnMoved(ArmyController army, UnityEngine.Vector3Int from, UnityEngine.Vector3Int to) { }
}
