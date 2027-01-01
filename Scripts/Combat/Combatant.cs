using System;

public enum DamageType { Physical, Fire, Cold, Lightning, Poison, Holy, Shadow, Arcane }
public readonly record struct Attributes(int Strength, int Dexterity, int Intelligence,
    int Vitality, int Wisdom, int Willpower);

public readonly record struct Stat(float Base, float Added = 0, float Factor = 1)
{
    public float Value => Base * (1 + Added) * Factor;
    public static implicit operator Stat(float value) => new(value);
}

public sealed record CharacterStats(Stat MaxHealth, Stat MoveSpeed, Stat Damage, Stat AttackSpeed,
    Stat CritChance = default, Stat CritMultiplier = default, Stat Armor = default,
    Stat Physical = default, Stat Fire = default, Stat Cold = default, Stat Lightning = default,
    Stat Poison = default, Attributes Attributes = default)
{
    public float Resistance(DamageType type) => type switch
    {
        DamageType.Physical => Physical.Value,
        DamageType.Fire => Fire.Value,
        DamageType.Cold => Cold.Value,
        DamageType.Lightning => Lightning.Value,
        DamageType.Poison => Poison.Value,
        DamageType.Holy or DamageType.Shadow or DamageType.Arcane => (Fire.Value + Cold.Value + Lightning.Value) / 3,
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}

public readonly record struct Damage(long Source, DamageType Type, Stat Amount, float CritChance, float CritMultiplier, WeaponContact? Contact = null, bool Periodic = false, bool Decay = false, float Penetration = 0, bool Shatter = false, bool Volley = false, bool Execute = false, string? Ability = null);
public readonly record struct Hit(long Source, long Target, DamageType Type, int Amount, bool Critical, bool Killed);

public sealed class Combatant
{
    public long Id { get; }
    public CharacterStats BaseStats { get; private set; }
    public GearBonuses Gear { get; private set; } = GearBonuses.Empty;
    public CharacterStats Stats { get; private set; }
    private readonly ResourcePool _health;
    internal DamageType? ResistantTo { get; set; }
    internal const float ExtraResistance = .30f;
    public float SpeedFactor { get; internal set; } = 1;
    private int _barrier;
    public int MaxBarrier { get; private set; }
    public int Barrier
    {
        get => _barrier;
        internal set => MaxBarrier = _barrier = value;
    }
    public int Shield { get; private set; }
    public int MaxShield { get; private set; }
    internal void AddWard(int amount)
    {
        MaxShield += amount;
        Shield += amount;
    }
    internal void Recharge(int amount) => Shield = Math.Min(MaxShield, Shield + amount);
    internal void ClearWard() => Shield = MaxShield = 0;
    public int Health => _health.Current;
    public int Maximum => _health.Maximum;
    public bool Dead => Health == 0;
    public event Action<Hit>? Died;

    public Combatant(long id, CharacterStats stats)
    {
        Id = id;
        BaseStats = Stats = stats;
        _health = new(Math.Max(1, (int)stats.MaxHealth.Value));
    }

    public void SetGear(GearBonuses gear)
    {
        Gear = gear;
        UpdateStats(BaseStats);
    }

    public void UpdateStats(CharacterStats stats)
    {
        BaseStats = stats;
        Stats = Gear.Apply(stats);
        _health.Resize(Math.Max(1, (int)Stats.MaxHealth.Value));
    }

    internal Contract? Challenge { get; set; }
    internal Ledger? Records;
    public void Heal(int amount)
    {
        if (Dead || amount<=0) return;
        int before=Health;
        _health.Recover(Challenge?.Has("attrition")==true ? Math.Max(1,amount*3/4) : amount);
        if (Health>before) Records?.Add("Healing",Health-before);
    }

    public void Restore() => _health.Reset(Maximum);

    public Damage Attack(DamageType type, int weaponRoll = 0) =>
        new(Id, type, Stats.Damage with { Base = Stats.Damage.Base + weaponRoll,
            Added = Stats.Damage.Added + Gear.DamageBonus(type) },
            Stats.CritChance.Value, Stats.CritMultiplier.Value);

    public Hit? Receive(Damage damage, float roll)
    {
        if (Dead) return null;
        bool critical = roll < Math.Clamp(damage.CritChance, 0, 1);
        float raw = damage.Amount.Value * (critical ? Math.Max(1, damage.CritMultiplier) : 1);
        if (damage.Type == DamageType.Physical) raw *= 100 / (100 + Math.Max(0, Stats.Armor.Value)*(Challenge?.Has("frail")==true ? .7f : 1));
        raw *= 1 - Math.Clamp(Stats.Resistance(damage.Type)+(ResistantTo==damage.Type ? ExtraResistance : 0)-damage.Penetration, 0, .8f);
        int amount = (int)Math.Clamp(MathF.Round(raw), Id == 0 && raw > 0 ? 1 : 0, Health + Shield + Barrier);
        int blocked = Math.Min(Barrier,amount);
        _barrier -= blocked; // Damage drains the current grant without rescaling its HUD fill.
        amount -= blocked;
        int absorbed = Math.Min(Shield, amount);
        Shield -= absorbed;
        _health.SetCurrent(Health - (amount - absorbed));
        var hit = new Hit(damage.Source, Id, damage.Type, amount+blocked, critical, Dead);
        if (Dead) Died?.Invoke(hit);
        return hit;
    }
}
