
using System;
using UnityEngine;

// Runtime morale of one unit (Project Context 10, 17.3).
// Starts at MaxMorale, only goes down in Phase 1 (no recovery), never below 0.
// Plain C# class, so it can be tested on its own.
public class UnitMorale
{
    private readonly MoraleConfig config;

    public float Current { get; private set; }
    public float Max { get; private set; }
    public MoraleState State { get; private set; }

    // (previous, new) whenever the state changes.
    public event Action<MoraleState, MoraleState> StateChanged;

    public UnitMorale(MoraleConfig config, float maxMorale)
    {
        if (config == null)
            throw new ArgumentNullException(nameof(config));

        this.config = config;
        Max = Mathf.Max(0f, maxMorale);
        Current = Max;
        State = MoraleFormulas.GetState(config, Current);
    }

    // CurrentMorale = max(0, CurrentMorale - loss), then update the state.
    // Routed never recovers.
    public void ApplyLoss(float loss)
    {
        if (loss <= 0f)
            return;

        Current = Mathf.Max(0f, Current - loss);

        MoraleState newState = MoraleFormulas.GetState(config, Current);

        if (State == MoraleState.Routed || newState == State)
            return;

        MoraleState previous = State;
        State = newState;
        StateChanged?.Invoke(previous, newState);
    }
}
