using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Expedition;

public enum Route { Vigil, Vault, Eclipse }
public enum Gift { Ember, Echo, Haste, Harvest, Ward }

public sealed record Relic(Guid Id, GearRoll Roll, bool Unique, Support Socket = Support.None)
{
    public static Relic Make(Random rng, int level, bool unique = false)
    {
        int tier = GearRoll.RollTier(rng, level);
        int power = 6 - tier;
        return new(Guid.NewGuid(), GearRoll.Roll(rng, GearStat.SpellDamage, power, power + 3, tier), unique);
    }

    public override string ToString() =>
        $"{(Unique ? "Twin Sun  •  +100% basic damage" : "Cinder wand")}   T{Roll.Tier}   +{Roll.Value} spell";
}

public sealed class Journey(int seed, Route route)
{
    public readonly Guid Id = Guid.NewGuid();
    public readonly int Seed = seed;
    public readonly Route Route = route;
    public readonly int Rooms = route == Route.Vigil ? 1 : new Random(seed).Next(2, 5);
    public readonly List<Gear> Gear = [];
    public readonly List<Orb> Orbs = [];
    public int ExperienceBonus;
    public readonly List<Relic> Loot = [];
    public readonly Dictionary<Gift, int> Gifts = [];
    private readonly Random _draft = new(seed);
    public int Gold, XP, Choices, Kills, Room;
    public int Level = 1;
    public int Threshold => Level * 24;
    public int ShardXP { get; private set; }
    public int RewardXP => ShardXP + 5 + Kills / 4;
    public int Rank(Gift gift) => Gifts.GetValueOrDefault(gift);
    public bool Evolved => Rank(Gift.Ember) > 0 && Rank(Gift.Echo) > 0;
    public bool Secured { get; private set; }
    public bool Dead { get; private set; }
    public void Die() { if (!Secured) Dead = true; }
    public void Finish() { if (!Dead && Room == Rooms - 1) Secured = true; }

    public void Collect(int amount)
    {
        ShardXP += amount;
        XP += amount;
        while (XP >= Threshold)
        {
            XP -= Threshold;
            Level++;
            Choices++;
        }
    }

    public Gift[] Draft()
    {
        var gifts = Enum.GetValues<Gift>();
        _draft.Shuffle(gifts);
        return gifts[..3];
    }

    public void Choose(Gift gift)
    {
        if (Choices == 0) return;
        Gifts[gift] = Rank(gift) + 1;
        Choices--;
    }
}

public sealed record Profile
{
    public string Name { get; init; } = "Rowan";
    public Archetype? Origin { get; init; }
    public Difficulty Difficulty { get; init; }
    [JsonInclude] internal BuildSave? Loadout { get; init; }
    public string? Vault { get; init; }
    public int Version { get; init; } = 1;
    public int Gold { get; init; }
    public int XP { get; init; }
    public int Mastery { get; init; }
    public int Vitality { get; init; }
    public int Focus { get; init; }
    public bool Maps { get; init; }
    public Guid[] Receipts { get; init; } = [];
    public Relic[] Pack { get; init; } = [];
    public Relic[] Bank { get; init; } = [];
    public Guid? Equipped { get; init; }
    public const int LevelXP = 30;
    [JsonIgnore] public int Level => LevelAt(XP);
    public static int LevelAt(int xp) => Math.Min(CharacterBuild.MaxLevel, 1 + xp / LevelXP);
    public int WithExperience(int amount) => Math.Min((CharacterBuild.MaxLevel - 1) * LevelXP, XP + amount);
    public Profile OnDeath() => this with { XP = XP - Math.Min(XP % LevelXP, LevelXP / 10) };
    [JsonIgnore] public int Points => Level - 1 - Vitality - Focus;
    [JsonIgnore] public Relic? Weapon => Pack.FirstOrDefault(x => x.Id == Equipped);
    [JsonIgnore]
    public Attributes Stats
    {
        get
        {
            var start = Origin is Archetype role ? Attributes.For(role) : new Attributes(10, 10, 10);
            return new(start.Strength + Vitality * 6, start.Dexterity + Mastery, start.Intelligence + Focus * 4);
        }
    }
    private int Primary => Origin switch
    {
        Archetype.Warrior => Stats.Strength,
        Archetype.Ranger => Stats.Dexterity,
        _ => Stats.Intelligence
    };
    [JsonIgnore]
    public int Damage => (12 + Primary / 2 + (Weapon?.Roll.Value ?? 0)) *
        (Weapon?.Socket == Support.SpellPower ? 125 : 100) / 100;
    [JsonIgnore] public int Health => Stats.MaxHealth + Vitality * 7;

    public Profile Extract(Journey j)
    {
        if (!j.Secured || j.Dead || Receipts.Contains(j.Id)) return this;
        return this with
        {
            Receipts = [.. Receipts, j.Id],
            Pack = [.. Pack, .. j.Loot],
            Gold = Gold + j.Gold,
            XP = WithExperience(j.RewardXP),
            Mastery = Mastery + 1,
            Maps = Maps || j.Route == Route.Vigil
        };
    }

    public Profile Move(Guid id, bool deposit)
    {
        var source = deposit ? Pack : Bank;
        var item = source.FirstOrDefault(x => x.Id == id);
        if (item == null) return this;
        var rest = source.Where(x => x.Id != id).ToArray();
        return deposit
            ? this with { Pack = rest, Bank = [.. Bank, item], Equipped = Equipped == id ? null : Equipped }
            : this with { Pack = [.. Pack, item], Bank = rest };
    }

    public Profile Link(Support support)
    {
        if (Weapon is not Relic wand || wand.Socket == support ||
            support is not (Support.None or Support.FasterCasting or Support.SpellPower)) return this;
        int cost = support == Support.None ? 0 : SkillBook.Price(support);
        if (Gold < cost) return this;
        return this with
        {
            Gold = Gold - cost,
            Pack = Pack.Select(item =>
            item.Id == wand.Id ? item with { Socket = support } : item).ToArray()
        };
    }

    public int Shards { get; init; }
    public Profile Forge(Random rng, bool useShards = false)
    {
        if (useShards ? Shards < 3 : Gold < 25) return this;
        return this with
        {
            Gold = Gold - (useShards ? 0 : 25),
            Shards = Shards - (useShards ? 3 : 0),
            Pack = [.. Pack, Relic.Make(rng, Level)]
        };
    }

    public static int Price(Relic item) => item.Unique ? 20 : 9 + item.Roll.Value;
    public Profile Buy(Relic item) => Gold < Price(item) || Pack.Concat(Bank).Any(x => x.Id == item.Id)
        ? this : this with { Gold = Gold - Price(item), Pack = [.. Pack, item] };

    public Profile Salvage(Guid id, bool sell)
    {
        var item = Pack.FirstOrDefault(x => x.Id == id);
        if (item == null || Equipped == id || item.Socket != Support.None) return this;
        return this with
        {
            Pack = Pack.Where(x => x.Id != id).ToArray(),
            Gold = Gold + (sell ? Price(item) / 2 : 0),
            Shards = Shards + (sell ? 0 : item.Unique ? 2 : 1)
        };
    }

    public static Profile Load(string path)
    {
        if (!File.Exists(path)) return new();
        var data = JsonSerializer.Deserialize<Profile>(File.ReadAllText(path));
        return data?.Version == 1 ? data : throw new InvalidDataException("Unknown expedition save");
    }

    public void Save(string path)
    {
        using (var file = File.Create(path + ".tmp"))
        {
            JsonSerializer.Serialize(file, this);
            file.Flush(true);
        }
        File.Move(path + ".tmp", path, true);
    }
}
