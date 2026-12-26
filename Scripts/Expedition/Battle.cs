using Godot;
using System;
using System.Collections.Generic;

namespace Expedition;

public enum Kind { Shade, Hexer, Warden }
public sealed class Foe(Vector2 point, Kind kind, int health)
{
    public Vector2 Point = point, Next, Mark;
    public readonly Kind Kind = kind;
    public readonly int Maximum = health;
    public int HP = health;
    public float Chill;
    public float Cooldown = .4f, Windup, Flash;
    public bool Enraged => Kind == Kind.Warden && HP <= Maximum / 2;
    public float Radius => Kind switch { Kind.Warden => 94, Kind.Hexer => 52, _ => 37 };
}
public sealed class Missile(Vector2 point, Vector2 direction, int damage, bool auto)
{
    public Vector2 Point = point;
    public readonly Vector2 Direction = direction;
    public readonly int Damage = damage;
    public readonly bool Auto = auto;
    public float Remaining = BasicAttack.Bolt.Range;
}

public sealed partial class Battle
{
    public readonly Journey Run;
    public readonly Profile Hero;
    public readonly Chamber Map;
    public readonly List<Foe> Enemies = [];
    public readonly List<Missile> Shots = [];
    public readonly List<Vector2> Drops = [];
    public readonly List<(Vector2 Point, Gear Item, float Delay)> GroundGear = [];
    public bool PackFull => (_build?.UsedSlots ?? 0) + Run.Gear.Count >= CharacterBuild.Capacity;
    public bool Included(Gear item) => Filter?.Includes(item.Quality, Crafting.Base(item.Slot)) ?? true;
    public readonly ResourcePool Life;
    private readonly Random _rng;
    private int _incoming;
    private float _arrival, _manual, _automatic, _grace;
    public bool Cleared => _incoming == 0 && Enemies.Count == 0;
    private float _castRate;
    private readonly CharacterBuild? _build;
    private readonly Random _loot;
    private Atlas Plan => _build?.ActiveAtlas ?? Atlas.None;
    public LootFilter? Filter { get; init; }
    public void RefreshStats()
    {
        _castRate = (Hero.Weapon?.Socket == Support.FasterCasting ? 1.2f : 1) *
            (_build?.CastRate ?? SkillBook.BaseRate) / SkillBook.BaseRate;
        Life.Resize(Hero.Health + (_build == null ? 0 : _build.Effects.MaxHealth(_build.Stats) - (_build.ExpeditionStats ?? Attributes.For(_build.Origin)).MaxHealth));
    }

    public bool Hard => Run.Route == Route.Eclipse;
    public event Action<string>? Cue;
    public Battle(Journey run, Profile hero, ResourcePool? life = null, CharacterBuild? build = null)
    {
        Run = run;
        Hero = hero;
        _build = build;
        _loot = new Random(run.Seed ^ (run.Room + 539));
        Life = life ?? new(hero.Health);
        RefreshStats();
        if (life == null) Life.SetCurrent(Life.Maximum);
        Map = new(run);
        _rng = new(unchecked(run.Seed + 31 * run.Room));
        _incoming = 12 + Plan.Arrivals() + run.Room * 3 + (Hard ? 6 : 0);
        Spawn(Vector2.Zero);
    }

    private void Spawn(Vector2 player)
    {
        _arrival = 3.5f;
        for (int n = 0; n < 6 && _incoming > 0; n++)
        {
            for (int attempt = 0; attempt < 48; attempt++)
            {
                var p = new Vector2((n % 2 == 0 ? 1 : -1) * _rng.Next(340, 700), _rng.Next(-280, 281));
                if (!Map.Clear(p, 100) || !Map.Reachable(p) || player.DistanceTo(p) < 240 ||
                    Enemies.Exists(e => e.Point.DistanceTo(p) < 40)) continue;
                var kind = _incoming == 1 && Run.Room == Run.Rooms - 1 ? Kind.Warden :
                    _incoming % 5 == 0 ? Kind.Hexer : Kind.Shade;
                int health = kind switch { Kind.Warden => 235, Kind.Hexer => 42, _ => 25 };
                if (kind != Kind.Warden && Plan.Has(Atlas.Vanguard) && n < 2)
                {
                    kind = Kind.Hexer;
                    health += Plan.Has(Atlas.Covenant) ? 40 : 20;
                }
                health += Hard ? 12 : 0;
                health = health * (100 + (int)Hero.Difficulty * 20 + Plan.Bonus(Atlas.Ransom, 25)
                    + Plan.Bonus(Atlas.Oath, 35) + (kind == Kind.Warden ? Plan.Bonus(Atlas.Regicide, 50) : 0)) / 100;
                Enemies.Add(new(p, kind, health));
                _incoming--;
                break;
            }
        }
    }

    public void Tick(float dt, Vector2 player, Vector2 aim, bool fire)
    {
        if (Run.Dead || Run.Secured || Run.Choices > 0) return;
        if (_incoming > 0 && (_arrival -= dt) <= 0) Spawn(player);
        _grace -= dt;
        _manual -= dt * _castRate;
        _automatic -= dt * _castRate;
        if (fire && _manual <= 0)
        {
            _manual = (float)BasicAttack.Bolt.Cooldown / (1.6f + .2f * Run.Rank(Gift.Haste));
            Launch(player, aim, false);
            Cue?.Invoke("fire");
        }
        if (_automatic <= 0)
        {
            _automatic = .1f;
            Foe? nearest = null;
            float best = BasicAttack.Bolt.Range * BasicAttack.Bolt.Range;
            foreach (var e in Enemies)
            {
                float d = player.DistanceSquaredTo(e.Point);
                if (d < best && Map.Visible(player, e.Point)) { nearest = e; best = d; }
            }
            if (nearest != null)
            {
                _automatic = 1.3f / (1 + .3f * Run.Rank(Gift.Echo) + .01f * Hero.Stats.Dexterity);
                var dir = player.DirectionTo(nearest.Point);
                Launch(player, dir, true);
                if (Hero.Weapon?.Unique == true) Launch(player, dir.Rotated(.09f), true);
            }
        }
        AdvanceShots(dt);
        Move(dt, player);
        foreach (var e in Enemies)
        {
            if (Run.Dead) return;
            e.Flash -= dt;
            e.Chill -= dt;
            if (e.Windup > 0)
            {
                e.Windup -= dt;
                if (e.Windup <= 0 && player.DistanceTo(e.Mark) <= e.Radius && Map.Visible(e.Point, player))
                    Hurt(e.Kind == Kind.Warden ? 25 : 10);
            }
            else if ((e.Cooldown -= dt) <= 0 && e.Point.DistanceTo(player) < (e.Kind == Kind.Shade ? 30 : 320)
                     && Map.Visible(e.Point, player))
            {
                e.Mark = e.Kind == Kind.Shade ? e.Point : player;
                e.Windup = e.Kind == Kind.Shade ? .32f : .92f;
                e.Cooldown = e.Enraged ? .3f : e.Kind == Kind.Shade ? .75f : 1.6f;
            }
        }
        if (Run.Dead) return;
        for (int i = GroundGear.Count - 1; i >= 0; i--)
        {
            var drop = GroundGear[i];
            if (drop.Delay > 0)
            {
                GroundGear[i] = (drop.Point, drop.Item, drop.Delay - dt);
                continue;
            }
            if (PackFull || player.DistanceTo(drop.Point) > (Plan.Has(Atlas.Reach) ? 108 : 54)) continue;
            if (Filter?.SkipExcluded == true && !Included(drop.Item)) continue;
            Run.Gear.Add(drop.Item);
            GroundGear.RemoveAt(i);
            Cue?.Invoke("pickup");
        }
        for (int i = Drops.Count - 1; i >= 0; i--)
        {
            float d = player.DistanceTo(Drops[i]);
            if (d < 24)
            {
                Drops.RemoveAt(i);
                Run.ExperienceBonus += 4 * (Plan.Bonus(Atlas.Lore, 10) + Plan.Bonus(Atlas.Study, 15) + Plan.Bonus(Atlas.Oath, 40));
                Run.Collect(4 + Run.ExperienceBonus / 100);
                Run.ExperienceBonus %= 100;
                Life.SetCurrent(Life.Current + 2);
                Cue?.Invoke("pickup");
            }
            else if (d < (130 + 70 * Run.Rank(Gift.Harvest)) * (Plan.Has(Atlas.Reach) ? 2 : 1) || Cleared)
                Drops[i] = Drops[i].MoveToward(player, dt * 510);
        }
    }

    public bool EnterGate(Vector2 player)
    {
        if (!Cleared || Run.Dead || Run.Secured || Run.Choices > 0 || player.DistanceTo(Map.Gate) >= 68) return false;
        if (Run.Room + 1 == Run.Rooms) Run.Finish();
        else Run.Room++;
        return true;
    }

    public void Hurt(int amount)
    {
        if (Run.Dead || Run.Secured || _grace > 0) return;
        _grace = .45f;
        int hit = Math.Max(1, amount * (Hard ? 150 : 100) / 100 - 2 * Run.Rank(Gift.Ward));
        hit += (int)Hero.Difficulty * 2 + Plan.Bonus(Atlas.Crucible, 2) + Plan.Bonus(Atlas.Siege, 1);
        Life.SetCurrent(Life.Current - (_build?.Mitigate(hit, IncomingDamage.Physical) ?? hit));
        if (Life.Current == 0) Run.Die();
        Cue?.Invoke("hurt");
    }

    private void Launch(Vector2 p, Vector2 dir, bool auto)
    {
        int damage = Hero.Damage + Run.Rank(Gift.Ember) * 6 + (_build?.Damage ?? 10) - 10;
        Shots.Add(new(p, dir, damage, auto));
        if (!auto && Run.Evolved)
            foreach (float angle in new[] { -.2f, .2f }) Shots.Add(new(p, dir.Rotated(angle), damage, false));
    }

    private void AdvanceShots(float dt)
    {
        for (int i = Shots.Count - 1; i >= 0; i--)
        {
            var s = Shots[i];
            float travel = Math.Min(dt * 760, s.Remaining);
            var end = s.Point + s.Direction * travel;
            Foe? hit = null;
            float best = float.MaxValue;
            foreach (var e in Enemies)
            {
                float d = s.Point.DistanceSquaredTo(e.Point);
                if (d < best && BasicAttack.Bolt.ContainsPoint(s.Point, end, e.Point) &&
                    Map.Visible(s.Point, e.Point))
                {
                    best = d;
                    hit = e;
                }
            }
            s.Remaining -= travel;
            if (hit != null || s.Remaining <= 0 || !Map.Visible(s.Point, end)) Shots.RemoveAt(i);
            s.Point = end;
            if (hit == null) continue;
            Damage(hit, s.Damage);
        }
    }

    private void Damage(Foe hit, int amount)
    {
        if (_build != null) amount = _build.Effects.Hit(amount, hit.Kind == Kind.Warden, hit.Chill > 0, hit.HP * 2 < hit.Maximum);
        hit.HP -= amount;
        hit.Flash = .12f;
        if (hit.HP > 0 || !Enemies.Remove(hit)) return;
        Drops.Add(hit.Point);
        Run.Kills++;
        int gold = (Hard ? 4 : 2) + (int)Hero.Difficulty + Plan.Bonus(Atlas.Toll, 2);
        Run.Gold += Plan.Has(Atlas.Ransom) ? 2 * gold : gold;
        bool boss = hit.Kind == Kind.Warden;
        if (boss || _rng.Next(8) == 0)
            Run.Loot.Add(Relic.Make(_rng, Hero.Level + Run.Room, boss && _rng.Next(3) == 0));
        if (_build == null) return;
        if (hit.Kind != Kind.Shade) Run.ExperienceBonus += 4 * Plan.Bonus(Atlas.Hunt, 20);
        if (_loot.Next(100) < Plan.Bonus(Atlas.Mint, 15)) Run.Gold++;
        if (boss || _loot.Next(100) < 10 + Plan.Bonus(Atlas.Tribute, 5) + Plan.Bonus(Atlas.Crown, 15))
            Run.Orbs.Add((Orb)_loot.Next(Enum.GetValues<Orb>().Length));
        Life.SetCurrent(Life.Current + _build.LifeOnKill);
        var gear = Loot.Roll((int)Hero.Difficulty, _loot, Hero.Level, Plan, boss).Item;
        if (gear != null) GroundGear.Add((hit.Point, gear, .35f));
    }

    public bool UseGrid { get; init; } = true;
    private readonly int[] _heads = new int[84 * 44];
    private int[] _links = [];
    private static int Bucket(Vector2 p) => (22 + Mathf.FloorToInt(p.Y / 32)) * 84 + 42 + Mathf.FloorToInt(p.X / 32);

    private static Vector2 Push(Vector2 diff)
    {
        float d = diff.LengthSquared();
        return d is > 0 and < 784 ? diff.Normalized() * (28 - Mathf.Sqrt(d)) / 12 : Vector2.Zero;
    }

    public void Move(float dt, Vector2 player)
    {
        Map.Guide(player);
        if (UseGrid)
        {
            Array.Fill(_heads, -1);
            if (_links.Length < Enemies.Count) _links = new int[Enemies.Count * 2];
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                int cell = Bucket(Enemies[i].Point);
                _links[i] = _heads[cell];
                _heads[cell] = i;
            }
        }
        foreach (var e in Enemies)
        {
            var dir = player.DistanceTo(e.Point) < 23 ? Vector2.Zero : Map.Direction(e.Point, player);
            var repel = Vector2.Zero;
            if (UseGrid)
            {
                int cell = Bucket(e.Point);
                for (int y = -84; y <= 84; y += 84)
                    for (int x = -1; x <= 1; x++)
                        for (int i = _heads[cell + y + x]; i >= 0; i = _links[i])
                            repel += Push(e.Point - Enemies[i].Point);
            }
            else foreach (var other in Enemies) repel += Push(e.Point - other.Point);
            float speed = (e.Kind == Kind.Warden ? 68 : 93) + Run.Room * 6;
            speed *= (e.Chill > 0 ? .5f : 1) * (Plan.Has(Atlas.Crown) ? 1.15f : 1);
            var next = e.Point + (dir + repel).LimitLength() * dt * speed;
            e.Next = e.Windup <= 0 && Map.Clear(next) ? next : e.Point;
        }
        foreach (var e in Enemies) e.Point = e.Next;
    }
}
