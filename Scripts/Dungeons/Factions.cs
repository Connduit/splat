using System.Collections.Generic;
using System.Linq;
using Godot;

public static class Factions
{
    public static DungeonDefinition Bind(DungeonDefinition route)
    {
        var region = route.Region;
        var pool = new Dictionary<EnemyRank, EnemyDefinition>(route.Pool);
        var woods = region == Province.Woods;
        var kiln = region == Province.Depths;
        var basic = pool[EnemyRank.Common];
        pool[EnemyRank.Common] = basic with
        {
            Faction = region,
            Name = Names[region.Index][0],
            Tactic = Native(region,0),
            Speed = basic.Speed * (woods ? 1.15f : kiln ? .84f : 1),
            AttackRange = kiln ? 54 : 38
        };
        pool[EnemyRank.Runner] = Runner(pool[EnemyRank.Runner], region);
        var captain = pool[EnemyRank.Elite];
        pool[EnemyRank.Elite] = captain with
        {
            Name = region.Captain,
            Faction = region,
            AttackRange = 390,
            Preferred = woods ? 185 : 0,
            Boss = new(new(1, 1, 1, 6, 2), new(1, 3, 0, woods ? Pattern.Fan : kiln ? Pattern.Mortar : Pattern.Slam),
                new(.5f, 2, woods ? 2 : 0, kiln ? Pattern.Slam : Pattern.Bolt, woods ? Pattern.Fan : Pattern.Mortar))
        };
        var ruler = Ruler(pool[EnemyRank.Guardian], region);
        if (region.Index >= 3 || route.Type == DungeonType.Expedition)
        {
            bool rival = route.Type == DungeonType.Expedition;
            pool[EnemyRank.Elite] = Champion(pool[EnemyRank.Elite], region, rival, true);
            if (rival) ruler = Champion(ruler,region,true,false);
        }
        if (route.Type == DungeonType.Hunt)
            ruler = ruler with { Boss = ruler.Boss! with { Reward = BossPlan.King.Reward with { LevelBonus = 5, Categories = region.Focus } } };
        pool[EnemyRank.Guardian] = ruler;
        foreach (var rank in System.Enum.GetValues<EnemyRank>()) pool[rank]=region.Scale(pool[rank]);
        return route with
        {
            Pool = pool.AsReadOnly(),
            Encounters = route.Encounters.ToDictionary(pair=>pair.Key,pair=>region.ScaleEncounter(pair.Value)),
            Layout = route.Layout == null ? null : RegionalRooms(route),
            Environment = region.Id,
            Goals = woods && route.Type == DungeonType.Hunt ? [Goal.ClearCombat, Goal.DefeatElite, Goal.ClearFinal] : route.Goals
        };
    }

    public static EnemyDefinition Runner(EnemyDefinition unit, Province? region) => unit with
    {
        Faction = region,
        Name = Names[region?.Index ?? 0][1],
        Tactic = Native(region,1),
        AttackRate = region == Province.Woods ? 1.6f : 1,
        AttackRange = Native(region,1)==Tactic.Charge ? 140 : region == Province.Depths ? 62 : 38
    };

    public static EnemyDefinition Ruler(EnemyDefinition unit, Province region)
    {
        var plan = unit.Boss!;
        if (region == Province.Woods)
            plan = new(plan.Reward, new(1, 3, 2, Pattern.Fan, Pattern.Bolt),
                new(.7f, 2.6f, 2, Pattern.Mortar, Pattern.Fan), new(.35f, 2, 2, Pattern.Fan, Pattern.Mortar, Pattern.Bolt));
        if (region == Province.Depths)
            plan = new(plan.Reward, new(1, 3.5f, 0, Pattern.Mortar, Pattern.Slam),
                new(.6f, 2.8f, 0, Pattern.Slam, Pattern.Fan), new(.25f, 2.3f, 2, Pattern.Mortar, Pattern.Slam));
        if (region.Index >= 3) return Champion(unit,region,false,false);
        return unit with { Name = region.Sovereign, Faction = region, Boss = plan, Preferred = region == Province.Woods ? 190 : 0 };
    }

    internal static EnemyDefinition OtherCaptain(DungeonDefinition route)
    {
        var unit=route.Pool[EnemyRank.Elite];
        return route.Type==DungeonType.Expedition ?
            Bind(route with { Type=DungeonType.Exploration,Layout=null }).Pool[EnemyRank.Elite] :
            Champion(unit,route.Region,true,true);
    }

    internal static EnemyDefinition Banner(EnemyDefinition unit) => unit with {
        Boss=null,Role=Role.Archer,Tactic=Tactic.Rally,Name="War Banner",Preferred=180,AttackRange=350,AttackRate=.33f
    };

    private static EnemyDefinition Champion(EnemyDefinition unit, Province region, bool rival, bool captain)
    {
        int id = region.Index + (rival ? 6 : 0);
        Pattern[] signature = [Pattern.Slam, Pattern.Fan, Pattern.Mortar, Pattern.Wall, Pattern.Ranks,
            Pattern.Orbit, Pattern.Cross, Pattern.Rush, Pattern.Ring, Pattern.Rush, Pattern.Cross, Pattern.Orbit];
        var first = signature[id];
        var second = signature[(id + (captain ? 2 : 4)) % signature.Length];
        var opening = new BossPhase(1,3.4f,0,first,captain ? Pattern.Bolt : second);
        var finish = new BossPhase(captain ? .5f : .32f,2.45f,id%3,second,first,Pattern.Fan);
        return unit with {
            Name = captain ? rival ? region.Lieutenant : region.Captain : rival ? region.Rival : region.Sovereign,
            Faction = region, Preferred = first is Pattern.Orbit or Pattern.Cross or Pattern.Wall ? 175 : 0,
            Boss = new(unit.Boss!.Reward, captain ? [opening,finish] :
                [opening,new(.67f,2.9f,2,second,Pattern.Mortar,first),finish])
        };
    }

    // Each province has a different obstruction spine. Keep the central seal and door axes open.
    private static Generation RegionalRooms(DungeonDefinition route)
    {
        var layout = route.Layout!;
        var list = layout.Templates.ToList();
        int zone = route.Region.Index;
        Vector2I[][] spines = [
            [new(-2,-1),new(2,1)], [new(-2,1),new(2,-1),new(-2,-2)],
            [new(-2,2),new(2,2)], [new(-2,-2),new(-2,-1),new(2,1),new(2,2)],
            [new(-2,-1),new(2,-1),new(-2,1),new(2,1)], [new(-2,2),new(2,-2),new(2,1)]];
        string[] sites = ["Ossuary","Fen","Kiln","Glacier","Rampart","Mirror"];
        void Add(string title, RoomKind kind, int squad, int width, int height, bool trap, params Vector2I[] cover)
        {
            int x = width-1, y = height-1;
            Vector2I[] pads = squad%2==0 ? [new(-x,-y),new(x,y),new(x,-y),new(-x,y)] :
                [new(x,-1),new(x,1),new(-x,-1),new(-x,1)];
            var walls = spines[zone].Concat(cover).Distinct().ToArray();
            list.Add(new(sites[zone]+" • "+title,kind,kind==RoomKind.Combat ? 4 : 6,new(width,height),
                DungeonLayout.Directions,walls,pads,new(0,1),(squad+zone)%6,trap));
        }
        Add("Vigil",RoomKind.Entrance,0,5,4,false,new Vector2I(-1,-2));
        Add("Choke",RoomKind.Combat,1,4,3,false,new Vector2I(1,2),new Vector2I(-1,-2));
        Add("Hunting ground",RoomKind.Combat,2,6,4,false,new Vector2I(3,2));
        Add("Tripwire",RoomKind.Combat,3,5,3,true,new Vector2I(-1,2));
        Add("Crossroads",RoomKind.Combat,4,5,4,false,new Vector2I(1,-2),new Vector2I(-1,2));
        Add("Shrine guard",RoomKind.Combat,5,6,3,false,new Vector2I(-3,1),new Vector2I(3,-1));
        if (route.Difficulty>1 || route.Contract!=null || route.Type==DungeonType.Expedition)
            Add("Killing field",RoomKind.Combat,0,6,4,true,new Vector2I(1,2),new Vector2I(-3,-2));
        Add("Strongbox",RoomKind.Treasure,1,5,3,false,new Vector2I(1,-1));
        Add("Sanctuary",RoomKind.Extraction,0,5,4,false,new Vector2I(1,1));
        Add("Garrison",RoomKind.Elite,3,6,4,false,new Vector2I(-1,-1),new Vector2I(1,1));
        Add("War council",RoomKind.Elite,4,5,4,true,new Vector2I(-1,-2),new Vector2I(1,-2));
        Add("High seat",RoomKind.Final,5,6,4,false,new Vector2I(-3,2),new Vector2I(3,-2));
        return layout with { Templates=list };
    }

    // Pursuit, runner, heavy, archer, artillery, protector, medic, caller, ambusher.
    private static readonly string[][] Names = [
        ["Hollow","Scout","Breaker","Slinger","Hexer","Grave Warden","Bone Singer","Acolyte","Revenant"],
        ["Briar wolf","Adder","Treant","Thornbow","Spore witch","Root Guardian","Rot Shaman","Broodmother","Briar Lynx"],
        ["Stoker","Spark","Anvil","Gunner","Smelter","Forge Construct","Welder","Flame Channeler","Ember Imp"],
        ["Sentinel","Ice Wraith","Glacial Beast","Frost Archer","Snowbinder","Ice Bastion","Rime Priest","Drift Keeper","White Fang"],
        ["Corrupted Knight","Outrider","Executioner","Pikeman","Siege Engineer","Royal Guard","Dark Cleric","Herald","Cutthroat"],
        ["Rift Crawler","Void Stalker","Behemoth","Watcher","Reality Weaver","Veil Shell","Mind Leech","Gate Eye","Phase Hound"]
    ];
    private static readonly Tactic[][] Traits = [
        [0,Tactic.Flank,Tactic.Ward,0,Tactic.Drain,Tactic.Guard,Tactic.Heal,Tactic.Call,Tactic.Revive],
        [Tactic.Flank,Tactic.Drain,Tactic.Root,0,Tactic.Root,Tactic.Guard,Tactic.Heal,Tactic.Call,Tactic.Charge],
        [Tactic.Rage,Tactic.Flank,Tactic.Ring,0,0,Tactic.Guard,Tactic.Heal,Tactic.Call,Tactic.Charge],
        [Tactic.Ward,Tactic.Flank,Tactic.Charge,Tactic.Chill,Tactic.Wall,Tactic.Guard,Tactic.Heal,Tactic.Call,Tactic.Root],
        [Tactic.Guard,Tactic.Charge,Tactic.Rage,Tactic.Ranks,Tactic.Cross,Tactic.Ward,Tactic.Heal,Tactic.Call,Tactic.Flank],
        [Tactic.Drain,Tactic.Charge,Tactic.Orbit,Tactic.Fan,Tactic.Orbit,Tactic.Guard,Tactic.Heal,Tactic.Call,Tactic.Flank]
    ];
    private static Tactic Native(Province? region,int slot) => region==null ? 0 : Traits[region.Index][slot];

    public static EnemyDefinition Unit(EnemyDefinition basis,int slot)
    {
        int zone = basis.Faction?.Index ?? 0;
        var role = slot switch { 3 => Role.Archer, 4 or 6 or 7 => Role.Mage, _ => Role.Heavy };
        var unit = EnemyTactics.Specialist(basis,role) with { Name=Names[zone][slot], Tactic=Native(basis.Faction,slot) };
        return slot switch {
            5 => unit with { AttackRange=110, Preferred=65, Damage=basis.Damage },
            6 or 7 => unit with { AttackRate=.21f, Preferred=205, Damage=basis.Damage },
            8 => unit with { Speed=basis.Speed*1.32f, MaxHealth=basis.MaxHealth*2, AttackRange=unit.Tactic==Tactic.Charge ? 132 : 75 },
            _ when unit.Tactic==Tactic.Charge => unit with { AttackRange=145 },
            _ => unit
        };
    }

    private static readonly int[][] Squads = [[3,2],[5,6],[8,8],[5,7],[2,4],[3,5]];
    public static EnemyDefinition Member(EnemyDefinition basis,int squad,int place) =>
        Unit(basis,Squads[squad%Squads.Length][place]);

    public const int Rolls = 15;
    public static EnemyDefinition Modify(EnemyDefinition elite, int roll, int tier=0)
    {
        elite=elite with { Tactic=0 };
        var result = roll switch
        {
            0 => elite with { Name = "Swift", Speed = elite.Speed * 1.6f },
            1 => elite with { Name = "Bombardier", Role = Role.Mage, AttackRange = 390, Preferred = 210 },
            2 => elite with { Name = "Volley", Role = Role.Archer, AttackRange = 420, Preferred = 240 },
            3 => elite with { Name = "Frenzied", AttackRate = .85f },
            4 => elite with { Name = "Quaking", AttackRange = 120 },
            5 => elite with { Name = "Juggernaut", MaxHealth = elite.MaxHealth * 2, Speed = elite.Speed * .7f },
            6 => elite with { Name="Vampiric",Tactic=Tactic.Drain },
            7 => elite with { Name="Shielded",Tactic=Tactic.Ward },
            8 => elite with { Name="Frostbound",Tactic=Tactic.Chill,AttackRange=175,Role=Role.Archer },
            9 => elite with { Name="Summoner",Tactic=Tactic.Call,AttackRange=315,Role=Role.Mage },
            10 => elite with { Name="Enraging",Tactic=Tactic.Rage },
            11 => elite with { Name="Lancer",Tactic=Tactic.Charge,AttackRange=155 },
            12 => elite with { Name="Mender",Tactic=Tactic.Heal,AttackRange=270,Role=Role.Mage },
            13 => elite with { Name="Bulwark",Tactic=Tactic.Guard,AttackRange=125 },
            _ => elite with { Name="Volatile",Tactic=Tactic.Ring }
        };
        return tier>=5 && roll is 4 or 6 or 10 or 14 ?
            result with { Name="Swift "+result.Name,Speed=result.Speed*1.25f } : result;
    }
}

public enum Tactic { None, Flank, Ward, Drain, Guard, Heal, Call, Revive, Root, Charge, Rage, Ring, Chill, Wall, Ranks, Cross, Orbit, Fan, Rally }
