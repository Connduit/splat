using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;

public sealed record RollData(GearStat Stat, int Tier, int Minimum, int Maximum, int Value);
public sealed record ItemData(Guid Id, string Definition, int Level, Quality Quality, int Base,
    bool Starter, int Upgrade, RollData[] Rolls)
{
    public static ItemData Capture(Item item) => new(item.Id, item.Definition.Id, item.Level, item.Quality,
        item.Base.Value, item.Starter, item.Upgrade, item.Rolls.Select(r =>
            new RollData(r.Definition.Stat, r.Tier, r.Minimum, r.Maximum, r.Value)).ToArray());

    public Item Restore(HashSet<Guid> ids)
    {
        var d = ItemCatalog.Items.SingleOrDefault(i => i.Id == Definition)
            ?? throw new InvalidDataException($"Missing item {Definition}");
        if (Id == Guid.Empty || !ids.Add(Id) || Level < d.RequiredLevel || !Enum.IsDefined(Quality) ||
            Base < 0 || Base > 10000 || Upgrade < 0 || Upgrade > Commerce.Temper.Limit ||
            Rolls.Length != ItemCatalog.Qualities[(int)Quality].Count ||
            (Starter && (Base != 0 || Upgrade != 0 || Quality != Quality.Common ||
                Definition is not ("sword" or "staff" or "bow"))))
            throw new InvalidDataException("Invalid item or duplicate ID");
        var families = new HashSet<string>();
        GearRoll Roll(RollData r)
        {
            var a = ItemCatalog.Affixes.SingleOrDefault(a => a.Stat == r.Stat)
                ?? throw new InvalidDataException($"Missing affix {r.Stat}");
            if (!families.Add(a.Family) || r.Tier is < 1 or > 4 || r.Minimum < 0 ||
                r.Maximum > 10000 || r.Value < r.Minimum || r.Value > r.Maximum ||
                (a.Categories & d.Category) == 0 || a.Level > Level)
                throw new InvalidDataException("Invalid roll");
            return new(a, r.Tier, r.Minimum, r.Maximum, r.Value);
        }
        return new Item(d, Level, Quality, Starter ? default : d.Base with { Value = Base },
            Rolls.Select(Roll).ToArray(), Starter) { Id = Id, Upgrade = Upgrade };
    }
}

public sealed record PackData(ItemData?[] Bag, Dictionary<GearSlot, ItemData> Worn);

public sealed partial class Loadout
{
    internal PackData Capture() => new(_bag.Select(i => i == null ? null : ItemData.Capture(i)).ToArray(),
        _worn.ToDictionary(x => x.Key, x => ItemData.Capture(x.Value)));

    internal static Loadout Restore(PackData data, Hero? hero, HashSet<Guid> ids)
    {
        if (data.Bag.Length is < 2 or > 500 || (hero == null && data.Worn.Count != 0))
            throw new InvalidDataException("Invalid pack");
        var gear = new Loadout(data.Bag.Length, false) { Character = hero, Level = hero?.Level ?? 1 };
        foreach (var (slot, saved) in data.Worn.OrderBy(e => e.Key))
        {
            if (!gear.Add(saved.Restore(ids)) || !gear.Equip(0, slot)) throw new InvalidDataException("Invalid gear");
        }
        for (int i = 0; i < data.Bag.Length; i++)
        {
            if (data.Bag[i] is not { } saved) continue;
            var item = saved.Restore(ids);
            if (hero == null && item.Starter) throw new InvalidDataException("Starter in stash");
            item.Owner = gear;
            gear._bag[i] = item;
        }
        if (hero != null && !gear.Carried().Where(i => i.Starter).Select(i => i.Definition.Id).Order()
                .SequenceEqual(new[] { "bow", "staff", "sword" })) throw new InvalidDataException("Missing starters");
        return gear;
    }
}

public sealed record ProfileData(int Version, Guid Id, Guid Active, Hero[] Characters, PackData Pack,
    PackData Stash, ItemData[] Overflow, [property: JsonRequired] int Gold, [property: JsonRequired] int Iron,
    string[] Unlocks, Guid[]? Committed);

public sealed class Profile
{
    public const int Version = 2;
    public Guid Id { get; private init; } = Guid.NewGuid();
    public Hero Hero { get; private init; }
    public Loadout Pack { get; private set; }
    public Loadout Stash { get; private init; }
    public List<Item> Overflow { get; } = new();
    public HashSet<string> Unlocks { get; } = ["crypt", "vault"];
    private readonly HashSet<Guid> _committed = new();
    private Guid? _active;

    public Profile(string name, int stashSize = 20)
    {
        Hero = new Hero { Name = name.Trim() };
        if (Hero.Name.Length is < 1 or > 24) throw new InvalidDataException("Choose a name of 1 to 24 characters");
        Pack = new() { Character = Hero };
        Pack.Collect(80, 6);
        Stash = new(stashSize, false);
    }

    public void Grant(int xp)
    {
        Hero.Grant(xp);
        Pack.Level = Hero.Level;
    }

    public Loadout Begin(Guid id)
    {
        if (id == Guid.Empty || _active != null || _committed.Contains(id)) throw new InvalidOperationException("Invalid run");
        var copy = Loadout.Restore(Pack.Capture(), Hero, new());
        _active = id;
        return copy;
    }

    public int Commit(RewardResult result, int kills, bool hard)
    {
        if (_active != result.RunId || _committed.Contains(result.RunId) || !Enum.IsDefined(result.Reason) ||
            result.Gold < 0 || result.Iron < 0 || (result.Reason is ExitReason.Death or ExitReason.Abandoned &&
                (result.Extracted.Count != 0 || result.Gold != 0 || result.Iron != 0))) return -1;
        var ids = Pack.Items().Concat(Stash.Items()).Concat(Overflow).Select(i => i.Id).ToHashSet();
        var rewards = result.Extracted.Concat(result.Protected).ToArray();
        if (rewards.Any(i => i.Starter || i.Salvaged || !ids.Add(i.Id))) return -1;
        var copies = rewards.Select(i => ItemData.Capture(i).Restore(new())).ToArray();
        foreach (var item in copies)
        {
            if (Pack.Add(item) || Stash.Add(item)) continue;
            item.Owner = this;
            Overflow.Add(item);
        }
        Pack.Collect(result.Gold, result.Iron);
        int remaining = -Hero.Experience;
        for (int level = Hero.Level; level < Hero.Rules.Cap; level++) remaining += Hero.Rules.Required(level);
        int xp = Math.Min(remaining, Hero.Rules.Reward(result.Reason, kills, hard));
        Grant(xp);
        _committed.Add(result.RunId);
        _active = null;
        return xp;
    }

    public bool Claim()
    {
        if (Overflow.Count == 0 || Pack.Free < 0) return false;
        var item = Overflow[0];
        item.Owner = null;
        if (!Pack.Add(item)) { item.Owner = this; return false; }
        Overflow.RemoveAt(0);
        return true;
    }

    public ProfileData Capture() => new(Version, Id, Hero.Id, [Hero], Pack.Capture(), Stash.Capture(),
        Overflow.Select(ItemData.Capture).ToArray(), Pack.Gold, Pack.Iron, Unlocks.ToArray(), _committed.ToArray());

    public static Profile Restore(ProfileData data)
    {
        if (data.Version == 1) data = data with { Version = Version, Committed = data.Committed ?? [] };
        if (data.Version != Version || data.Id == Guid.Empty || data.Active == Guid.Empty ||
            data.Characters.Length != 1 || data.Gold < 0 || data.Iron < 0 || data.Committed == null)
            throw new InvalidDataException("Unsupported or incomplete profile");
        var h = data.Characters.Single();
        if (h.Id != data.Active || h.Archetype != "Wayfarer" || h.Level < 1 || h.Level > Hero.Rules.Cap ||
            h.Experience < 0 || (h.Level == Hero.Rules.Cap && h.Experience != 0) || h.Experience >= Hero.Rules.Required(h.Level) ||
            h.AttributePoints < 0 || h.PassivePoints < 0 || h.Allocated.Any(p => !Hero.Primary.Contains(p.Key) || p.Value < 0) ||
            h.Learned.Any(id => !Hero.Tree.Any(p => p.Id == id && (p.Requires == null || h.Learned.Contains(p.Requires)))) ||
            h.Unlocked.Any(id => !SkillCatalog.All.Any(s => s.Id == id)) || h.Manual is < 1 or > 4 ||
            h.Skills.Length <= h.Manual || h.Skills.Length > 8 ||
            h.Skills.OfType<string>().Distinct().Count() != h.Skills.OfType<string>().Count())
            throw new InvalidDataException("Invalid character or missing content");
        for (int i = 0; i < h.Skills.Length; i++)
            if (!h.Assign(i, h.Skills[i])) throw new InvalidDataException("Invalid skill");
        var ids = new HashSet<Guid>();
        var profile = new Profile(h.Name)
        {
            Id = data.Id, Hero = h, Pack = Loadout.Restore(data.Pack, h, ids),
            Stash = Loadout.Restore(data.Stash, null, ids)
        };
        profile.Pack.Collect(data.Gold, data.Iron);
        foreach (var saved in data.Overflow)
        {
            var item = saved.Restore(ids);
            if (item.Starter) throw new InvalidDataException("Invalid overflow");
            item.Owner = profile;
            profile.Overflow.Add(item);
        }
        profile.Unlocks.Clear();
        profile.Unlocks.UnionWith(data.Unlocks);
        profile._committed.UnionWith(data.Committed);
        return profile;
    }
}
