using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using static GearStat;

public sealed record Passive(string Id, string Name, string Description, Bonus Bonus, string? Requires = null, int Cost = 1);

public sealed record LevelRules(int Cap = 100, int First = 100, int Growth = 40, int Attributes = 1, int Passives = 1)
{
    public int Required(int level) => First + (level - 1) * Growth;

    public int Earned(int level, ExitReason reason, long runXp, bool hard, bool trial, int delveFloors=0)
    {
        if (runXp <= 0 || level >= Cap) return 0;
        int cost = Required(level);
        if (reason == ExitReason.Death) return (int)Math.Min(cost / 4, runXp / 20);
        if (reason is not (ExitReason.Completed or ExitReason.Extracted)) return 0;

        // Ease into the cap so long clears still reward collecting more orbs.
        decimal converted = runXp * (reason == ExitReason.Completed ? .25m : .20m);
        if (hard) converted *= 2;
        if (trial) converted *= 1.2m;
        // Preserve the first Delve checkpoint and move both limits with cleared depth.
        decimal threshold = cost * (1m + .25m * Math.Max(0,delveFloors-2));
        if (converted > threshold) converted = threshold + (converted - threshold) / 10;
        return (int)Math.Min(int.MaxValue,Math.Min(threshold + cost * .5m, converted));
    }
}

public sealed partial class Hero
{
    public static readonly LevelRules Rules = new();
    public static readonly GearStat[] Primary = [Strength, Dexterity, Intelligence, Vitality, Wisdom, Willpower];
    public static readonly Passive[] Tree =
    [
        new("edge", "Edge", "+12% physical damage", new(PhysicalDamage, 12)),
        new("tempo", "Tempo", "+8% attack speed", new(AttackSpeed, 8), "edge"),
        new("focus", "Focus", "+5% critical chance", new(CritChance, 5), "tempo"),
        new("spark", "Spark", "+12% elemental damage", new(ElementalDamage, 12)),
        new("flood", "Flood", "+3 resource per second", new(ManaRegen, 3), "spark"),
        new("impact", "Impact", "+15% area skill damage", new(AreaDamage, 15), "spark"),
        new("heart", "Heart", "+40 health", new(Health, 40)),
        new("steel", "Steel", "+20 armor", new(Armor, 20), "heart"),
        new("stride", "Stride", "+7% move speed", new(Speed, 7), "heart")
    ];
    public static int UnlockAt(string id) =>
        SkillCatalog.All.FirstOrDefault(s => s.Id == id)?.UnlockLevel ?? int.MaxValue;

    [JsonRequired] public Guid Id { get; init; } = Guid.NewGuid();
    [JsonRequired] public string Name { get; init; } = "Aster";
    [JsonRequired] public string Archetype { get; init; } = "Wayfarer";
    [JsonRequired] public int Level { get; set; } = 1;
    [JsonRequired] public int Experience { get; set; }
    [JsonRequired] public int AttributePoints { get; set; }
    [JsonRequired] public int PassivePoints { get; set; }
    [JsonRequired] public Dictionary<GearStat, int> Allocated { get; init; } = new();
    [JsonRequired] public HashSet<string> Learned { get; init; } = new();
    [JsonRequired] public HashSet<string> Unlocked { get; init; } = ["fireball", "lightning"];
    [JsonRequired] public int Manual { get; init; } = 4;
    [JsonRequired] public string?[] Skills { get; init; } = ["fireball", null, null, null, "lightning", null, null, null];

    internal bool CanEnter(Province region,DungeonType type,WorldRecord world) =>
        world.Open(region,Level) && (region.Index==0 || Clears.Contains(Province.All[region.Index-1].Id+"/"+type));

    [JsonPropertyName("SkillUses")] // Preserve existing mastery progress.
    public Dictionary<string,int> SkillXp { get; set; } = new();
    public Dictionary<string,Guid> SkillHosts { get; set; } = new();
    public HashSet<string> DisabledAutos { get; set; } = new();
    [JsonIgnore] internal bool LevelRefillPending { get; set; }
    public string? MouseSkill { get; set; }
    public HashSet<string> Clears { get; set; } = new();
    public bool UsesSkillProgression { get; set; }
    public const int SkillCap=11;
    public static int XpFor(int level) => 500*level*(level-1);
    public int SkillLevel(string id)
    {
        int level=1;
        while (level<SkillCap && SkillXp.GetValueOrDefault(id)>=XpFor(level+1)) level++;
        return level;
    }
    public string SkillProgress(string id)
    {
        int level=SkillLevel(id);
        return $"Lv {level}   ·   "+(level==SkillCap ? "Max" :
            $"{SkillXp.GetValueOrDefault(id)-XpFor(level)}/{XpFor(level+1)-XpFor(level)} XP");
    }
    internal void GrantSkillXp(string id,int xp)
    {
        if (xp>0 && Unlocked.Contains(id))
            SkillXp[id]=(int)Math.Min(XpFor(SkillCap),(long)SkillXp.GetValueOrDefault(id)+xp);
    }

    public void Grant(int amount)
    {
        if (amount <= 0) return;
        long total = (long)Experience + amount;
        while (Level < Rules.Cap && total >= Rules.Required(Level))
        {
            total -= Rules.Required(Level++);
            LevelRefillPending=true;
            AttributePoints += Rules.Attributes;
            PassivePoints += Rules.Passives;
        }
        Experience = Level == Rules.Cap ? 0 : (int)total;
        LearnByLevel();
    }

    internal void LearnByLevel()
    {
        foreach (var skill in SkillCatalog.All)
            if (skill.UnlockLevel <= Level) Unlocked.Add(skill.Id);
    }

    public bool Allocate(GearStat stat)
    {
        if (AttributePoints <= 0 || !Primary.Contains(stat)) return false;
        Allocated[stat] = Allocated.GetValueOrDefault(stat) + 1;
        AttributePoints--;
        return true;
    }

    [JsonIgnore] public int AttributeRefundCost => Allocated.Values.Sum()*Price;

    public bool RefundAttributes(Loadout pack)
    {
        int cost=AttributeRefundCost;
        if (pack.Character!=this || pack.InDungeon || cost<=0 || pack.Gold<cost ||
            Enum.GetValues<GearSlot>().Select(pack.Worn).Any(i=>i!=null && !i.Definition.Meets(this,includeAllocated:false)))
            return false;
        pack.Collect(-cost,0);
        AttributePoints += Allocated.Values.Sum();
        Allocated.Clear();
        return true;
    }

    public void EquipClassPair()
    {
        Unlocked.Add(Class.ManualSkill);
        Unlocked.Add(Class.AutoSkill);
        Assign(0,Class.ManualSkill);
        Assign(Manual,Class.AutoSkill);
    }

    internal void MigrateClassPair()
    {
        var old = Class.Id switch
        {
            "warrior" => ("whirlwind","orbit"),
            "rogue" => ("whirlwind","lightning"),
            "necromancer" => ("fireball","orbit"),
            "paladin" => ("whirlwind","aura"),
            _ => ("fireball","lightning")
        };
        Unlocked.Add(Class.ManualSkill);
        Unlocked.Add(Class.AutoSkill);
        if (Favored == null && Skills.Count(s=>s!=null)==2 &&
            (Skills[0],Skills[Manual]) == old) EquipClassPair();
    }

    public bool Assign(int index, string? id)
    {
        if ((uint)index >= Skills.Length) return false;
        if (id != null)
        {
            var def = SkillCatalog.All.FirstOrDefault(s => s.Id == id);
            if (def == null || !Unlocked.Contains(id) || (index < Manual) != (def.Activation == Activation.Manual))
                return false;
            int previous = Array.IndexOf(Skills, id);
            if (previous >= 0) Skills[previous] = Skills[index];
        }
        Skills[index] = id;
        return true;
    }

    public string? Favored { get; set; }

    public bool Favor(int index)
    {
        if ((uint)index >= Skills.Length || Skills[index] is not { } id || !Unlocked.Contains(id)) return false;
        Favored = Favored == id ? null : id;
        return true;
    }

    public SkillLoadout CreateSlots()
    {
        var slots = new SkillLoadout(Manual, Skills.Length - Manual);
        ApplySlots(slots);
        return slots;
    }

    // Reuse live instances so changing sockets cannot reset cooldowns or run ranks.
    internal void ApplySlots(SkillLoadout slots)
    {
        for (int i = 0; i < slots.Count; i++) slots.Equip(i, null);
        for (int i = 0; i < slots.Count; i++)
            if (Skills[i] is { } id)
            {
                slots.Equip(i, SkillCatalog.All.Single(s => s.Id == id));
                slots[i]!.Modify(Favored == id ? new(CooldownReduction:.1f) : default);
            }
    }

    public IEnumerable<Bonus> Bonuses()
    {
        foreach (var node in Mastery.Nodes)
            for (int rank=0;rank<Mastery.Ranks.GetValueOrDefault(node.Id);rank++) yield return node.Bonus;
        for (int i = 0; i < Primary.Length; i++)
            yield return new(Primary[i], (Legacy ? 1 : Class.Attributes[i]) + Allocated.GetValueOrDefault(Primary[i]));
        if (!Legacy)
        {
            yield return new(Health, Class.Health - 300);
            yield return new(Armor, Class.Armor - 25);
            yield return Class.Innate;
        }
        if (Path != null) yield return Path.Innate;
        if (Resource.Name=="Mana" && PowerTotal(Power.MagicPool)>0) yield return new(Mana,16);
        if (Resource.Name=="Energy" && PowerTotal(Power.EnergyPool)>0) yield return new(Mana,8);
        foreach (var node in Active)
            foreach (var stat in node.Stats)
                yield return stat with { Value = stat.Value * Rank(node.Id) };
    }
}
