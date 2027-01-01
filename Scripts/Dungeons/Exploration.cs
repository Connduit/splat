using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public sealed record SideEvent(string Id,string Name,string Objective,Encounter? Fight,Quality? Prize,string Fragment,string? Region=null,string? Blessing=null)
{
    public static readonly SideEvent[] Pool=[
        new("curse","Cursed coffer","Beat its guards",new(5,2,EnemyRank.Common,4,false),Quality.Epic,
            "The seal on this chest bears the names of those who locked themselves out."),
        new("shrine","Silent shrine","Restore health",null,null,
            "Keep the bronze warm. While it sings, nothing dead may pass into Haven."),
        new("duel","Exile","Defeat a champion",new(1,0,EnemyRank.Elite,0,false),Quality.Rare,
            "The captain cut out my name. Still the bell finds me."),
        new("raid","Incursion","Repel two waves",new(8,6,EnemyRank.Runner,8,false),Quality.Epic,
            "Each time we ring for aid, something answers from below."),
        new("rite","Last rites","Hold the center for 5s",null,Quality.Epic,
            "A bell must rest between names, or the dead will rise together."),
        new("cache","Lost cache","Recover a relic",null,Quality.Rare,
            "Bring the broken seals home. The bell is cracking at the lip."),
        new("ward","Forgotten font","Gain Ember Ward",null,null,"The founder traded a year of life for each brick.",null, "ward"),
        new("lock","Sealed reliquary","Bring the central seal for Epic loot",null,Quality.Epic,"One key for two doors. The second opened inward."),
        new("rift","Borrowed time","Risk 25% HP as Arcane damage for Might",null,null,"Time flows out through the cracks.",Blessing:"power"),
        new("choir","Buried choir","Silence the cantor for Epic loot",new(3,0,EnemyRank.Elite,2,false),Quality.Epic,
            "The Widow taught the dead to sing their own names.","crypt"),
        new("hatch","Thorn nest","Survive two broods for Fleet Feet",new(6,5,EnemyRank.Runner,6,false),null,
            "The Stag laid down its crown. A forest grew from every tine.","woods","move"),
        new("forge","Cold crucible","Break the iron guard for Epic loot",new(4,0,EnemyRank.Common,0,false),Quality.Epic,
            "The Oracle reads the names of future kings in the cooling slag.","depths"),
        new("thaw","Last hearth","Melt the ward for Second Wind",new(2,0,EnemyRank.Common,2,false),null,
            "We burned the banners first. The Maw had eaten all the horses.","ice","regen"),
        new("siege","Deserters","Break the shield line for Stone Skin",new(6,0,EnemyRank.Common,3,false),null,
            "A soldier who turns to face Haven is a traitor to the Crown.","crown","guard"),
        new("twins","False reflection","Defeat mirrored champions for Epic loot",new(2,0,EnemyRank.Elite,0,false),Quality.Epic,
            "My reflection moved first. It was ringing a little bronze bell.","abyss")
    ];
}

public sealed record Ordeal(string Id,string Name,string Objective,Encounter Opening,Encounter Finale)
{
    public static readonly Ordeal[] Pool=[
        new("horde","Horde","Survive the swarms",new(10,7,EnemyRank.Runner,6,false),new(14,9,EnemyRank.Common,8,false)),
        new("anchor","Ritual","Break the summoning anchors",new(4,1,EnemyRank.Common,0,false),new(7,2,EnemyRank.Common,0,false)),
        new("hunt","Guardian","Slay both captains",new(2,1,EnemyRank.Elite,0,false),new(4,1,EnemyRank.Elite,0,false)),
        new("pursuit","Pursuit","Dodge charges and kill the pack",new(4,2,EnemyRank.Runner,1,false),new(6,3,EnemyRank.Runner,2,false)),
        new("linked","Warband","Break the banner and its guards",new(5,1,EnemyRank.Elite,0,false),new(8,2,EnemyRank.Elite,2,false)),
        new("rift","Anomaly","Clear the casters amid faster pulses",new(4,1,EnemyRank.Common,0,false),new(6,2,EnemyRank.Elite,2,false))
    ];
}

public sealed class Exploration
{
    private sealed class Battle(Room room, Encounter encounter)
    {
        public readonly Queue<Vector2> Garrison = new();
        public readonly Room Room = room;
        public readonly Encounter Wave = encounter;
        public readonly HashSet<long> Alive = new();
        public int Pending = encounter.Count;
        public int Spawned;
        public float Delay;
        public bool Reinforced;
        public long Leader;
        public bool Beacons;
    }

    public DungeonDefinition Definition { get; }
    public DungeonLayout Map { get; }
    public readonly HashSet<int> Seen = new();
    public readonly HashSet<int> Cleared = new();
    public readonly HashSet<Goal> Done = new();
    public Room? Current { get; private set; }
    public RewardResult? Result { get; private set; }
    public int FinalLevel { get; private set; }
    public double Elapsed { get; private set; }
    public float Progress { get; private set; }
    public int Pressure { get; private set; }
    public string Notice { get; private set; } = "Explore the passages";
    public int Remaining => _battles.Sum(b => b.Pending + b.Alive.Count);
    public bool Revealed { get; set; }
    public bool Ready => Definition.Goals.All(Done.Contains);
    public bool Available => Definition.Exit.Early && (_override || Done.Contains(
        Definition.Type==DungeonType.Expedition ? Goal.CollectSeal : Goal.ClearCombat));
    public int Caches { get; private set; }
    private bool Ward => Definition.Type==DungeonType.Hunt && (!Done.Contains(Goal.DefeatElite) ||
        !Done.Contains(Definition.Region==Province.Woods ? Goal.ClearCombat : Goal.CollectSeal));
    public SideEvent? Event { get; }
    public bool Resolved { get; private set; }
    public Ordeal? Trial { get; }
    public int Stage { get; private set; }
    public bool Conquered => Stage==3;
    public bool Fighting => Stage is 1 or 2;
    public bool Choosing => Resolved && Side(Current) && Stage==0;
    public Vector2 Altar(int index) => Map.Rooms[^1].Center+
        (Vector2)Map.Rooms[^1].Template.Spawns[index]*DungeonLayout.Tile;
    private int Choice => !Choosing ? -1 : RunPortals.Near(_player.Position,Altar(0)) ? 0 :
        RunPortals.Near(_player.Position,Altar(1)) ? 1 : -1;
    private bool _greed;
    private Guid _regionalPrize;
    private bool MaterialTrial => Definition.Contract?.Tier>=5;
    internal bool BankedReagent(RewardResult result) =>
        _regionalPrize!=Guid.Empty && result.RunId==_run.Id &&
        result.Reason is ExitReason.Completed or ExitReason.Extracted &&
        (result.Extracted.Any(i=>i.Id==_regionalPrize) || result.Protected.Any(i=>i.Id==_regionalPrize));
    private void BeginTrial(int choice)
    {
        _greed=choice==1;
        Stage=1;
        Cleared.Remove(Current!.Index);
        _battles.Add(new(Current,Trial!.Opening){ Delay=1 });
    }

    private EnemyDefinition TrialUnit(int index,EnemyDefinition unit)
    {
        var basis=Definition.Pool[EnemyRank.Common];
        return Trial!.Id switch {
            "anchor" when index<Stage => new("Ritual anchor",0,120,6,400,.3f,Rank:EnemyRank.Elite,
                Role:Role.Mage,Faction:Definition.Region,Tactic:Tactic.Call),
            "hunt" when index==0 => Stage==1 ? Definition.Pool[EnemyRank.Elite] :
                Factions.OtherCaptain(Definition),
            "pursuit" when index%2==0 => unit with { Name="Pursuer",Tactic=Tactic.Charge,AttackRange=160,AttackRate=.5f },
            "linked" when index==0 => Factions.Banner(Definition.Pool[EnemyRank.Elite]),
            "linked" when index==1 => Factions.Unit(basis,6),
            "linked" when index==2 => Factions.Unit(basis,5),
            "rift" when index==1 || index==3 => Factions.Unit(basis,4),
            "horde" when index==0 => Factions.Unit(basis,3),
            _=>unit
        };
    }

    private bool FinishStage(Battle battle)
    {
        if (Stage==1)
        {
            Stage=2;
            _battles.Add(new(battle.Room,Trial!.Finale){ Delay=2 });
            return true;
        }
        Stage=3;
        int level=Definition.Region.Level+(Definition.Contract?.LevelBonus ?? 0);
        var quality=_greed ? Quality.Legendary : Quality.Epic;
        var item=_items.Generate(level,Definition.Region.Focus,quality) ?? _items.Generate(level,quality:quality)!;
        if (_arena.Loot.Place(item,battle.Room.Cache) && !_greed && MaterialTrial) _regionalPrize=item.Id;
        Notify(Trial!.Name+" • collect "+item.Name);
        Sound.Play(Cue.Ward);
        return false;
    }
    private bool _started;
    private float _ritual;
    public bool Side(Room? room) => Event!=null && room==Map.Rooms[^1];
    private bool AtEvent => Side(Current) && !Resolved && Near(RoomKind.Combat) && Cleared.Contains(Current!.Index);

    private void ResolveEvent()
    {
        Resolved=true;
        if (Event!.Prize is {} quality) Treasure(Map.Rooms[^1],quality);
        else if (Event.Blessing==null || !_run.Upgrades.Apply(Upgrade.Pool.First(u=>u.Id==Event.Blessing))) _player.Body.Heal(_player.Body.Maximum);
        Notify(Event.Name+" complete");
        Sound.Play(Cue.Ward);
    }

    private readonly HashSet<int> _stripped=new();
    private bool CanStrip => Definition.Type==DungeonType.Expedition && !Side(Current) && Near(RoomKind.Combat) &&
        Cleared.Contains(Current!.Index) && !_stripped.Contains(Current.Index);
    private readonly List<Battle> _battles = new();
    private readonly Dictionary<int, Battle> _waiting = new();
    private readonly SurvivalRun _run;
    private readonly Player _player;
    private readonly EnemyArena _arena;
    private readonly SessionVault _vault;
    public int Stored => _vault.Count;
    public bool Rotate(int index) => _vault.Rotate(_player.Gear, index);
    private readonly ItemGenerator _items;
    private readonly Random _random;
    private bool _override, _channel;
    private float _notice;

    public Exploration(DungeonLayout map, EnemyArena arena, Player player, SessionVault vault)
    {
        Map = map;
        _arena = arena;
        _player = player;
        _vault = vault;
        _run = arena.Run!;
        Definition = _run.Definition;
        if (map.Rooms[^1].Parent==2)
        {
            var events=SideEvent.Pool.Where(e=>e.Region==null || e.Region==Definition.Region.Id).ToArray();
            Event=events[(int)((uint)_run.Seed%events.Length)];
            Trial=Ordeal.Pool[new Random(_run.Seed ^ (Definition.Region.Index+1)*719).Next(Ordeal.Pool.Length)];
        }
        _items = new(_run.Seed ^ 773);
        _random = new(_run.Seed ^ 344);
        vault.Begin(player.Gear, Definition.Exit.SecureSlots);
        // Pre-place each garrison without activating AI in distant rooms.
        foreach (var room in map.Rooms)
        {
            if (!Definition.Encounters.TryGetValue(room.Template.Kind, out var wave)) continue;
            if (Definition.Contract is {} plan)
            {
                bool extra=room.Template.Kind==RoomKind.Combat && plan.Has("corrupt") && !Side(room);
                wave=wave with { Count=plan.Group(wave.Count)+(extra ? 1 : 0),
                    Reinforcements=wave.Reinforcements+(plan.Has("reserve") ? 3 : 0) };
            }
            var battle = new Battle(room, wave);
            if (room.Template.Kind==RoomKind.Final && Definition.Contract?.Trial!=null)
            {
                battle.Beacons=true;
                battle.Pending=2;
            }
            var anchors = room.Template.Spawns;
            for (int i = 0; i < wave.Count; i++)
            {
                var anchor = anchors[i % anchors.Count];
                var offset = new Vector2(0, (i / anchors.Count - 1) * 30);
                battle.Garrison.Enqueue(room.Center + (Vector2)anchor * DungeonLayout.Tile + offset);
            }
            _waiting.Add(room.Index, battle);
        }
    }

    private void Notify(string text)
    {
        Notice = text;
        _notice = 3;
    }

    private void Complete(Goal goal)
    {
        if (Done.Add(goal)) Notify($"Complete • {goal}");
    }

    public void TrackGuard(long owner, long guard)
    {
        foreach (var battle in _battles)
            if (battle.Alive.Contains(owner)) battle.Alive.Add(guard);
    }

    public void Killed(Enemy enemy)
    {
        foreach (var battle in _battles)
            if (battle.Alive.Remove(enemy.Id) && battle.Leader == enemy.Id && battle.Room.Template.Kind == RoomKind.Elite)
                Complete(Goal.DefeatElite);
    }

    private void Treasure(Room room, Quality quality)
    {
        var item = _items.Generate(Definition.Region.Level + (Definition.Contract?.LevelBonus ?? 0), quality: quality)!;
        _arena.Loot.Place(item, room.Cache);
    }

    private void Discover(Room room)
    {
        if (!Seen.Add(room.Index)) return;
        var kind = room.Template.Kind;
        Notify(room.Template.Tag);
        if (kind == RoomKind.Extraction)
        {
            Complete(Goal.ReachGate);
            if (Event!=null) Notify("Follow the paired lights to a hidden chamber");
        }

        if (_waiting.Remove(room.Index, out var battle)) _battles.Add(battle);
    }

    private bool Advance(Battle battle, float delta)
    {
        var room = battle.Room;
        var wave = battle.Wave;
        if (room.Template.Kind==RoomKind.Final && (Ward || battle.Spawned==0 && Current!=room)) return false;
        if ((battle.Delay -= delta) > 0) return false;
        var spawns = room.Template.Spawns;
        for (int attempts = 0; attempts < 48 && battle.Pending > 0; attempts++)
        {
            var anchor = spawns[_random.Next(spawns.Count)];
            if (!battle.Garrison.TryDequeue(out var p))
                p = room.Center + (Vector2)anchor * DungeonLayout.Tile +
                new Vector2(_random.Next(-42,43), _random.Next(-42,43));
            if (!room.Inside(p) || p.DistanceSquaredTo(_player.Position) < 10000) continue;
            bool leader = battle.Spawned == 0;
            var rank = leader ? wave.Leader : battle.Spawned <= wave.Runners ||
                (battle.Reinforced && Pressure >= 2) ? EnemyRank.Runner : EnemyRank.Common;
            var type = Definition.Pool[rank];
            if (battle.Spawned==1 && room.Template.Kind==RoomKind.Combat && !Side(room) && Definition.Contract?.Has("corrupt")==true)
                type=Factions.Modify(Definition.Pool[EnemyRank.Elite] with { Boss=null,AttackRange=75,Preferred=0 },_random.Next(Factions.Rolls),Definition.Contract?.Tier ?? 0);
            if (rank==EnemyRank.Elite && Side(room))
                type=Factions.Modify(type with { Boss=null,AttackRange=75,Preferred=0 },_random.Next(Factions.Rolls),Definition.Contract?.Tier ?? 0);
            int slot=battle.Spawned-wave.Runners-1;
            int squad=room.Template.Squad>=0 ? room.Template.Squad : (room.Index+Definition.Region.Index+Pressure)%6;
            if (!leader && type.Rank==EnemyRank.Common && slot>=0 && slot<(room.Template.HalfSize.X<5 ? 1 : 2))
                type=Factions.Member(type,squad,slot);
            if (Side(room) && Fighting) type=TrialUnit(battle.Spawned,type);
            else if (Side(room) && _started)
            {
                int special = Event!.Id switch {
                    "forge" => battle.Spawned==0 ? 5 : 2,
                    "thaw" => leader ? 4 : 1,
                    "siege" => battle.Spawned<3 ? 5 : 3,
                    "hatch" when leader => 7,
                    "choir" when battle.Spawned==1 => 7,
                    _ => -1
                };
                if (special>=2) type=Factions.Unit(Definition.Pool[EnemyRank.Common],special);
                if (special==1) type=Definition.Pool[EnemyRank.Runner];
                if (Event.Id=="twins" && battle.Spawned<2) type=Factions.Modify(Definition.Pool[EnemyRank.Elite] with { Boss=null,Preferred=0,AttackRange=75 },battle.Spawned==0 ? 11 : 2);
            }
            if (battle.Beacons)
                type=new(Definition.Contract!.Trial!.Beacon,0,130,6,360,.32f,Role:Role.Mage,Rank:EnemyRank.Elite,Faction:Definition.Region);
            if (Definition.Difficulty != 1) type = type with { Damage = (int)(type.Damage * Definition.Difficulty) };
            if (!_arena.Simulation.TrySpawn(type, p, _player.Position)) continue;
            long id = _arena.Simulation.Active[^1].Id;
            battle.Alive.Add(id);
            if (leader) battle.Leader = id;
            battle.Pending--;
            battle.Spawned++;
        }
        if (battle.Pending > 0) return false;
        if (battle.Beacons)
        {
            if (battle.Alive.Count!=0) return false;
            battle.Beacons=false;
            battle.Spawned=0;
            battle.Pending=wave.Count;
            battle.Delay=1;
            Notify(Definition.Contract!.Trial!.Name+" awakens");
            return false;
        }
        if (!battle.Reinforced)
        {
            battle.Reinforced = true;
            battle.Pending = wave.Reinforcements + (Side(room) && _started && wave.Reinforcements==0 ? 0 : Pressure);
            if (Fighting && Side(room))
                battle.Pending=wave.Reinforcements+(_greed ? 3 : 0);
            battle.Delay = Definition.Region.SpawnDelay(Math.Max(1, 5 - Pressure));
            return false;
        }
        if (battle.Alive.Count != 0) return false;
        if (Side(room) && Fighting && FinishStage(battle)) return true;
        if (room.Template.Kind==RoomKind.Treasure)
        {
            Cleared.Add(room.Index);
            Complete(Goal.CollectSeal);
            Treasure(room,Quality.Rare);
            return true;
        }
        Cleared.Add(room.Index);
        if (Side(room) && _started && !Resolved) ResolveEvent();
        if (room.Template.Kind == RoomKind.Combat) Complete(Goal.ClearCombat);
        if (room.Template.Kind == RoomKind.Final) Complete(Goal.ClearFinal);
        if (wave.Reward) Treasure(room, room.Template.Kind == RoomKind.Final ? Quality.Legendary : Quality.Uncommon);
        return true;
    }

    private bool Near(RoomKind kind) => Current?.Template.Kind == kind &&
        Current.Center.DistanceSquaredTo(_player.Position) <= 76 * 76;

    private bool Sealed => Event?.Id=="lock" && !Done.Contains(Goal.CollectSeal);
    internal bool Extracting => _channel && Result==null && CanExit;
    private bool AtBox => !Map.StrongboxOpened && Near(RoomKind.Treasure);
    internal bool CanInteract => AtBox || Choice>=0 || CanExit || CanStrip || AtEvent && !_started && !Sealed;
    internal bool CanExit => (Near(RoomKind.Extraction) && Available) ||
        (Near(RoomKind.Final) && Definition.Exit.Completion && Ready);

    public string Prompt =>
        Choice==0 ? $"Interact • {Trial!.Name} ×2 • Epic {Definition.Region.Focus}"+
            (MaterialTrial ? $" • Return with prize for {Loadout.Materials[Loadout.CatalystTier]}" : "") :
        Choice==1 ? $"Interact • {Trial!.Name} ×2 • +3 foes/stage, +2 pressure • Legendary {Definition.Region.Focus}" :
        Choosing ? $"Optional • {Trial!.Objective} • Blue: Epic / Gold: Legendary + risk" :
        Fighting && Side(Current) ? $"{Trial!.Name} {Stage}/2 • {Trial.Objective} • {Remaining} left" :
        Current?.Template.Kind==RoomKind.Final && !Ward && _battles.Any(b=>b.Beacons) ?
            $"Destroy both {Definition.Contract!.Trial!.Beacon}s" :
        AtEvent && Sealed ? "Sealed • retrieve the strongbox seal and return" :
        AtEvent && !_started ? $"Interact • {Event!.Name} • {Event.Objective}"+
            (Event.Fight!=null && Event.Prize!=null && Event.Region==null ? $" • {Event.Prize}" : "") :
        Side(Current) && !Resolved && _started ? Event!.Id=="rite" ? $"Hold center • {_ritual:0.0}/5" : Event.Objective :
        Side(Current) && !Resolved && Cleared.Contains(Current!.Index) ? "A glint at the center…" :
        Extracting ? "Stay inside the circle" : CanExit ? "Interact • End run and retain all loot" :
        CanStrip ? "Interact • Raid for Epic loot (+2 pressure)" :
        Near(RoomKind.Extraction) ? Definition.Type switch {
            DungeonType.Expedition=>"Collect the strongbox seal first",
            DungeonType.Hunt=>"No escape until the ruler falls",
            _=>"Clear a combat room first" } :
        Near(RoomKind.Final) && Ward ? "Ward active • finish the hunt objectives" :
        Near(RoomKind.Final) ? "Complete all objectives, then return here" :
        Current?.Template.Kind == RoomKind.Treasure && !Done.Contains(Goal.CollectSeal) ? Map.StrongboxOpened ? "Defeat the strongbox guards" : AtBox ? "Interact • Open strongbox" : "Approach the strongbox" :
        _notice > 0 ? Notice : $"Gate {(Available ? "open" : "locked")}   •   Mapped {Seen.Count}/{Map.Rooms.Count}";

    public void Request()
    {
        if (_run.State!=RunState.Active || Result!=null || _player.Body.Dead) return;
        if (AtBox)
        {
            Map.OpenStrongbox();
            _battles.Add(new(Current!,Definition.Region.ScaleEncounter(new(5,2,EnemyRank.Common,0,false))));
            Notify("Strongbox opened • defeat the guards");
            return;
        }
        if (Choice>=0) { BeginTrial(Choice); return; }
        if (AtEvent && !_started)
        {
            if (Sealed) return;
            if (Event!.Id=="rift" && _player.Body.Health>=4)
                _arena.Combat.Hazard(DamageType.Arcane,_player.Body.Health/4,_player.Position);
            _started=true;
            if (Event!.Fight is {} fight)
            {
                Cleared.Remove(Current!.Index);
                _battles.Add(new(Current,fight));
            }
            else if (Event.Id!="rite") ResolveEvent();
        }
        else if (CanStrip)
        {
            _stripped.Add(Current!.Index);
            Caches++;
            Treasure(Current,Quality.Epic);
            Notify("Cache opened • pressure rising");
        }
        else if (CanExit) _channel=true;
    }

    public void Step(float delta)
    {
        if (_run.State != RunState.Active || Result != null) return;
        if (_player.Body.Dead) { End(ExitReason.Death); return; }
        Elapsed += delta;
        _notice -= delta;
        Current = Map.Rooms.Find(r => r.Inside(_player.Position));
        if (Current != null) Discover(Current);
        if (_started && !Resolved && Event?.Id=="rite")
        {
            _ritual=AtEvent ? _ritual+delta : 0;
            if (_ritual>=5) ResolveEvent();
        }

        var rules = Definition.Pressure;
        Pressure = Math.Min(rules.Cap, (_greed ? 2 : 0) + (Definition.Type==DungeonType.Expedition ? Caches*2 : (int)Elapsed / rules.Seconds) + Seen.Count / rules.Rooms);
        for (int i = _battles.Count - 1; i >= 0; i--)
            if (Advance(_battles[i], delta)) _battles.RemoveAt(i);
        if (!_channel) return;
        if (!CanExit) { _channel = false; Progress = 0; return; }
        Progress += delta;
        if (Progress >= Definition.Exit.Seconds)
            End(Near(RoomKind.Final) ? ExitReason.Completed : ExitReason.Extracted);
    }

    public void ClearEnemies()
    {
        // The clear tool removes debug spawns without orphaning objective enemies.
        var simulation = _arena.Simulation;
        var tracked = _battles.SelectMany(b => b.Alive).ToHashSet();
        for (int i = simulation.Count - 1; i >= 0; i--)
        {
            long id = simulation.Active[i].Id;
            if (!tracked.Contains(id)) simulation.Despawn(id);
        }
    }

    public void DebugGoals() => Done.UnionWith(Definition.Goals);
    public void DebugGate() => _override = true;

    public void Abandon() => End(_player.Body.Dead ? ExitReason.Death : ExitReason.Abandoned);

    private void End(ExitReason reason)
    {
        if (Result != null || _run.State != RunState.Active) return;
        Result = _vault.Finish(_run.Id, _player.Gear, reason);
        FinalLevel = _run.Level;
        _run.Finish(reason is ExitReason.Extracted or ExitReason.Completed);
        _battles.Clear();
        _waiting.Clear();
        _arena.Simulation.Clear();
        _arena.Combat.Clear();
        _arena.Skills.Clear();
        _arena.Skills.RunBonuses = default;
        _arena.Skills.Build = null;
        _arena.Loot.Clear();
        _run.ResetProgress();
    }
}
