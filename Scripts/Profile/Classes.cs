using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using static GearStat;

public sealed record ResourceRule(string Name, string Short, string Color, int Capacity, int Start,
    int Regen, int OnWeapon = 0, int OnHurt = 0, int OnKill = 0, int OnHeal = 0,
    int IdleDecay = 0, int IdleRecovery = 0)
{
    public string Sources => $"{Regen}/s base" +
        (OnWeapon > 0 ? $"   +{OnWeapon} weapon hit" : "") +
        (OnHurt > 0 ? $"   +{OnHurt} hurt" : "") +
        (OnKill > 0 ? $"   +{OnKill} kill" : "") +
        (OnHeal > 0 ? $"   +{OnHeal} heal" : "") +
        (IdleDecay > 0 ? $"   −{IdleDecay}/s idle" : "") +
        (IdleRecovery > 0 ? $"   +{IdleRecovery}/s idle" : "");
}

public sealed record Calling(string Id, string Name, string Description, int Icon, int[] Attributes,
    int Health, int Armor, ResourceRule Resource, string WeaponId, string ManualSkill, string AutoSkill,
    Bonus Innate, Bonus Training, SkillTags Tags, int PrimaryLevel = 3, int SecondaryLevel = 8, int Portrait = 0, string? Offhand = null)
{
    public IEnumerable<PathRule> Paths => PathRule.All.Where(p => p.ClassId == Id);
    public static readonly Calling[] All =
    [
        new("warrior","Warrior","Close-range cleaves and sustained aggression",0,[6,2,1,5,1,0],330,35,
            new("Rage","RG","ab4926",90,30,0,10,8,IdleDecay:4),"sword","whirlwind","orbit",
            new(PhysicalDamage,12),new(GearStat.Health,35),SkillTags.Area),
        new("mage","Mage","Ranged spells and elemental defenses",2,[1,1,6,2,5,3],260,12,
            new("Mana","MP","26549c",115,115,10),"staff","fireball","nova",
            new(Resistance,12),new(ElementalDamage,12),SkillTags.Status),
        new("rogue","Rogue","Fast critical strikes and mobile burst",3,[2,6,1,2,1,2],265,18,
            new("Energy","EN","826422",50,50,19),"dagger","whirlwind","lightning",
            new(Speed,12),new(CritChance,6),SkillTags.Damage),
        new("ranger","Ranger","Precise volleys and battlefield control",1,[3,6,2,2,2,1],280,19,
            new("Focus","FO","277350",75,40,1,12,IdleRecovery:4),"bow","fireball","lightning",
            new(CritChance,8),new(AttackSpeed,12),SkillTags.Projectile),
        new("necromancer","Necromancer","Turn fallen enemies into fuel for burning volleys",13,[1,2,5,3,4,1],275,16,
            new("Essence","ES","673e89",95,48,0,OnKill:7),"staff","fireball","orbit",
            new(ElementalDamage,10),new(AreaDamage,15),SkillTags.Duration),
        new("paladin","Paladin","Shielded melee with restorative magic",4,[4,1,2,5,3,1],310,28,
            new("Faith","FA","987029",85,35,1,4,9,OnHeal:12),"sword","whirlwind","aura",
            new(Resistance,8),new(GearStat.Armor,22),SkillTags.Healing,Offhand:"shield")
    ];
    public static Calling Find(string id) => All.Single(c => c.Id == id);
}

public sealed record PathRule(string ClassId, string Id, string Name, int Icon, string Effect,
    Bonus Innate, Bonus Root, Bonus Branch, Bonus Mastery, SkillTags Tags, SkillModifiers Skills = default)
{
    public Passive[] Nodes =>
    [
        new(Id+".root","Foundation",Root.ToString(),Root),
        new(Id+".branch","Technique",Branch.ToString(),Branch,Id+".root"),
        new(Id+".master","Mastery",Mastery.ToString(),Mastery,Id+".root",2)
    ];

    public static readonly PathRule[] All =
    [
        new("warrior","berserker","Berserker",0,"At half Rage or more, attack 40% faster.",new(AttackSpeed,10),new(Strength,4),new(Speed,8),new(PhysicalDamage,25),SkillTags.Damage),
        new("warrior","juggernaut","Juggernaut",4,"Taking damage restores 12 shield every 2s. Start with 30 shield.",new(GearStat.Armor,30),new(Vitality,5),new(Resistance,8),new(GearStat.Health,90),SkillTags.Area),
        new("warrior","blademaster","Blademaster",3,"Every third weapon swing or shot is a guaranteed critical.",new(CritMultiplier,30),new(Dexterity,5),new(AttackSpeed,12),new(CritChance,12),SkillTags.Damage),
        new("mage","elementalist","Elementalist",10,"Chain Lightning chills. Status skills gain 60% status duration.",new(ElementalDamage,15),new(Intelligence,5),new(Area,12),new(AreaDamage,24),SkillTags.Status,new(StatusDuration:.6f)),
        new("mage","archmage","Archmage",2,"Above half Mana, damaging skills gain 45% damage.",new(Mana,60),new(Wisdom,6),new(ManaRegen,5),new(Cooldown,14),SkillTags.Damage),
        new("mage","battlemage","Battlemage",0,"Weapon hits empower the next manual cast by 65%.",new(GearStat.Armor,18),new(Strength,5),new(AttackSpeed,10),new(ElementalDamage,25),SkillTags.Damage),
        new("rogue","assassin","Assassin",3,"Weapon hits against full-health enemies always crit.",new(CritMultiplier,45),new(Dexterity,4),new(Speed,10),new(CritChance,14),SkillTags.Damage),
        new("rogue","trickster","Trickster",7,"Dodges recover 20 resource and trim 1s from cooldowns.",new(Speed,10),new(Dexterity,5),new(Area,12),new(Cooldown,14),SkillTags.Area),
        new("rogue","duelist","Duelist",0,"With a weapon in each hand, attack 40% faster.",new(AttackSpeed,10),new(Strength,5),new(GearStat.Armor,20),new(PhysicalDamage,25),SkillTags.Damage),
        new("ranger","marksman","Marksman",1,"Weapon projectiles pierce two additional enemies.",new(CritChance,7),new(Dexterity,5),new(CritMultiplier,30),new(PhysicalDamage,25),SkillTags.Projectile),
        new("ranger","beastmaster","Beastmaster",8,"A hawk periodically strikes a nearby target (1.4s).",new(PhysicalDamage,12),new(Strength,5),new(GearStat.Health,45),new(AttackSpeed,20),SkillTags.Damage),
        new("ranger","trapper","Trapper",9,"Dodging leaves a chilling trap for 4s.",new(Area,20),new(Speed,6),new(AreaDamage,15),new(Cooldown,15),SkillTags.Area),
        new("necromancer","lich","Lich",13,"Spending Essence adds Shadow decay to manual hits.",new(ElementalDamage,15),new(Intelligence,5),new(Mana,25),new(AreaDamage,25),SkillTags.Duration),
        new("necromancer","soulbinder","Soulbinder",12,"Kills bind up to three attacking souls for 8s each.",new(GearStat.Health,40),new(Vitality,5),new(ManaRegen,3),new(ElementalDamage,25),SkillTags.Duration),
        new("necromancer","death-knight","Death Knight",0,"Weapon hits drain 5 health once per attack.",new(GearStat.Armor,28),new(Strength,6),new(GearStat.Health,45),new(AttackSpeed,20),SkillTags.Damage),
        new("paladin","templar","Templar",4,"Healing Aura restores 25 shield. Start with 60 shield.",new(GearStat.Armor,22),new(Vitality,5),new(Resistance,9),new(Cooldown,15),SkillTags.Healing,new(CooldownReduction:.2f)),
        new("paladin","crusader","Crusader",0,"Every third weapon attack releases a Holy nova.",new(PhysicalDamage,15),new(Strength,6),new(Area,15),new(ElementalDamage,25),SkillTags.Area),
        new("paladin","inquisitor","Inquisitor",15,"Deal 35% more direct damage to afflicted enemies.",new(ElementalDamage,15),new(Intelligence,5),new(CritChance,7),new(AreaDamage,25),SkillTags.Status)
    ];
}

public sealed partial class Hero
{
    public string? ClassId { get; set; }
    public bool Legacy { get; set; }
    public string? PathId { get; set; }
    public string? SecondaryId { get; set; }
    public HashSet<string> Talents { get; init; } = new();
    public int ExtraPoints { get; set; }
    [JsonIgnore] public Calling Class => Calling.Find(ClassId ?? "mage");
    [JsonIgnore] public PathRule? Path => Class.Paths.SingleOrDefault(p => p.Id == PathId);
    [JsonIgnore] public PathRule? Secondary => Class.Paths.SingleOrDefault(p => p.Id == SecondaryId);
    [JsonIgnore] public ResourceRule Resource => Legacy ? new("Mana","MP","26549c",100,100,10) : Class.Resource;
    [JsonIgnore] public Passive Training => new(Class.Id+".training","Class training",Class.Training.ToString(),Class.Training);
    [JsonIgnore] public IEnumerable<Passive> Options =>
        new[] { Training }.Concat(Path?.Nodes ?? []).Concat(Secondary?.Nodes.Take(1) ?? []);
    [JsonIgnore] public int Points => Level - 1 + ExtraPoints - Options.Where(n => Talents.Contains(n.Id)).Sum(n => n.Cost);

    public bool ChoosePath(string id, bool secondary = false)
    {
        if (!Class.Paths.Any(p => p.Id == id) || PathId == id || SecondaryId == id) return false;
        if (secondary)
        {
            if (Level < Class.SecondaryLevel || Path == null || SecondaryId != null) return false;
            SecondaryId = id;
        }
        else
        {
            if (Level < Class.PrimaryLevel || PathId != null) return false;
            PathId = id;
        }
        return true;
    }

    public bool CanTrain(Passive node) => Points >= node.Cost && !Talents.Contains(node.Id) &&
        (node.Requires == null || Talents.Contains(node.Requires) &&
            !Options.Any(other => other.Requires == node.Requires && Talents.Contains(other.Id)));

    public bool Train(string id)
    {
        var node = Options.SingleOrDefault(n => n.Id == id);
        return node != null && CanTrain(node)
            && Talents.Add(id);
    }

    public void ResetPaths()
    {
        Talents.Clear();
        PathId = SecondaryId = null;
    }

    public bool ValidPaths() => ClassId != null && (!Legacy || ClassId == "mage") &&
        (PathId == null || Path != null && Level >= Class.PrimaryLevel) &&
        (SecondaryId == null || Secondary != null && Path != null && Path != Secondary && Level >= Class.SecondaryLevel) &&
        (Path == null || Path.Nodes.Count(n => n.Requires != null && Talents.Contains(n.Id)) <= 1) &&
        ExtraPoints is >= 0 and <= 10000 && Points >= 0 &&
        Talents.All(id => Options.Any(n => n.Id == id && (n.Requires == null || Talents.Contains(n.Requires))));
}
