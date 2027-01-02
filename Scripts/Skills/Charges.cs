using System;

public sealed record ChargeRule(string Name, string Gain, int Maximum, float Lifetime, float Interval, int Threshold = 3)
{
    public static ChargeRule? For(Hero h)
    {
        if (h.Class.Id!="rogue") return null;
        var rule=new ChargeRule("Combo Points","Weapon contact, traps or poison casts",5,6,.1f,1);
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
    internal float Remaining => _remaining;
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
    internal readonly record struct EffectIcon(int Glyph,string Name,string Description,float Seconds=0,int Count=1,bool Harmful=false,
        bool Permanent=false,string Until="Until consumed");
    private static readonly GearSlot[] EffectSlots=Enum.GetValues<GearSlot>();
    private readonly System.Collections.Generic.HashSet<Collection> _shownSets=new();
    internal void ActiveEffects(System.Collections.Generic.List<EffectIcon> list)
    {
        if (_imprintUntil>_time && _imprint!=null) list.Add(new(0,"Inscribed weapon",_imprint.Hint,_imprintUntil-_time));
        if (_relayUntil>_time) list.Add(new(16,"Passing Flame","Next manual damage skill gains 35% damage",_relayUntil-_time));
        if (_storedWard>0) list.Add(new(4,"Mirror Ward","Next manual damage skill gains stored power",Count:_storedWard));
        if (_player.Barrier>0) list.Add(new(4,"Barrier",$"Absorbs {_player.Barrier} damage",_wardTime));
        if (_cry>0) list.Add(new(0,"Battle Cry",$"+{_cryPower}% damage",_cry));
        if (_rushTime>0 && PowerOf(Power.Sustain)>0)
            list.Add(new(7,"Sustain",$"+{PowerOf(Power.Sustain)}% attack speed",_rushTime));
        if (_momentum>0 && PowerOf(Power.Combo)>0)
            list.Add(new(3,"Attack speed",$"+{_momentum*PowerOf(Power.Combo)}% attack speed",_chainTime,_momentum));
        if (_riposteTime>0 && PowerOf(Power.Return)>0)
            list.Add(new(0,"Riposte",$"+{PowerOf(Power.Return)}% attack damage",_riposteTime));
        if (_evading>0) list.Add(new(8,"Evading","Avoid incoming hits",_evading));
        if (_combat.PoisonRemaining>0)
            list.Add(new(14,"Poisoned",$"{_combat.PoisonDamage} poison damage every 0.5s before resistance",
                _combat.PoisonRemaining,Harmful:true));
        if (_combat.SlowRemaining>0 && _player.SpeedFactor<1)
            list.Add(new(14,"Slowed",$"Movement reduced by {1-_player.SpeedFactor:P0}",_combat.SlowRemaining,Harmful:true));
        if (_combat.SlowImmunity>0)
            list.Add(new(8,"Slow immunity","Prevents additional slows",_combat.SlowImmunity));

        if (_equipment?.Character is {} hero)
        {
            if (!hero.Legacy) list.Add(new(hero.Class.Icon,hero.Class.Name,hero.Class.Innate.Describe(hero.Resource),Permanent:true));
            if (hero.Path is {} path) list.Add(new(path.Icon,path.Name,path.Innate.Describe(hero.Resource)+" · "+path.Effect,Permanent:true));
            _shownSets.Clear();
            foreach (var slot in EffectSlots)
            {
                if (_equipment.Worn(slot) is not {} item) continue;
                int glyph=Art.Glyph(item.Definition.Id);
                if (item.Word is {} word)
                    list.Add(new(glyph,word.Name,word.Effect.Describe(hero.Resource),Permanent:true));
                if (item.Mark is not {} mark) continue;
                if (mark.Set is {} set)
                {
                    if (!_shownSets.Add(set)) continue;
                    int count=_equipment.SetCount(set);
                    if (count>=2) list.Add(new(glyph,set.Name,set.Pair.Describe(hero.Resource)+
                        (count>=3 ? " · "+set.Trio.Describe(hero.Resource) : ""),Count:count,Permanent:true));
                    continue;
                }
                list.Add(new(glyph,mark.Name,mark.Effect.Describe(hero.Resource)+
                    (mark.Companion is {} bonus ? " · "+bonus.Describe(hero.Resource) : ""),Permanent:true));
                if (mark.Kind=="Curse")
                    list.Add(new(glyph,mark.Name,mark.Drawback.Describe(hero.Resource),Harmful:true,Permanent:true));
            }
        }

    }

    public Charges? Stacks { get; private set; }
    private string? _classId;
    private float _weaponGate, _hurtGate, _killGate, _wardTime;
    private void OnContact(bool critical)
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
    }

    private int SpendFor(SkillDefinition def)
    {
        if (Stacks==null) return 0;
        if (def.RequiredStack!=null) return Stacks.Rule.Name==def.RequiredStack ? Stacks.Count : 0;
        if (!Stacks.Ready || !def.Tags.HasFlag(SkillTags.Damage)) return 0;
        return def.Activation==Activation.Manual && def.Effect.Kind==EffectKind.Drain ? Stacks.Count : 0;
    }

    private bool TriggersRelease(SkillDefinition def,int spent) =>
        _classId=="rogue" ? spent>0 : def.Activation==Activation.Manual && def.Tags.HasFlag(SkillTags.Damage);

    private void GrantBarrier(int amount)
    {
        if (amount<=0 || amount<_player.Barrier) return;
        _player.Barrier=amount;
        _wardTime=4;
    }

    private void ChargeCast(SkillDefinition def, int cost, int spent)
    {
        if (TriggersRelease(def,spent))
        {
            if (PowerOf(Power.ReleaseWard)>0) GrantBarrier(8);
            if (PowerOf(Power.ReleaseHeal)>0) _player.Heal(3);
        }
        if (Stacks==null) return;
        if (spent>0)
        {
            Stacks.Spend(spent);
            if (PowerOf(Power.Nightfall)>0) { _evading=.45f; _evadeWindow=.6f; }
            if (PathId=="trickster") Slots.Tick(.25f*spent);
        }
        else if (cost>0 && (def.Effect.Kind==EffectKind.Trap || def.Effect.Status==StatusDefinition.Poison))
            Stacks.Gain();
    }
}
