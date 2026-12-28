using System;

public sealed record ChargeRule(string Name, string Gain, int Maximum, float Lifetime, float Interval, int Threshold = 3)
{
    public static ChargeRule For(Hero h)
    {
        ChargeRule rule = h.Class.Id switch
        {
            "warrior" => new("Momentum","Weapon hits",5,3,.12f),
            "mage" => new("Arcane Charges","Paid spells",h.PathId=="archmage"?6:4,9,.3f),
            "rogue" => new("Combo Points","Weapon hits",5,6,.1f),
            "ranger" => new("Focus","Ranged hits",4,7,.2f),
            "necromancer" => new("Essence","Kills or paid casts",6,12,.6f),
            _ => new("Faith","Weapon hits or healing",5,10,.4f)
        };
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
    private bool _afterCast;
    private void OnContact(bool critical, bool marked)
    {
        if (_weaponGate <= 0)
        {
            Resource.Recover(Rule.OnWeapon+PowerOf(Power.StrikeGain)+(Rule.Name=="Rage"?2*PowerOf(Power.FuryPool):0));
            if (Rule.Name!="Rage") Pool("Rage")?.Recover(ResourcePlan.Fury.OnWeapon);
            _weaponGate = Rule.GainInterval;
        }
        bool ranged = _equipment?.Main.Behavior == AttackBehavior.Projectile;
        switch (_classId)
        {
            case "warrior":
                Stacks!.Gain(PathId=="berserker" || PathId=="blademaster" && _afterCast ? 2 : 1);
                break;
            case "mage" when PathId=="battlemage": Stacks!.Gain(); break;
            case "rogue": Stacks!.Gain(PathId=="trickster" && _contacts==2 || PathId=="assassin" && critical || PathId=="duelist" && !ranged ? 2 : 1); break;
            case "ranger" when ranged: Stacks!.Gain(PathId=="marksman" || critical ? 2 : 1); break;
            case "necromancer" when PathId=="death-knight" && !ranged: Stacks!.Gain(); break;
            case "paladin": Stacks!.Gain(PathId=="crusader" || PathId=="inquisitor" && marked ? 2 : 1); break;
        }
        _afterCast = false;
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
            if (PathId=="death-knight") _player.Heal(3*spent);
            if (PathId=="trickster") Slots.Tick(.25f*spent);
            if (PathId=="berserker") Resource.Recover(Math.Min(cost/2,spent));
        }
        if (def.Activation == Activation.Manual) _afterCast = true;
        if (cost == 0 || spent > 0) return;
        if (_classId=="mage") Stacks.Gain(PathId=="archmage" && cost>=15 ||
            PathId=="elementalist" && def.Effect.Status!=null ? 2 : 1);
        if (_classId=="necromancer") Stacks.Gain(PathId=="lich" ? 2 : 1);
        if (_classId=="paladin" && def.Effect.Kind==EffectKind.Heal) Stacks.Gain(PathId=="templar"?2:1);
    }
}
