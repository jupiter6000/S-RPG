using System;

// Who is holding the battle paused. Each source is independent (1.5 4.3.4, 8.5):
// closing the Battle Menu must not cancel a Tactical Pause, and so on.
[Flags]
public enum PauseSource
{
    None = 0,
    Tactical = 1 << 0,   // Space (4.3.3)
    Menu = 1 << 1,       // Battle Menu (4.3.4)
    Tutorial = 1 << 2,   // Tutorial overlay (8.2, Phase 1.5 M5)
    BattleEnd = 1 << 3   // Battle over: stays paused until the scene reloads
}

// Plain C# pause bookkeeping, so the rules are testable without Unity.
public sealed class PauseState
{
    // Sources that also stop the player from selecting units or giving orders.
    private const PauseSource InputBlockingSources =
        PauseSource.Menu | PauseSource.Tutorial | PauseSource.BattleEnd;

    public PauseSource Active { get; private set; }

    // The simulation is stopped while any source is active.
    public bool IsPaused => Active != PauseSource.None;

    public bool IsTacticalPaused => Has(PauseSource.Tactical);
    public bool IsMenuOpen => Has(PauseSource.Menu);
    public bool IsBattleOver => Has(PauseSource.BattleEnd);

    // Tactical Pause still allows selection and orders (4.3.3); the menu,
    // the tutorial and the end of the battle do not.
    public bool IsInputBlocked => (Active & InputBlockingSources) != PauseSource.None;

    public bool Has(PauseSource source) => (Active & source) == source && source != PauseSource.None;

    // Returns true if the state changed.
    public bool Set(PauseSource source, bool active)
    {
        PauseSource before = Active;

        if (active)
            Active |= source;
        else
            Active &= ~source;

        return Active != before;
    }

    public void Clear() => Active = PauseSource.None;
}
