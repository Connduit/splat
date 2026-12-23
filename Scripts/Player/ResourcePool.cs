using System;

public sealed class ResourcePool
{
    public int Maximum { get; }
    public int Current { get; private set; }
    public event Action? Changed;

    public ResourcePool(int maximum)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximum);
        Current = Maximum = maximum;
    }

    public void SetCurrent(int value)
    {
        int next = Math.Clamp(value, 0, Maximum);
        if (Current == next) return;
        Current = next;
        Changed?.Invoke();
    }
}
