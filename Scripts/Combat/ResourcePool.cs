using System;

public sealed class ResourcePool
{
    public int Maximum { get; private set; }
    public int Current { get; private set; }
    public event Action? Changed;
    internal CombatMeter? Meter;

    public ResourcePool(int maximum) => Reset(maximum);

    public void Reset(int maximum)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximum);
        _fraction = 0;
        Current = Maximum = maximum;
        Changed?.Invoke();
    }

    public void Resize(int maximum)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximum);
        if (Maximum == maximum) return;
        Current = Math.Min(Current, maximum);
        Maximum = maximum;
        Changed?.Invoke();
    }

    private float _fraction;

    public bool CanSpend(int cost) => cost >= 0 && Current >= cost;

    public void Spend(int cost)
    {
        if (!CanSpend(cost)) throw new InvalidOperationException("Insufficient resource or invalid cost");
        SetCurrent(Current - cost);
    }

    public void Recover(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        SetCurrent(Current + Math.Min(amount, Maximum - Current));
    }

    public void Regenerate(float rate, float delta)
    {
        if (Current == Maximum || rate <= 0) return;
        _fraction += rate * delta;
        int amount = (int)_fraction;
        _fraction -= amount;
        Recover(amount);
    }

    public void SetCurrent(int value)
    {
        int next = Math.Clamp(value, 0, Maximum);
        if (Current == next) return;
        Meter?.Resource(next-Current);
        Current = next;
        Changed?.Invoke();
    }
}
