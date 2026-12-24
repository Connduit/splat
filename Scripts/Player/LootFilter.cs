using System;
using System.Collections.Generic;

public sealed class LootFilter
{
    private readonly HashSet<(Quality, GearSlot)> _excluded = new();
    public bool Hidden { get; private set; }
    public bool ShowGold { get; private set; } = true;
    public bool SkipExcluded { get; private set; }
    public event Action? Changed;

    public bool Includes(Quality quality, GearSlot slot) => !_excluded.Contains((quality, slot));

    public void Toggle(Quality quality, GearSlot slot)
    {
        if (!_excluded.Add((quality, slot))) _excluded.Remove((quality, slot));
        Changed?.Invoke();
    }

    public void ToggleVisibility()
    {
        Hidden = !Hidden;
        Changed?.Invoke();
    }

    public void ToggleGold()
    {
        ShowGold = !ShowGold;
        Changed?.Invoke();
    }

    public void TogglePickup()
    {
        SkipExcluded = !SkipExcluded;
        Changed?.Invoke();
    }

    public void Reset()
    {
        _excluded.Clear();
        ShowGold = true;
        SkipExcluded = Hidden = false;
        Changed?.Invoke();
    }
}
