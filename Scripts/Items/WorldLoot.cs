using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

public sealed record LootTable(float Equipment, float Gold, float Iron, int Amount = 1,
    int LevelBonus = 0, ItemCategory Categories = ItemCategory.Equipment, IReadOnlyList<int>? Weights = null);

public readonly record struct Drop(Vector2 Position, Item? Item, int Gold, int Iron, bool Tome = false, int StockTier = 0);

public sealed class WorldLoot(int seed)
{
    internal sealed record PickupRules(bool Gold=true,bool Iron=true,bool Tomes=true,bool Gear=false,
        Quality Minimum=Quality.Common,ItemCategory Kinds=ItemCategory.Equipment,bool Equip=false,
        float Range=1,bool Strict=false);
    internal static PickupRules Options = new();
    private string _notice = "";
    private ulong _until;
    internal string Notice => Time.GetTicksMsec()<_until ? _notice : "";
    public event Action? Collected;
    // Keep seeded equipment, tome and resource rolls independent of orb balance changes.
    private readonly Random _orbRandom = new(seed ^ 0x5A172);
    private static readonly int OrbWeight=Smithing.Orbs.Sum(o=>o.DropWeight);
    private readonly Random _materialRandom=new(seed ^ 0x6CD93);
    private static readonly (int Tier,int Level,int Weight)[] Supplies=[
        (1,1,40),(2,6,24),(Loadout.CatalystTier,6,14),(3,13,13),(4,22,7),(5,33,2)
    ];
    internal static string MaterialPreview(int level) => Loadout.Materials[Supplies.Last(s=>level>=s.Level).Tier];
    internal int RollMaterial(EnemyRank rank,int level)
    {
        int chance=rank switch { EnemyRank.Guardian=>800, EnemyRank.Elite=>200, _=>12 };
        if (_materialRandom.Next(1000)>=chance) return 0;
        int pick=_materialRandom.Next(100);
        foreach (var entry in Supplies)
            if ((pick-=entry.Weight)<0) return level>=entry.Level ? entry.Tier : 0;
        return 0;
    }

    internal ForgeOrb? RollOrb(EnemyRank rank)
    {
        int chance=rank switch { EnemyRank.Guardian=>500, EnemyRank.Elite=>100, _=>5 };
        if (_orbRandom.Next(1000)>=chance) return null;
        int pick=_orbRandom.Next(OrbWeight);
        foreach (var orb in Smithing.Orbs)
            if ((pick-=orb.DropWeight)<0)
            {
                int minimum=orb.Action switch { Method.Add=>6, Method.Remove=>13, Method.Replace=>22, _=>1 };
                return (Region?.Level ?? 1)+(Challenge?.LevelBonus ?? 0)>=minimum ? orb : null;
            }
        throw new InvalidOperationException("Invalid orb weights");
    }

    private readonly Random _random = new(seed);
    private readonly ItemGenerator _generator = new(seed ^ 0x41352);
    private readonly List<Drop> _drops = new();
    public ReadOnlySpan<Drop> Drops => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_drops);
    public float Radius { get; set; } = 96;
    public LootFilter? Filter { get; set; }
    internal Contract? Challenge { get; set; }
    public Province? Region { get; set; }
    public bool Reveal { get; set; }
    public bool Visible(Item item) => Reveal ||
        item.Quality>=Minimum && (Filter==null || Filter.Highlight || Filter.Matches(item));
    public Quality Minimum { get; set; }
    public Dictionary<EnemyRank, LootTable> Tables { get; } = new()
    {
        [EnemyRank.Common] = new(.055f, .35f, .09f),
        [EnemyRank.Runner] = new(.045f, .35f, .09f),
        [EnemyRank.Elite] = new(.55f, 1, .6f, 4, 1, Weights: [100, 350, 350, 150, 45, 5]),
        [EnemyRank.Guardian] = BossPlan.King.Reward
    };

    internal CombatMeter? Meter;
    public int Tomes { get; private set; }
    public void Reward(EnemyRank rank, Vector2 position, int level, LootTable? reward = null, Loadout? recipient = null,string? boss=null)
    {
        if (rank == EnemyRank.Elite && _random.Next(8) == 0)
            _drops.Add(new(position,null,0,0,true));
        var table = reward ?? Tables[rank];
        if (Region!=null) level=Region.Level;
        var category=table.Categories;
        if (category==ItemCategory.Equipment && rank is EnemyRank.Elite or EnemyRank.Guardian && _random.Next(3)==0)
            category=Region?.Focus ?? (rank==EnemyRank.Elite ? ItemCategory.Accessory : ItemCategory.Weapon);
        if (Challenge is {} plan)
        {
            level+=plan.LevelBonus;
            table=table with { Equipment=Math.Min(1,table.Equipment*(1+plan.Bonus/100f+(plan.Has("hoard") ? .2f : 0))) };
        }
        if (_random.NextSingle() < table.Equipment &&
            _generator.Generate(level + (Region==null ? table.LevelBonus : 0), category, weights: table.Weights,challenge:Challenge,major:rank==EnemyRank.Guardian,boss:boss) is { } item)
        {
            if (recipient != null) recipient.Award(item);
            else Place(item, position);
        }
        int gold = _random.NextSingle() < table.Gold ? table.Amount : 0;
        int iron = _random.NextSingle() < table.Iron ? table.Amount : 0;
        if (iron>0 && Challenge?.Has("iron")==true) iron+=2;
        if (iron>0 && Region==Province.Depths && rank is EnemyRank.Guardian or EnemyRank.Elite)
            iron+=2;
        if (recipient != null) recipient.Collect(gold, iron);
        else if (gold + iron > 0) _drops.Add(new(position, null, gold, iron));
        if (Region==null) return;
        void Stock(int tier,Vector2 offset)
        {
            if (tier==0) return;
            if (recipient!=null) recipient.CollectStock(tier,prize:true);
            else _drops.Add(new(position+offset,null,0,0,StockTier:tier));
        }
        Stock(RollOrb(rank)?.Tier ?? 0,new(0,-22));
        Stock(RollMaterial(rank,level),new(0,22));
    }

    internal void Clear() => _drops.Clear();

    public bool Place(Item item, Vector2 position)
    {
        if (item.Owner != null || item.Salvaged) return false;
        if (Visible(item) && Filter is { Notify:true } filter && filter.Matches(item))
            Sound.Play(item.Quality>=Quality.Rare ? Cue.Rare : Cue.Pickup);
        item.Owner = this;
        _drops.Add(new(position, item, 0, 0));
        return true;
    }

    private void Remove(int index)
    {
        Collected?.Invoke();
        _drops[index] = _drops[^1];
        _drops.RemoveAt(_drops.Count - 1);
    }

    private static readonly GearSlot[] Slots = Enum.GetValues<GearSlot>();
    private bool Take(int index, Loadout gear, bool automatic)
    {
        var drop = _drops[index];
        if (drop.Item is {} item)
        {
            int free = gear.Free;
            if (free < 0 || !gear.Store(item,this)) return false;
            if (Meter!=null) Meter.Items++;
            if (Options.Equip)
                foreach (var slot in Slots)
                {
                    if (gear.Worn(slot)!=null || (slot & item.Definition.Slots)==0) continue;
                    if (slot==GearSlot.Main && gear.Worn(GearSlot.Off) is {} off &&
                        !Loadout.Fits(item.Definition.Weapon,off)) continue;
                    if (!gear.Equip(free,slot)) continue;
                    _notice = "Equipped  •  "+item.Name;
                    _until = Time.GetTicksMsec()+1800;
                    break;
                }
        }
        else if (drop.StockTier>0)
        {
            if (!gear.CollectStock(drop.StockTier)) return false;
        }
        else if (drop.Tome) Tomes++;
        else
        {
            int gold = !automatic || Options.Gold ? drop.Gold : 0;
            int iron = !automatic || Options.Iron ? drop.Iron : 0;
            if (gold>0 && !gear.FitsStack(0)) gold=0;
            if (gold>0) gear.Collect(gold,0);
            if (iron>0 && !gear.FitsStack(2)) iron=0;
            if (gold+iron==0) return false;
            if (iron>0) gear.Collect(0,iron);
            if (Meter!=null) { Meter.Gold+=gold; Meter.Iron+=iron; }
            if (gold+iron<drop.Gold+drop.Iron)
            {
                _drops[index]=drop with { Gold=drop.Gold-gold, Iron=drop.Iron-iron };
                Collected?.Invoke();
                return true;
            }
        }
        Remove(index);
        return true;
    }

    public void Sweep(Vector2 position, Loadout gear)
    {
        float range = Radius*Options.Range;
        for (int i = _drops.Count - 1; i >= 0; i--)
        {
            var drop = _drops[i];
            if (position.DistanceSquaredTo(drop.Position)>range*range || drop.Tome && !Options.Tomes) continue;
            if (drop.Item is {} item && (!Options.Gear || gear.Free<0 || item.Quality<Options.Minimum ||
                item.Quality<Minimum || (Options.Kinds & item.Definition.Category)==0 ||
                Filter is {} filter && (!filter.Highlight || Options.Strict) && !filter.Matches(item))) continue;
            Take(i,gear,true);
        }
    }

    public int Nearest(Vector2 position)
    {
        float best = Radius * Radius;
        int index = -1;
        for (int i = 0; i < _drops.Count; i++)
        {
            var drop = _drops[i];
            if (drop.Item != null && !Visible(drop.Item)) continue;
            float distance = position.DistanceSquaredTo(drop.Position);
            if (distance > best) continue;
            best = distance;
            index = i;
        }
        return index;
    }

    public bool Pickup(Vector2 position, Loadout gear)
    {
        int index = Nearest(position);
        return index >= 0 && Take(index,gear,false);
    }
}
