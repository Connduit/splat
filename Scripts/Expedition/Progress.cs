using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Expedition;

public enum Route { Vigil, Vault, Eclipse, Gauntlet }
public enum Gift { Ember, Echo, Haste, Harvest, Ward }

public sealed class Journey(int seed, Route route)
{
    public readonly Guid Id = Guid.NewGuid();
    public readonly int Seed = seed;
    public readonly Route Route = route;
    public readonly int Rooms = route switch { Route.Vigil => 1, Route.Gauntlet => 3, _ => new Random(seed).Next(2, 5) };
    public readonly List<Gear> Gear = [];
    public readonly Dictionary<Currency, int> CurrencyDrops = new();

    internal void RollCurrency(Random rng, Kind kind, Difficulty difficulty, Atlas atlas)
    {
        bool boss = kind == Kind.Warden;
        int bonus = (int)difficulty + (Route == Route.Eclipse ? 1 : 0);
        int orbChance = kind switch { Kind.Warden => 25, Kind.Hexer => 3, _ => 1 };
        orbChance += bonus + atlas.Bonus(Atlas.Tribute, 5) + atlas.Bonus(Atlas.Crown, 15);
        int roll = rng.Next(100);
        Currency drop;
        int amount = 1;
        if (roll < orbChance || (boss && atlas.Has(Atlas.Regicide)))
        {
            drop = rng.Next(100) switch
            {
                < 50 => Currency.Transmutation,
                < 80 => Currency.Alteration,
                < 92 => Currency.Alchemy,
                < 98 => Currency.Chaos,
                _ => Currency.Regal
            };
        }
        else
        {
            int shardChance = (kind == Kind.Hexer ? 16 : 8) + 2 * bonus;
            if (!boss && roll >= orbChance + shardChance) return;
            drop = rng.Next(100) < 90 ? Currency.AlterationShard : Currency.ChaosShard;
            amount = boss ? rng.Next(4, 9) : rng.Next(1, 4);
        }
        CurrencyDrops[drop] = CurrencyDrops.GetValueOrDefault(drop) + amount;
    }

    public int ExperienceBonus;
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
    public const int LevelXP = 30;
    [JsonIgnore] public int Level => LevelAt(XP);
    public static int LevelAt(int xp) => Math.Min(CharacterBuild.MaxLevel, 1 + xp / LevelXP);
    public int WithExperience(int amount) => Math.Min((CharacterBuild.MaxLevel - 1) * LevelXP, XP + amount);
    public Profile OnDeath() => this with { XP = XP - Math.Min(XP % LevelXP, LevelXP / 10) };
    [JsonIgnore] public int Points => Level - 1 - Vitality - Focus;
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
    public int Damage => 12 + Primary / 2;
    [JsonIgnore] public int Health => Stats.MaxHealth + Vitality * 7;

    public Profile Extract(Journey j)
    {
        if (!j.Secured || j.Dead || Receipts.Contains(j.Id)) return this;
        return this with
        {
            Receipts = [.. Receipts, j.Id],
            Gold = Gold + j.Gold,
            XP = WithExperience(j.RewardXP),
            Mastery = Mastery + 1,
            Maps = Maps || j.Route == Route.Vigil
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
