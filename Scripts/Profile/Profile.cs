using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;

public sealed record RollData(GearStat Stat, int Tier, int Minimum, int Maximum, int Value, string? SkillId=null);
public sealed record ItemData(Guid Id, string Definition, int Level, Quality Quality, int Base,
    bool Starter, int Upgrade, RollData[] Rolls, string? Mark = null,
    int Sockets=0, GearStat[]? Runes=null, GearStat? Enchant=null, bool Locked=false, bool Favorite=false, bool PendingRecycle=false, GearStat? LegacyRune=null)
{
    public static ItemData Capture(Item item) => new(item.Id, item.Definition.Id, item.Level, item.Quality,
        item.Base.Value, item.Starter, item.Upgrade, item.Rolls.Select(r =>
            new RollData(r.Definition.Stat, r.Tier, r.Minimum, r.Maximum, r.Value,r.Definition.SkillId)).ToArray(), item.Mark?.Id,item.Sockets,item.Runes.ToArray(),item.Enchant,item.Locked,item.Favorite,item.PendingRecycle,item.LegacyRune);

    public Item Restore(HashSet<Guid> ids, bool migrateSockets=false)
    {
        var d = ItemCatalog.Items.SingleOrDefault(i => i.Id == Definition)
            ?? throw new InvalidDataException($"Missing item {Definition}");
        if (Id == Guid.Empty || !ids.Add(Id) || Level < d.RequiredLevel || !Enum.IsDefined(Quality) ||
            Base < 0 || Base > 10000 || Upgrade < 0 || Upgrade > Commerce.Temper.Limit ||
            Rolls.Length > ItemCatalog.Qualities[(int)Quality].Count ||
            (Starter && (Base != 0 || Upgrade != 0 || Quality != Quality.Common ||
                Definition is not ("sword" or "staff" or "bow" or "dagger"))))
            throw new InvalidDataException("Invalid item or duplicate ID");
        var families = new HashSet<string>();
        GearRoll Roll(RollData r)
        {
            var a = ItemCatalog.Affixes.SingleOrDefault(a => a.Stat == r.Stat && a.SkillId==r.SkillId)
                ?? throw new InvalidDataException($"Missing affix {r.Stat}");
            if (!families.Add(a.Family) || r.Tier is < 1 or > 4 || r.Minimum < 0 ||
                r.Maximum > 10000 || r.Value < r.Minimum || r.Value > r.Maximum ||
                (a.Categories & d.Category) == 0 || (a.Kind & d.Allowed)==0 || a.Level > Level ||
                r.Tier<Smithing.Best(Level,Quality))
                throw new InvalidDataException("Invalid roll");
            return new(a, r.Tier, r.Minimum, r.Maximum, r.Value);
        }
        var mark = Mark == null ? null : Inscription.All.SingleOrDefault(m=>m.Id==Mark && m.BaseId==Definition);
        if (Mark!=null && (mark==null || Starter)) throw new InvalidDataException("Unknown inscription");
        var runes=Runes ?? [];
        // Pre-v18 accessories could carry one rune. Keep its stats without an editable socket.
        bool migrate = migrateSockets && d.Category==ItemCategory.Accessory && Sockets==1;
        if (LegacyRune is {} legacy && (d.Category!=ItemCategory.Accessory || Starter || migrate ||
            !Smithing.Runes.Any(r=>r.Stat==legacy))) throw new InvalidDataException("Invalid legacy rune");
        if (Sockets<0 || (!migrate && Sockets>Smithing.Limit(d)) || runes.Length>Sockets ||
            runes.Distinct().Count()!=runes.Length || runes.Any(s=>!Smithing.Runes.Any(r=>r.Stat==s)) ||
            Enchant!=null && !Smithing.Enchants.Any(e=>e.Stat==Enchant) || Starter && (Sockets>0 || Enchant!=null))
            throw new InvalidDataException("Invalid sockets or enchantment");
        return new Item(d, Level, Quality, Starter ? d.Base : d.Base with { Value = Base },
            Rolls.Select(Roll).ToArray()) { Id = Id, Upgrade = Upgrade, Mark=mark, Sockets=migrate ? 0 : Sockets, Runes=migrate ? [] : runes.ToArray(),
            LegacyRune=migrate && runes.Length>0 ? runes[0] : LegacyRune, Enchant=Enchant, Locked=Locked, Favorite=Favorite, PendingRecycle=PendingRecycle };
    }
}

public sealed record PackData(ItemData?[] Bag, Dictionary<GearSlot, ItemData> Worn, int Dust=0, int[]? Stock=null, string[]? Vendor=null,int[]? StackCells=null, ItemData[]? Secure=null);

public sealed partial class Loadout
{
    internal PackData Capture() => new(_bag.Select(i => i == null ? null : ItemData.Capture(i)).ToArray(),
        _worn.ToDictionary(x => x.Key, x => ItemData.Capture(x.Value)),Dust,_stock.ToArray(),_vendor.ToArray(),StackCells()?.ToArray(), _secure.Select(ItemData.Capture).ToArray());

    internal static Loadout Restore(PackData data, Hero? hero, HashSet<Guid> ids, bool migrateSockets=false)
    {
        if (data.Bag.Length is < 2 or > 500 || (hero == null && data.Worn.Count != 0))
            throw new InvalidDataException("Invalid pack");
        if (data.Dust<0) throw new InvalidDataException("Invalid dust");
        int capacity=hero!=null && data.Bag.Length==20 ? PackCapacity : data.Bag.Length;
        var gear = new Loadout(capacity, false) { Dust=data.Dust, Character = hero, Level = hero?.Level ?? 1 };
        if (data.Secure is { Length: > 0 } secure)
        {
            if (hero == null || secure.Length > gear.SecureCapacity) throw new InvalidDataException("Invalid secure slots");
            foreach (var saved in secure)
            {
                var item = saved.Restore(ids,migrateSockets);
                if (item.Starter || (item.Definition.Category & ItemCategory.Equipment)==0)
                    throw new InvalidDataException("Invalid secure item");
                item.Owner = gear;
                gear._secure.Add(item);
            }
        }
        if (data.Vendor is {} vendor)
        {
            if (vendor.Length!=Commerce.Stock.Length || vendor.Distinct().Count()!=vendor.Length ||
                vendor.Any(id=>!ItemCatalog.Items.Any(d=>d.Id==id && (d.Drops || Commerce.Stock.Contains(id)))))
                throw new InvalidDataException("Invalid merchant stock");
            gear._vendor=vendor.ToArray();
        }
        if (data.Stock is {} stock)
        {
            if (stock.Length is not (6 or 13 or 18) && stock.Length!=Materials.Length || stock.Where((v,i)=>v<0 ||
                v>(stock.Length==Materials.Length ? CurrencyLimit(i+2) : 100000000)).Any())
                throw new InvalidDataException("Invalid crafting stock");
            if (stock.Length is 13 or 18)
            {
                // Legacy slots 6–12 held six regional reagents and Star Ash.
                Array.Copy(stock,gear._stock,6);
                gear._stock[CatalystTier]=stock.Skip(6).Take(7).Sum();
                if (stock.Length==18) Array.Copy(stock,13,gear._stock,FirstOrb,5);
            }
            else stock.CopyTo(gear._stock,0);
        }
        foreach (var (slot, saved) in data.Worn.OrderBy(e => e.Key))
        {
            if (!gear.Add(saved.Restore(ids,migrateSockets)) || !gear.Equip(0, slot)) throw new InvalidDataException("Invalid gear");
        }
        for (int i = 0; i < data.Bag.Length; i++)
        {
            if (data.Bag[i] is not { } saved) continue;
            var item = saved.Restore(ids,migrateSockets);
            if (hero == null && item.Starter) throw new InvalidDataException("Starter in stash");
            item.Owner = gear;
            gear._bag[i] = item;
        }
        if (hero!=null && data.StackCells?.Length==data.Bag.Length)
        {
            gear._stacks=new int[capacity];
            data.StackCells.CopyTo(gear._stacks,0);
            if (data.Stock?.Length is 13 or 18)
                for (int i=0;i<gear._stacks.Length;i++)
                {
                    int id=gear._stacks[i]; // One-based, with gold and dust first.
                    if (id>=9) gear._stacks[i]=id<=15 ? 9 : id-6;
                }
        }
        return gear;
    }
}

public sealed record ProfileData(int Version, Guid Id, Guid Active, Hero[] Characters, PackData Pack,
    PackData Stash, ItemData[] Overflow, [property: JsonRequired] int Gold, [property: JsonRequired] int Iron,
    string[] Unlocks, Guid[]? Committed, Dictionary<Guid, StoredPack>? Others = null, WorldRecord? World=null, Dictionary<string,int>? Discoveries=null,
    List<VaultTab>? Tabs=null, Chronicle? History=null, int StashGold=0);

public sealed record StoredPack(PackData Pack, int Gold, int Iron);

public sealed partial class Profile
{
    public const int Version = 20;
    public WorldRecord World { get; private set; } = new();
    public Guid Id { get; private init; } = Guid.NewGuid();
    private Loadout? _selected;
    public bool HasCharacters => _selected != null;
    public Hero Hero => Pack.Character!;
    public Loadout Pack => _selected ?? throw new InvalidOperationException("No active character");
    public Loadout Stash { get; private init; }
    public List<Item> Overflow { get; } = new();
    public HashSet<string> Unlocks { get; } = ["crypt", "vault"];
    private readonly HashSet<Guid> _committed = new();
    private Guid? _active;

    internal bool Running=>_active!=null;
    public const int Limit = 8;
    private readonly Dictionary<Guid, Loadout> _packs = new();
    public IEnumerable<Hero> Characters => _packs.Values.Select(p => p.Character!);

    private Profile(Loadout stash) { Stash = stash; PrepareTabs(null); }

    public Profile(string name, int stashSize = 80, Calling? calling = null) : this(new Loadout(stashSize,false))
    {
        _selected = Start(name, calling);
        _packs.Add(Hero.Id, Pack);
    }

    private Loadout Start(string name, Calling? calling)
    {
        name = name.Trim();
        if (name.Length is < 1 or > 24) throw new InvalidDataException("Choose a name of 1 to 24 characters");
        var hero = new Hero { UsesSkillProgression=true, Name = name, ClassId = calling?.Id ?? "mage", Legacy = calling == null,
            Archetype = calling?.Name ?? "Wayfarer" };
        var pack = new Loadout(starters: calling == null) { Character = hero };
        if (calling == null) pack = Loadout.Restore(pack.Capture(), hero, new());
        pack.ForgeProfile=this;
        if (calling == null) { pack.SocketDefaults(); return pack; }
        hero.Unlocked.Clear();
        hero.EquipClassPair();
        void Equip(string id, GearSlot slot)
        {
            int free = pack.Free;
            if (!pack.Add(ItemGenerator.Fixed(ItemCatalog.Items.Single(d => d.Id == id))) || !pack.Equip(free, slot))
                throw new InvalidDataException("Invalid starting equipment");
        }
        Equip(calling.WeaponId, GearSlot.Main);
        if (calling.Offhand != null) Equip(calling.Offhand, GearSlot.Off);
        pack.SocketDefaults();
        return pack;
    }

    public bool Create(string name, Calling calling)
    {
        if (_active != null || _packs.Count >= Limit || name.Trim().Length is < 1 or > 24 ||
            !Calling.All.Contains(calling)) return false;
        var pack = Start(name, calling);
        _packs.Add(pack.Character!.Id, pack);
        return Select(pack.Character.Id);
    }

    public bool Select(Guid id)
    {
        if (_active != null || !_packs.TryGetValue(id, out var pack)) return false;
        _selected = pack;
        return true;
    }

    public bool Delete(Guid id)
    {
        if (_active != null || !_packs.Remove(id,out var removed)) return false;
        History.Retired.Merge(removed.Character!.Records);
        if (_selected == removed) _selected = _packs.Values.FirstOrDefault();
        return true;
    }

    public void Grant(int xp)
    {
        Hero.Grant(xp);
        World.Unlock(Hero.Level);
        Pack.Level = Hero.Level;
    }

    public Loadout Begin(Guid id)
    {
        if (!HasCharacters || id == Guid.Empty || _active != null || _committed.Contains(id)) throw new InvalidOperationException("Invalid run");
        var copy = Loadout.Restore(Pack.Capture(), Hero, new());
        _active = id;
        return copy;
    }

    internal int PermanentXp(ExitReason reason, SurvivalRun? run, bool hard, bool trial)
    {
        int remaining = -Hero.Experience;
        for (int level = Hero.Level; level < Hero.Rules.Cap; level++) remaining += Hero.Rules.Required(level);
        int percent=run?.Definition.Region.ExperiencePercent(Hero.Level,run.CurrentPlan?.LevelBonus ?? 0) ?? 100;
        int floors=run?.Definition.Type==DungeonType.Delve ? run.FloorsCleared : 0;
        int earned=Hero.Rules.Earned(Hero.Level,reason,run?.TotalExperience ?? 0,hard,trial,floors);
        return (int)Math.Min(remaining,(long)earned*percent/100);
    }

    public int Commit(RewardResult result, int kills, bool hard, SurvivalRun? run=null, Exploration? trip=null)
    {
        if (run!=null && run.Id!=result.RunId) return -1;
        if (_active != result.RunId || _committed.Contains(result.RunId) || !Enum.IsDefined(result.Reason) ||
            result.Gold < 0 || result.Iron < 0 || (result.Reason is ExitReason.Death or ExitReason.Abandoned &&
                (result.Extracted.Count != 0 || result.Gold != 0 || result.Iron != 0))) return -1;
        if (result.StockFinds.Any(entry=>entry.Key<1 || entry.Key>=Loadout.Materials.Length || entry.Value<=0 ||
            entry.Value>Loadout.CurrencyLimit(entry.Key+2)-Pack.Stock(entry.Key))) return -1;
        var ids = _packs.Values.SelectMany(p => p.Items()).Concat(Stash.Items()).Concat(Overflow).Select(i => i.Id).ToHashSet();
        var rewards = result.Extracted.Concat(result.Protected).ToArray();
        if (rewards.Any(i => i.Starter || i.Salvaged || !ids.Add(i.Id))) return -1;
        var copies = rewards.Select(i => ItemData.Capture(i).Restore(new())).ToArray();
        if (result.SecureIds is {} slots && (slots.Length > Pack.SecureCapacity ||
            slots.Distinct().Count()!=slots.Length || slots.Any(id => !Pack.Secure.Concat(result.Protected).Any(i=>i.Id==id)))) return -1;
        copies=Pack.RestoreSecure(result.SecureIds,copies);
        copies=Pack.RestoreEquipment(result,copies);
        // Starter items cannot be sent to the shared stash or overflow.
        foreach (var starter in copies.Where(i=>i.Starter))
            if (!Pack.Add(starter)) throw new InvalidOperationException("Missing starter inventory space");
        // Reserve extracted stacks before routing other equipment through the overflow path.
        Pack.Collect(result.Gold, result.Iron);
        if (result.Retained)
            foreach (var (tier,count) in result.StockFinds) Pack.RetainStock(tier,count);
        BankExcess(Pack);
        foreach (var item in copies.Where(i=>!i.Starter))
        {
            if (item.Id == result.MerchantPrize)
            {
                item.Owner = this;
                Overflow.Add(item);
                continue;
            }
            if (Pack.Add(item))
            {
                item.PendingRecycle=Hero.Filter.Junk(item) && result.Extracted.Any(r=>r.Id==item.Id);
                continue;
            }
            if (Stash.Free>=0)
            {
                int free=Stash.Free, target=Destination(item,0);
                if (Stash.Add(item)) { Stash.Move(free,target); continue; }
            }
            item.Owner = this;
            Overflow.Add(item);
        }
        int xp=PermanentXp(result.Reason,run,hard,trip?.Conquered==true);
        bool atCap=Hero.Level==Hero.Rules.Cap;
        Grant(xp);
        if (run!=null)
        {
            if (trip?.BankedReagent(result)==true)
            {
                Pack.RecoverReagent();
                BankExcess(Pack);
            }
            World.Record(run,trip,result.Reason);
            if (result.Retained)
            {
                string route=run.Definition.Region.Id+"/"+run.Definition.Type;
                Hero.Clears.Add(route);
                if (run.Definition.Contract is { Risk:>=Journey.HighRisk }) Hero.Clears.Add(route+"/high-risk");
            }
            World.Unlock(Hero.Level);
            Hero.Journey.Record(run,result.Reason,trip?.Conquered==true);
            if (run.CurrentPlan is {} contract && result.Reason is ExitReason.Completed or ExitReason.Extracted)
            {
                int value=20+contract.Tier*2+contract.Risk+Math.Min(20,run.FloorsCleared*2)+
                    (contract.Trial!=null ? 40 : 0)+(trip?.Resolved==true ? 10 : 0)+
                    (trip?.Conquered==true ? 20 : 0)+World.Mastered(run.Definition.Region);
                if (atCap) Hero.Mastery.Experience=Math.Min(Mastery.Max*Mastery.Step,Hero.Mastery.Experience+value);
                World.Renown=Math.Min(900,World.Renown+value);
            }
        }
        Settle(result,run,hard,kills);
        _committed.Add(result.RunId);
        RecordEquipment();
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

    // One bit per observed rarity. Run copies never enter this scan.
    internal Dictionary<string,int> Discoveries { get; } = new();
    internal void RecordEquipment()
    {
        foreach (var item in OwnedItems())
        {
            void Learn(string key) => Discoveries[key]=Discoveries.GetValueOrDefault(key) | (1<<(int)item.Quality);
            Learn("base/"+item.Definition.Id);
            if (item.Mark!=null) Learn("mark/"+item.Mark.Id);
            foreach (var rune in item.Runes) Learn("rune/"+rune);
            if (item.Word is {} word) Learn("word/"+word.Id);
        }
    }

    public ProfileData Capture()
    {
        RecordEquipment();
        Recognize();
        return new(Version, Id, _selected?.Character?.Id ?? Guid.Empty,
        Characters.ToArray(), _selected?.Capture() ?? new PackData([],new()), Stash.Capture(),
        Overflow.Select(ItemData.Capture).ToArray(), _selected?.Gold ?? 0, _selected?.Iron ?? 0, Unlocks.ToArray(), _committed.ToArray(),
        _packs.Where(pair => pair.Key != Hero.Id).ToDictionary(pair => pair.Key,
            pair => new StoredPack(pair.Value.Capture(), pair.Value.Gold, pair.Value.Iron)),World,new(Discoveries),Tabs,History,Stash.Gold);
    }

    public static Profile Restore(ProfileData data)
    {
        if (data.Version is 1 or 2)
        {
            var old = data.Characters.Single();
            if (old.Archetype != "Wayfarer") throw new InvalidDataException("Unknown legacy class");
            old.ClassId = "mage";
            old.Legacy = true;
            data = data with { Version = 3, Committed = data.Committed ?? [], Others = new() };
        }
        if (data.Version == 3)
        {
            foreach (var hero in data.Characters) hero.MigrateTalents();
            data = data with { Version = 4 };
        }
        if (data.Version == 4)
        {
            // Primary and charge rules are derived from ClassId. No balances were serialized.
            data = data with { Version = 5 };
        }
        bool migratePair = data.Version == 5;
        bool empty = data.Characters.Length == 0;
        if (empty && (data.Version < 7 || data.Pack.Bag.Length != 0 || data.Pack.Worn.Count != 0 ||
            data.Gold != 0 || data.Iron != 0)) throw new InvalidDataException("Invalid empty roster");
        if (data.Version is < 5 or > Version || data.Id == Guid.Empty || (data.Active == Guid.Empty) != empty ||
            data.Characters.Length > Limit || data.Gold < 0 || data.Iron < 0 || data.Committed == null ||
            data.Others == null || data.Others.Count != Math.Max(0,data.Characters.Length - 1))
            throw new InvalidDataException("Unsupported or incomplete profile");
        var ids = new HashSet<Guid>();
        bool migrateSockets=data.Version<18;
        var vault=data.Stash;
        if (data.Version<15 && vault.Bag.Length==20)
            vault=vault with { Bag=[..vault.Bag,..new ItemData?[60]] };
        var profile = new Profile(Loadout.Restore(vault,null,ids,migrateSockets)) { Id = data.Id, History=data.History ?? new() };
        if (data.StashGold is < 0 or > 100000000) throw new InvalidDataException("Invalid stash gold");
        profile.Stash.Collect(data.StashGold,0);
        profile.PrepareTabs(data.Tabs);
        profile.History.Validate();
        // Preserve gem levels and fractional progress from earlier XP curves.
        int xpScale=data.Version switch { <16 => 50, 16 => 5, _ => 1 };
        foreach (var hero in data.Characters)
        {
            if (hero.DisabledAutos==null || hero.SkillXp==null || hero.SkillHosts==null || hero.Clears==null ||
                hero.SkillXp.Any(p=>!hero.Unlocked.Contains(p.Key) || p.Value<0 || p.Value>Hero.XpFor(Hero.SkillCap)/xpScale))
                throw new InvalidDataException("Invalid skill progress");
            if (xpScale!=1)
                foreach (var id in hero.SkillXp.Keys.ToArray()) hero.SkillXp[id]*=xpScale;
            if (!hero.UsesSkillProgression)
            {
                foreach (string id in hero.Unlocked)
                    hero.ExtraMastery[id]=Math.Min(10000,hero.ExtraMastery.GetValueOrDefault(id)+hero.Level/10);
                hero.UsesSkillProgression=true;
            }
            if (data.Version<20) hero.SplitTalentPools();
            Validate(hero);
            hero.ValidateStyle();
            if (migratePair) hero.MigrateClassPair();
            hero.LearnByLevel();
            var saved = hero.Id == data.Active ? new StoredPack(data.Pack, data.Gold, data.Iron) : data.Others[hero.Id];
            if (saved.Gold < 0 || saved.Iron < 0) throw new InvalidDataException("Invalid balance");
            var gear = Loadout.Restore(saved.Pack, hero, ids,migrateSockets);
            gear.ForgeProfile=profile;
            gear.SocketDefaults();
            gear.Collect(saved.Gold, saved.Iron);
            profile.BankExcess(gear);
            profile._packs.Add(hero.Id, gear);
        }
        if (!empty && !profile.Select(data.Active)) throw new InvalidDataException("Missing active character");
        foreach (var saved in data.Overflow)
        {
            var item = saved.Restore(ids,migrateSockets);
            if (item.Starter) throw new InvalidDataException("Invalid overflow");
            item.Owner = profile;
            profile.Overflow.Add(item);
        }
        if (data.Discoveries!=null)
            foreach (var (key,mask) in data.Discoveries)
            {
                if (key.Length>128 || mask is <=0 or >63) throw new InvalidDataException("Invalid discovery");
                profile.Discoveries[key]=mask;
            }
        profile.RecordEquipment();
        profile.World=data.World ?? new();
        if (profile.World.Renown is <0 or >900 || profile.World.Regions==null || profile.World.Bosses==null || profile.World.BestKills==null || profile.World.Depth<0 || profile.World.Bosses.Any(x=>x.Value<0) ||
            profile.World.BestKills.Any(x=>x.Value<0) || profile.World.Victories==null ||
            profile.World.Fragments==null || profile.World.Objectives==null)
            throw new InvalidDataException("Invalid world records");
        foreach (var savedHero in data.Characters)
        {
            profile.World.Unlock(savedHero.Level);
            foreach (var style in savedHero.Outfits.Select(o=>o.Style).Append(savedHero.Style))
                foreach (var (slot,id) in style.Looks)
                {
                    if (id=="hidden" && slot is not (GearSlot.Main or GearSlot.Off)) continue;
                    if (!profile.Discoveries.ContainsKey("base/"+id) ||
                        !ItemCatalog.Items.Any(d=>d.Id==id && d.Slots.HasFlag(slot)))
                        throw new InvalidDataException("Undiscovered or invalid appearance");
                }
        }
        profile.Unlocks.Clear();
        profile.Unlocks.UnionWith(data.Unlocks);
        profile._committed.UnionWith(data.Committed);
        return profile;
    }

    private static void Validate(Hero h)
    {
        if (h.Builds==null || h.Builds.Count>5 || h.Builds.Any(b=>b==null || !b.Valid()) || h.Mastery==null || !h.Mastery.Valid(h.Level) || h.Journey==null || !h.Journey.Valid() || h.Supports==null || !h.Supports.ValidFor(h) || h.Filters.Count is <1 or >12 || (uint)h.FilterIndex>=h.Filters.Count || h.Filters.Any(f=>!f.Valid()) ||
            h.Id == Guid.Empty || h.Name.Trim().Length is < 1 or > 24 || !h.ValidPaths() ||
            h.Archetype != (h.Legacy ? "Wayfarer" : h.Class.Name) || h.Level < 1 || h.Level > Hero.Rules.Cap ||
            h.Experience < 0 || (h.Level == Hero.Rules.Cap && h.Experience != 0) || h.Experience >= Hero.Rules.Required(h.Level) ||
            h.AttributePoints < 0 || h.PassivePoints < 0 || h.Allocated.Any(p => !Hero.Primary.Contains(p.Key) || p.Value < 0) ||
            h.Learned.Count != 0 || h.Talents.Count != 0 ||
            (h.Favored != null && !h.Unlocked.Contains(h.Favored)) || h.Unlocked.Any(id => !SkillCatalog.All.Any(s => s.Id == id)) || h.Manual is < 1 or > 4 ||
            h.Skills.Length <= h.Manual || h.Skills.Length > 8 ||
            h.Skills.OfType<string>().Distinct().Count() != h.Skills.OfType<string>().Count())
            throw new InvalidDataException("Invalid character or missing content");
        for (int i = 0; i < h.Skills.Length; i++)
            if (!h.Assign(i, h.Skills[i])) throw new InvalidDataException("Invalid skill");
    }
}
