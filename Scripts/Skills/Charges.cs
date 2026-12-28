using System;

public sealed record ChargeRule(string Name, string Gain, int Maximum, float Lifetime, float Interval, int Threshold = 3)
{
    public static ChargeRule? For(Hero h)
    {
        ChargeRule? rule = h.Class.Id switch
        {
            "mage" when h.PathId=="archmage" => new("Arcane Charges","Paid casts",6,9,.3f),
            "rogue" => new("Combo Points","Weapon hits",5,6,.1f,1),
            "paladin" when h.PowerTotal(Power.Faith)>0 => new("Faith","Weapon hits, blocks or healing",5,10,.4f),
            _ => null
        };
        if (rule == null) return null;
        return rule with { Maximum=rule.Maximum+h.PowerTotal(Power.ChargeCap),
            Lifetime=rule.Lifetime+h.PowerTotal(Power.Persistence),
            Interval=rule.Interval/(1+.01f*h.PowerTotal(Power.ChargeRate)) };
    }
}

public sealed class Charges(ChargeRule rule)
{
    public ChargeRule Rule { get; } = rule;
    public int Count { get; private set; }
    public bool Ready => Count >= Rule.Threshold;
    private float _gate, _remaining;
    public void Gain(int amount = 1)
    {
        if (_gate > 0) return;
        Count = Math.Min(Rule.Maximum,Count+Math.Clamp(amount,0,2));
        _gate = Rule.Interval;
        _remaining = Rule.Lifetime;
    }
    public void Spend(int amount) => Count = Math.Max(0,Count-amount);
    public void Tick(float delta)
    {
        _gate -= delta;
        if (Count > 0 && (_remaining -= delta) <= 0)
        {
            int lost = 1+(int)(-_remaining);
            Count = Math.Max(0,Count-lost);
            _remaining += lost;
        }
    }
}

public sealed partial class SkillSystem
{
    public Charges? Stacks { get; private set; }
    private string? _classId;
    private float _weaponGate, _hurtGate, _killGate, _wardTime;
    private void OnContact(bool critical, bool marked)
    {
        if (_weaponGate <= 0)
        {
            Resource.Recover(Rule.OnWeapon+PowerOf(Power.StrikeGain)+(Rule.Name=="Rage"?2*PowerOf(Power.FuryPool):0));
            if (Rule.Name!="Rage") Pool("Rage")?.Recover(ResourcePlan.Fury.OnWeapon);
            _weaponGate = Rule.GainInterval;
        }
        if (_classId=="rogue")
            Stacks?.Gain(PathId=="trickster" && _contacts==2 || PathId=="assassin" && critical ||
                PathId=="duelist" && _equipment?.Main.Behavior!=AttackBehavior.Projectile ? 2 : 1);
        if (_classId=="paladin")
            Stacks?.Gain(PathId=="crusader" || PathId=="inquisitor" && marked ? 2 : 1);
    }

    private void ChargeCast(SkillDefinition def, int cost, int spent)
    {
        if (Stacks == null) return;
        if (spent > 0)
        {
            Stacks.Spend(spent);
            if (_classId=="paladin" && def.Id!="divine-shield" && _player.Barrier <= 12*spent)
            {
                _player.Barrier = (PathId=="templar"?12:6)*spent;
                _wardTime = 4;
            }
            if (PathId=="trickster") Slots.Tick(.25f*spent);
            return;
        }
        if (cost == 0) return;
        if (PathId=="archmage") Stacks.Gain(cost>=15 ? 2 : 1);
        if (_classId=="paladin" && def.Effect.Kind==EffectKind.Heal) Stacks.Gain(PathId=="templar"?2:1);
    }
}
