using Godot;
using System;
using System.Collections.Generic;

namespace Expedition;

public enum Kind { Shade, Hexer, Warden }
public sealed class Foe(Vector2 point, Kind kind, int health)
{
    public Vector2 Point = point, Next;
    public EnemyAbility? Special;
    public EnemyAbility? Casting;
    public WarningZone[] Warnings = [];
    public float Duration, Recovery;
    public int Phase, Pulses;
    public readonly Kind Kind = kind;
    public readonly int Maximum = health;
    public int HP = health;
    public float Chill;
    public float Cooldown = .4f, Windup, Flash;
    public bool Enraged => Kind == Kind.Warden && HP <= Maximum / 2;
}
public sealed class Missile(Vector2 point, Vector2 direction, int damage)
{
    public Vector2 Point = point;
    public readonly Vector2 Direction = direction;
    public readonly int Damage = damage;
    public HashSet<Foe>? Pierced;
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
    private float _arrival, _manual, _grace;
    public bool Cleared => _incoming == 0 && Enemies.Count == 0;
    public BasicAttack Basic { get; }
    public event Action<Vector2>? Swept;
    private float _manualRate;
    private readonly CharacterBuild? _build;
    private readonly Random _loot;
    private Atlas Plan => _build?.ActiveAtlas ?? Atlas.None;
    public Action<int, IncomingDamage>? ReceiveHit { get; init; }
    public LootFilter? Filter { get; init; }
    public void RefreshStats()
    {
        _manualRate = (Hero.Weapon?.Socket == Support.FasterCasting ? 1.2f : 1) *
            ((Basic == BasicAttack.Bolt ? _build?.CastRate : _build?.AttackRate) ?? SkillBook.BaseRate) / SkillBook.BaseRate;
        Life.Resize(Hero.Health + (_build == null ? 0 : _build.Effects.MaxHealth(_build.Stats) - (_build.ExpeditionStats ?? Attributes.For(_build.Origin)).MaxHealth));
    }

    public int MobLevel { get; }
    public bool Hard => Run.Route == Route.Eclipse;
    public event Action<string>? Cue;
    public Battle(Journey run, Profile hero, ResourcePool? life = null, CharacterBuild? build = null)
    {
        Run = run;
        Hero = hero;
        Basic = BasicAttack.For(hero.Origin ?? build?.Origin ?? Archetype.Mage);
        MobLevel = hero.Level + run.Room;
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

    private static readonly EnemyAbility[] Specialists =
        [EnemyAbility.Mortar, EnemyAbility.Bolt, EnemyAbility.IceRing, EnemyAbility.Miasma, EnemyAbility.MendPack];
    private int _specialist;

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
                var foe = new Foe(p, kind, health);
                if (kind == Kind.Hexer)
                    foe.Special = Specialists[(int)(((uint)Run.Seed + Run.Room + _specialist++) % Specialists.Length)];
                Enemies.Add(foe);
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
        _manual -= dt * _manualRate;
        if (fire && _manual <= 0)
        {
            _manual = (float)Basic.Cooldown / (1.6f + .2f * Run.Rank(Gift.Haste));
            Launch(player, aim);
            Cue?.Invoke("fire");
        }
        AdvanceShots(dt);
        Move(dt, player);
        foreach (var e in Enemies)
        {
            if (Run.Dead) return;
            e.Flash -= dt;
            e.Chill -= dt;
            Attack(e, player, dt);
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

    private bool CanHeal(Foe caster, Foe ally) => caster != ally && ally.HP < ally.Maximum &&
        caster.Point.DistanceSquaredTo(ally.Point) <= 170 * 170 && Map.Visible(caster.Point, ally.Point);

    private void Attack(Foe e, Vector2 player, float dt)
    {
        e.Recovery -= dt;
        if (e.Windup > 0)
        {
            e.Windup -= dt;
            if (e.Windup > 0) return;
            if (e.Casting == EnemyAbility.MendPack)
            {
                foreach (var ally in Enemies)
                    if (CanHeal(e, ally)) ally.HP = Math.Min(ally.Maximum, ally.HP + ally.Maximum / 4);
            }
            else if (Map.Visible(e.Point, player))
            {
                foreach (var zone in e.Warnings)
                {
                    if (!zone.Contains(player - e.Point)) continue;
                    int damage = e.Kind == Kind.Warden ? 25 : e.Casting == EnemyAbility.Miasma ? 5 : 10;
                    Hurt(damage, HollowPacks.DamageType(e.Casting));
                    break;
                }
            }
            if (e.Pulses > 0)
            {
                e.Pulses--;
                e.Duration = e.Windup = .65f;
            }
            else e.Warnings = [];
            return;
        }
        if ((e.Cooldown -= dt) > 0) return;
        var delta = player - e.Point;
        float distance = delta.Length();
        EnemyAbility? attack = null;
        if (e.Recovery <= 0 && e.Kind == Kind.Warden && distance <= 320 && Map.Visible(e.Point, player))
        {
            attack = (e.Phase++ % 3) switch
            {
                0 => EnemyAbility.Pyre,
                1 => EnemyAbility.Surge,
                _ => distance < 142 ? EnemyAbility.Bell : EnemyAbility.Pyre
            };
        }
        else if (e.Recovery <= 0 && e.Special is EnemyAbility special)
        {
            if (special == EnemyAbility.MendPack)
            {
                foreach (var ally in Enemies)
                    if (CanHeal(e, ally)) { attack = special; break; }
            }
            else if (distance <= (special == EnemyAbility.IceRing ? 168 : 320) &&
                (special != EnemyAbility.IceRing || distance >= 62) && Map.Visible(e.Point, player))
                attack = special;
        }
        if (attack == null && (distance > 32 || !Map.Visible(e.Point, player))) return;
        e.Casting = attack;
        e.Warnings = attack.HasValue ? WarningZone.Pattern(attack.Value, delta) :
            [new WarningZone(Vector2.Zero, Vector2.Zero, 37)];
        e.Duration = e.Windup = attack switch
        {
            null => .32f, EnemyAbility.MendPack => 1.4f, EnemyAbility.Bolt => .8f, _ => 1f
        };
        e.Pulses = attack == EnemyAbility.Miasma ? 2 : 0;
        e.Cooldown = e.Enraged ? .3f : .75f;
        if (attack != null) e.Recovery = e.Kind == Kind.Warden ? (e.Enraged ? 1.3f : 2.6f) :
            attack == EnemyAbility.MendPack ? 6 : 4;
    }

    public void Hurt(int amount, IncomingDamage type = IncomingDamage.Physical)
    {
        if (Run.Dead || Run.Secured || _grace > 0) return;
        _grace = .45f;
        int hit = Math.Max(1, amount * (Hard ? 150 : 100) / 100 - 2 * Run.Rank(Gift.Ward));
        hit += (int)Hero.Difficulty * 2 + Plan.Bonus(Atlas.Crucible, 2) + Plan.Bonus(Atlas.Siege, 1);
        if (ReceiveHit != null) ReceiveHit(hit, type);
        else Life.SetCurrent(Life.Current - (_build?.Mitigate(hit, type) ?? hit));
        if (Life.Current == 0) Run.Die();
        Cue?.Invoke("hurt");
    }

    private void Launch(Vector2 p, Vector2 dir)
    {
        int damage = Hero.Damage + Run.Rank(Gift.Ember) * 6 + (_build?.Damage ?? 10) - 10;
        if (Basic == BasicAttack.Sweep)
        {
            int bonus = (_build?.Stats ?? Hero.Stats).MeleePercent;
            int strikes = 1 + (Hero.Weapon?.Unique == true ? 1 : 0) + (Run.Evolved ? 2 : 0);
            damage = damage * strikes * (100 + bonus) / 100;
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                var foe = Enemies[i];
                if (Basic.ContainsPoint(p, p, foe.Point) && Map.Visible(p, foe.Point))
                    Damage(foe, damage);
            }
            Swept?.Invoke(p);
            return;
        }

        void Shoot(Vector2 direction) => Shots.Add(new(p, direction, damage)
        {
            Remaining = Basic.Range,
            Pierced = Basic == BasicAttack.Pierce ? [] : null
        });
        Shoot(dir);
        if (Hero.Weapon?.Unique == true) Shoot(dir.Rotated(.09f));
        if (Run.Evolved)
        {
            Shoot(dir.Rotated(-.2f));
            Shoot(dir.Rotated(.2f));
        }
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
            for (int j = Enemies.Count - 1; j >= 0; j--)
            {
                var e = Enemies[j];
                float d = s.Point.DistanceSquaredTo(e.Point);
                if (d >= best || !Basic.ContainsPoint(s.Point, end, e.Point) ||
                    !Map.Visible(s.Point, e.Point)) continue;
                if (s.Pierced != null)
                {
                    if (s.Pierced.Add(e)) Damage(e, s.Damage);
                    continue;
                }
                best = d;
                hit = e;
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
            Run.Loot.Add(Relic.Make(_rng, MobLevel, boss && _rng.Next(3) == 0));
        if (_build == null) return;
        if (hit.Kind != Kind.Shade) Run.ExperienceBonus += 4 * Plan.Bonus(Atlas.Hunt, 20);
        if (_loot.Next(100) < Plan.Bonus(Atlas.Mint, 15)) Run.Gold++;
        if (boss || _loot.Next(100) < 10 + Plan.Bonus(Atlas.Tribute, 5) + Plan.Bonus(Atlas.Crown, 15))
            Run.Orbs.Add((Orb)_loot.Next(Enum.GetValues<Orb>().Length));
        _build.ChargeFlasks();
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
            if (e.Special is EnemyAbility.Mortar or EnemyAbility.Bolt or EnemyAbility.Miasma or EnemyAbility.IceRing &&
                player.DistanceTo(e.Point) < (e.Special == EnemyAbility.IceRing ? 130 : 235) && Map.Visible(e.Point, player))
                dir = Vector2.Zero;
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
