using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

public sealed record SavedBuild(string Name, string? Primary, string? Secondary, string?[] Skills,
    Dictionary<string, Support> Supports, string? Favored, Dictionary<string, int> Talents,
    Dictionary<string, int> Mastery, Dictionary<GearSlot, Guid> Equipment, Guid? OutfitId=null)
{
    public Dictionary<string,Guid>? Sockets { get; init; }
    public string? MouseSkill { get; init; }
    public static SavedBuild Capture(string name, Profile profile)
    {
        var hero = profile.Hero;
        return new(name.Trim(), hero.PathId, hero.SecondaryId, hero.Skills.ToArray(), new(hero.Supports), hero.Favored,
            new(hero.Ranks), new(hero.Mastery.Ranks), profile.Pack.Capture().Worn.ToDictionary(p => p.Key, p => p.Value.Id)) { Sockets=new(hero.SkillHosts), MouseSkill=hero.MouseSkill };
    }

    public bool Valid() => Name != null && Name.Trim().Length is >= 1 and <= 24 && Skills != null && Skills.Length <= 8 &&
        Supports != null && Talents != null && Mastery != null && Equipment != null &&
        Equipment.Values.Distinct().Count() == Equipment.Count;

    // Work on a detached snapshot. Only the successfully persisted candidate becomes live.
    internal Profile Preview(Profile profile, out int fee)
    {
        if (profile.Running || !profile.Hero.Builds.Contains(this)) throw new InvalidDataException("Select this character's build in Haven.");
        var data = JsonSerializer.Deserialize<ProfileData>(JsonSerializer.Serialize(profile.Capture()))!;
        var h = data.Characters.Single(hero => hero.Id == data.Active);
        if (OutfitId is {} outfit)
            h.Style=h.Outfits.Find(o=>o.Id==outfit)?.Style ?? throw new InvalidDataException("Linked outfit is missing.");
        if (h.PathId != Primary || h.SecondaryId != Secondary)
            throw new InvalidDataException("Choose the saved specializations first. Path resets are handled in the atlas.");
        if (Skills.Length != h.Skills.Length || Talents.Keys.Any(k => !TalentGraph.Nodes.ContainsKey(k)))
            throw new InvalidDataException("Skill bar or talent definitions have changed.");
        int refunded = h.Ranks.Sum(p => Math.Max(0, p.Value - Talents.GetValueOrDefault(p.Key)) * TalentGraph.Nodes[p.Key].Cost)
            + h.Mastery.Ranks.Sum(p => Math.Max(0, p.Value - Mastery.GetValueOrDefault(p.Key)));
        fee = refunded * h.Price;
        if (data.Gold < fee) throw new InvalidDataException($"Need {fee} gold for refunds.");
        int General() => h.Spent(TreeKind.Shared) + h.Spent(TreeKind.Class);
        int budget = h.PassivePoints + General();
        h.Ranks.Clear();
        foreach (var pair in Talents) h.Ranks.Add(pair.Key, pair.Value);
        h.PassivePoints = budget - General();
        h.Mastery.Ranks = new(Mastery);
        Array.Copy(Skills, h.Skills, Skills.Length);
        h.Favored = Favored;
        h.SkillHosts=Sockets==null ? new() : new(Sockets);
        h.MouseSkill=MouseSkill;
        h.Supports.Clear();
        foreach (var pair in Supports) h.Supports.Add(pair.Key, pair.Value);
        if (h.PassivePoints < 0 || !h.ValidRanks() || !h.Mastery.Valid(h.Level))
            throw new InvalidDataException("Talent prerequisites or point budget unavailable.");
        if (Supports.Any(s => !h.CanSupport(s.Key, s.Value))) throw new InvalidDataException("Incompatible skill support.");
        var bag = data.Pack.Bag;
        var stash = data.Stash.Bag;
        var all = data.Pack.Worn.Values.Concat(bag.OfType<ItemData>()).Concat(stash.OfType<ItemData>()).ToDictionary(i => i.Id);
        var worn = new Dictionary<GearSlot, ItemData>();
        foreach (var (slot, id) in Equipment)
        {
            if (!all.Remove(id, out var item)) throw new InvalidDataException($"Missing {slot} item in pack or stash ({id.ToString()[..8]}).");
            worn.Add(slot, item);
        }
        foreach (var slots in new[] { bag, stash })
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] is { } item && !all.Remove(item.Id)) slots[i] = null;
        foreach (var item in all.Values.OrderByDescending(i => i.Starter))
        {
            int free = Array.IndexOf(bag, null);
            if (free >= 0) bag[free] = item;
            else if (!item.Starter && Array.IndexOf(stash, null) is int spare && spare >= 0) stash[spare] = item;
            else throw new InvalidDataException("Make space for displaced gear.");
        }
        var next = Profile.Restore(data with { Pack = data.Pack with { Worn = worn }, Gold = data.Gold - fee });
        var resources = new ResourcePlan(next.Pack);
        foreach (string id in Skills.OfType<string>())
        {
            var skill = SkillCatalog.All.Single(s => s.Id == id);
            var price = resources.Resolve(skill);
            int max = price.Fuel == h.Resource.Name ? h.Resource.Capacity + next.Pack.Bonuses()[GearStat.Mana] :
                resources.Extras.Find(r => r.Name == price.Fuel)?.Capacity ?? 0;
            if (max < price.Amount + price.Reserve || skill.RequiredStack != null && skill.RequiredStack != ChargeRule.For(h)?.Name)
                throw new InvalidDataException($"Missing resource for {skill.Name}.");
        }
        return next;
    }
}

public sealed partial class Hero
{
    public List<SavedBuild> Builds { get; init; } = new();
}
