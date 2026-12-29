using System;

// The primary path chooses the primer. Each run can take one of two payoffs.
internal sealed record PathImprint(string Path,SkillTags Trigger,DamageType Element,StatusDefinition Mark)
{
    internal static readonly PathImprint[] All=[
        new("berserker",SkillTags.Area,DamageType.Fire,StatusDefinition.Burn),
        new("juggernaut",SkillTags.Melee,DamageType.Cold,StatusDefinition.Chill),
        new("blademaster",SkillTags.Melee,DamageType.Lightning,StatusDefinition.Judgment),
        new("elementalist",SkillTags.Status,DamageType.Lightning,StatusDefinition.Chill),
        new("archmage",SkillTags.Projectile,DamageType.Arcane,StatusDefinition.Burn),
        new("battlemage",SkillTags.Area,DamageType.Cold,StatusDefinition.Chill),
        new("assassin",SkillTags.Melee,DamageType.Poison,StatusDefinition.Poison),
        new("trickster",SkillTags.Area,DamageType.Shadow,StatusDefinition.Rot),
        new("duelist",SkillTags.Melee,DamageType.Physical,StatusDefinition.Judgment),
        new("marksman",SkillTags.Projectile,DamageType.Lightning,StatusDefinition.Chill),
        new("beastmaster",SkillTags.Summon,DamageType.Poison,StatusDefinition.Poison),
        new("trapper",SkillTags.Trap,DamageType.Fire,StatusDefinition.Burn),
        new("lich",SkillTags.Duration,DamageType.Shadow,StatusDefinition.Rot),
        new("soulbinder",SkillTags.Summon,DamageType.Holy,StatusDefinition.Judgment),
        new("death-knight",SkillTags.Melee,DamageType.Shadow,StatusDefinition.Rot),
        new("templar",SkillTags.Healing,DamageType.Holy,StatusDefinition.Chill),
        new("crusader",SkillTags.Area,DamageType.Holy,StatusDefinition.Burn),
        new("inquisitor",SkillTags.Status,DamageType.Holy,StatusDefinition.Rot)
    ];
    internal static PathImprint? For(string? path) => Array.Find(All,p=>p.Path==path);
    internal string Hint => $"{Trigger} → {Element} + {Mark.Id} or ward";
    internal string Description(bool attack) => attack ?
        $"{Trigger} cast → next weapon becomes {Element} + {Mark.Id} for one attack within 4s." :
        $"{Trigger} cast → 22 barrier for 4s and recharge 8 shield.";
}

public sealed partial class SkillSystem
{
    private PathImprint? _imprint;
    private float _imprintUntil, _imprintReady;
    private void Prime(SkillDefinition def)
    {
        if (_imprint==null || _time<_imprintReady || !def.Tags.HasFlag(_imprint.Trigger)) return;
        if (Build?.Stacks("inscribe")>0) _imprintUntil=_time+4;
        else if (Build?.Stacks("shelter")>0)
        {
            GrantBarrier(22);
            _player.Recharge(8);
        }
        else return;
        _imprintReady=_time+2.5f;
    }

    private Damage Imprint(Damage attack)
    {
        if (_imprint==null || _time>=_imprintUntil) return attack;
        _imprintUntil=0;
        float change=_player.Gear.DamageBonus(_imprint.Element)-_player.Gear.DamageBonus(attack.Type);
        attack.Contact!.Mark=Status(_imprint.Mark,default);
        return attack with { Type=_imprint.Element, Amount=attack.Amount with { Added=attack.Amount.Added+change } };
    }
}
