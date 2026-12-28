using Godot;
using System;
using System.Collections.Generic;

public sealed record LootTable(float Equipment, float Gold, float Iron, int Amount = 1,
    int LevelBonus = 0, ItemCategory Categories = ItemCategory.Equipment, IReadOnlyList<int>? Weights = null);

public readonly record struct Drop(Vector2 Position, Item? Item, int Gold, int Iron, bool Tome = false);

public sealed class WorldLoot(int seed)
{
    public event Action? Collected;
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

    public int Tomes { get; private set; }
    public void Reward(EnemyRank rank, Vector2 position, int level, LootTable? reward = null, Loadout? recipient = null)
    {
        if (rank == EnemyRank.Elite && _random.Next(8) == 0)
            _drops.Add(new(position,null,0,0,true));
        var table = reward ?? Tables[rank];
        var category=table.Categories;
        if (category==ItemCategory.Equipment && rank is EnemyRank.Elite or EnemyRank.Guardian && _random.Next(3)==0)
            category=Region?.Focus ?? (rank==EnemyRank.Elite ? ItemCategory.Accessory : ItemCategory.Weapon);
        if (Challenge is {} plan)
        {
            level+=plan.LevelBonus;
            table=table with { Equipment=Math.Min(1,table.Equipment*(1+plan.Bonus/100f+(plan.Has("hoard") ? .2f : 0))) };
        }
        if (_random.NextSingle() < table.Equipment &&
            _generator.Generate(level + table.LevelBonus, category, weights: table.Weights,challenge:Challenge,major:rank==EnemyRank.Guardian) is { } item)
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
    }

    internal void Clear() => _drops.Clear();

    public bool Place(Item item, Vector2 position)
    {
        if (item.Owner != null || item.Salvaged) return false;
        if (Filter is { Notify:true } filter && filter.Matches(item)) Sound.Play(Cue.Pickup);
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

    public void Sweep(Vector2 position, Loadout gear)
    {
        for (int i = _drops.Count - 1; i >= 0; i--)
        {
            var drop = _drops[i];
            if (drop.Item != null || position.DistanceSquaredTo(drop.Position) > Radius * Radius) continue;
            if (drop.Tome) Tomes++;
            else gear.Collect(drop.Gold, drop.Iron);
            Remove(i);
        }
    }

    public int Nearest(Vector2 position)
    {
        float best = Radius * Radius;
        int index = -1;
        for (int i = 0; i < _drops.Count; i++)
        {
            var drop = _drops[i];
            if (drop.Item == null || !Visible(drop.Item)) continue;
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
        if (index < 0 || !gear.Store(_drops[index].Item!, this)) return false;
        Remove(index);
        return true;
    }
}
