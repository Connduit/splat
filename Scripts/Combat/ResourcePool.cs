using System;

public sealed class ResourcePool
{
    public int Maximum { get; private set; }
    public int Current { get; private set; }
    public event Action? Changed;

    public ResourcePool(int maximum) => Reset(maximum);

    public void Reset(int maximum)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximum);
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

    public void SetCurrent(int value)
    {
        int next = Math.Clamp(value, 0, Maximum);
        if (Current == next) return;
        Current = next;
        Changed?.Invoke();
    }
}
