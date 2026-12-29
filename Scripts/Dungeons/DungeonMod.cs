using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public sealed record DungeonMod(string Id, string Name, string Description, int Risk, int Reward, int Min = 1,
    string Group = "", int Weight = 10, DungeonType[]? Formats = null, string? ExcludeRegion = null,
    string? Conflict = null, int Max = 20)
{
    private static readonly DungeonType[] Rooms = [DungeonType.Hunt, DungeonType.Exploration, DungeonType.Expedition];
    private static readonly DungeonType[] Waves = [DungeonType.Delve, DungeonType.Survival, DungeonType.Siege];
    public static readonly DungeonMod[] Pool = [
        new("frenzy","Frenzied","25% faster ordinary attacks",2,7,Group:"tempo"),
        new("rush","Relentless","Enemies move 18% faster",2,7,Group:"tempo"),
        new("armor","Hardened","Enemies gain 28 armor",2,7,Group:"guard"),
        new("ward","Warded","Enemies resist 16% nonphysical damage",2,7,Group:"guard"),
        new("force","Brutal","15% stronger enemy hits",3,10,Conflict:"frail"),
        new("overrun","Overrun","25% more initial enemies per group",2,8),
        new("elites","Elite Infestation","Shorter elite intervals in waves",3,10,3,Formats:Waves),
        new("reserve","Reserves","Three extra reinforcements per room",2,8,Formats:Rooms),
        new("assault","Assault","Wave downtime reduced by 20%",2,7,2,Formats:Waves),
        new("corrupt","Corrupted","Extra champion per main combat room",3,12,4,Formats:Rooms),
        new("fire","Burning Ruins","Pulses deal 26 fire damage",3,10,3,"field",ExcludeRegion:"woods"),
        new("arcane","Instability","Pulses repeat 25% sooner as Arcane",2,7,1,"field"),
        new("wide","Fault Lines","Pulse radius grows by 22",2,7,1,"field"),
        new("attrition","Attrition","Healing reduced by 25%",3,10,5,"player"),
        new("strain","Resource Strain","Positive passive recovery reduced by 25%",2,8,3,"player"),
        new("frail","Frailty","Player armor reduced by 30%",2,8,1,"player"),
        new("hoard","Hoard","Equipment chance +20% relative",0,0,Weight:3,Group:"fortune"),
        new("iron","Foundry","Two extra iron per iron drop",0,0,Weight:3,Group:"fortune"),
        new("fine","Refinement","Extra 8% upgrade chance",0,0,Weight:3,Group:"fortune")
    ];
}

public sealed record LootFocus(string Id, string Name, string Kind, ItemCategory Category = 0, GearStat? Rune = null)
{
    public static readonly LootFocus[] All = Inscription.All.Where(i=>i.Boss==null).Select(i => new LootFocus(i.Id, i.Name, i.Kind))
        .Concat(new[] { ItemCategory.Weapon, ItemCategory.Armor, ItemCategory.Shield, ItemCategory.Offhand, ItemCategory.Accessory }
            .Select(c => new LootFocus("base/" + c, c.ToString(), "Category", c)))
        .Concat(Smithing.Runes.Select(r => new LootFocus("rune/" + r.Stat, Smithing.RuneName(r.Stat), "Rune", Rune: r.Stat))).ToArray();
}

public sealed partial record Contract
{
    public string[] Mods { get; init; } = [];
    public string? Target { get; init; }
    [JsonIgnore] public IEnumerable<DungeonMod> Active => DungeonMod.Pool.Where(m => Has(m.Id));
    [JsonIgnore] public int Risk => Active.Sum(m => m.Risk);
    [JsonIgnore] public int Bonus => Math.Min(90, Tier * 2 + Active.Sum(m => m.Reward));
    [JsonIgnore] public int LevelBonus => Math.Min(25, 3 + Tier + Risk / 3);
    public bool Has(string id) => Array.IndexOf(Mods, id) >= 0;

    public bool Compatible()
    {
        if (Tier < 1 || Tier > Endgame.Last || Mods == null || Active.Count() != Mods.Length ||
            Target != null && !LootFocus.All.Any(i => i.Id == Target)) return false;
        var band = Endgame.Band(Tier);
        return Mods.Length <= band.Capacity && Risk <= band.Budget &&
            Active.All(m => Tier >= m.Min && Tier <= m.Max && Region != m.ExcludeRegion &&
                (m.Formats == null || m.Formats.Contains(Format)) && (m.Conflict == null || !Has(m.Conflict))) &&
            Active.Where(m => m.Group != "").Select(m => m.Group).Distinct().Count() == Active.Count(m => m.Group != "");
    }

    public Contract? Add(int seed, string? exclude = null)
    {
        var choices = DungeonMod.Pool.Where(m => m.Id != exclude && (Risk > 0 || m.Risk > 0) &&
            (this with { Mods = [.. Mods, m.Id] }).Compatible()).ToArray();
        if (choices.Length == 0) return null;
        int roll = new Random(seed).Next(choices.Sum(m => m.Weight));
        var chosen = choices.First(m => (roll -= m.Weight) < 0);
        return this with { Mods = [.. Mods, chosen.Id] };
    }

    public Contract Roll(int seed)
    {
        var plan = this with { Seed = seed, Mods = [] };
        for (int i = 0; i < Endgame.Band(Tier).Capacity - 1; i++)
            plan = plan.Add(unchecked(seed + i * 7919)) ?? plan;
        return plan;
    }

    public CharacterStats Scale(EnemyDefinition unit)
    {
        var s = unit.Stats;
        float resist = Has("ward") ? .16f : 0;
        return s with
        {
            MaxHealth = s.MaxHealth.Value * (1.55f + Tier * .15f),
            Damage = s.Damage.Value * (1.15f + Tier * .045f) * (Has("force") ? 1.15f : 1),
            MoveSpeed = s.MoveSpeed.Value * (Has("rush") ? 1.18f : 1),
            AttackSpeed = s.AttackSpeed.Value * (Has("frenzy") ? 1.25f : 1),
            Armor = Has("armor") ? 28 : 0,
            Fire = resist,
            Cold = resist,
            Lightning = resist,
            Poison = resist
        };
    }

    public int Group(int count) => count + (int)Math.Ceiling(count * (Tier * .0125 + (Has("overrun") ? .25 : 0)));
    public Phase Tune(Phase p) => p with
    {
        Limit = Math.Min(1000, Group(p.Limit)),
        Batch = Group(p.Batch),
        Interval = p.Interval * (Has("assault") ? .8f : 1),
        EliteInterval = p.EliteInterval == 0 ? (Tier >= 10 || Has("elites") ? 30 : 0) :
            Math.Max(6, p.EliteInterval - Tier / 4 - (Has("elites") ? 6 : 0))
    };
}

public sealed partial class Loadout
{
    internal bool Fund(int gold, int iron, Func<bool> persist)
    {
        if (InDungeon || gold < 0 || iron < 0 || Gold < gold || Iron < iron) return false;
        Gold -= gold;
        Iron -= iron;
        if (persist()) return true;
        Gold += gold;
        Iron += iron;
        return false;
    }
}
