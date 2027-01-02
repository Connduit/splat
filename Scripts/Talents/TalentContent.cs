using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using static GearStat;
using static Power;

public enum Power
{
    MagicPool, FuryPool, EnergyPool, Infuse, ChargeCap, Persistence, ChargeRate, Finisher, Block, Evade, Pickup, Thrift, Penetration, Melee, Ward, KillHeal, KillGain, StrikeGain, ContactGain, ContactTime, HurtGain, Guard, Leech,
    Pierce, Flight, Reach, Spell, Afflicted, Finish, Open, Low, Frenzy, Combo, Echo,
    Sustain, Return, NoDecay, ArmorWard, Pet, Pack, Trap, Snare, Reserve, Grave,
    Duration, StatusTime, Radius, PowerUp, Recast, Shots, Chains, Blades, Velocity,
    Ignite, Inferno, Chill, Healing, Blessing, Pulse, Refund, ChainRange, BurnPower, CapacityBonus, ForceBonus,
    MuscleMagic, PrecisionCast, BloodWard, GreatBlow, ElementCycle, Nightfall, SoulGuard,
    ReleaseWard, ReleaseHaste, ReleaseHeal, ReleaseVolley, ReleaseReach, ReleaseCurse, Pattern
}

public readonly record struct Perk(Power Type, int Amount, string Label)
{
    public string Describe(int rank) => Label.Replace("#",(Amount*rank).ToString());
}

public static partial class TalentGraph
{
    private sealed record Gift(string Name, int Icon, Bonus[] Stats, Perk[] Effects);
    private static Dictionary<string,Gift> Gifts()
    {
        var table = new Dictionary<string,Gift>();
        void Stat(string name, GearStat stat, int value, int icon) =>
            table.Add(name,new(name,icon,[new(stat,value)],[]));
        void Effect(string name, Power power, int value, string label, int icon) =>
            table.Add(name,new(name,icon,[],[new(power,value,label)]));
        Stat("Close",MeleeDamage,6,24); Stat("Missile",ProjectileDamage,6,1);
        Stat("ChaosArt",ChaosDamage,7,13); Stat("Radiance",HolyDamage,7,4);
        Stat("DecayPower",AilmentDamage,8,13); Stat("Minions",SummonDamage,7,30);
        Stat("Jumping",GearStat.Chains,1,11); Stat("Salvo",GearStat.Shots,1,42);
        Stat("Edge",PhysicalDamage,6,0); Stat("Spark",ElementalDamage,6,2);
        Stat("Tempo",AttackSpeed,4,3); Stat("Precision",CritChance,2,1);
        Stat("Ruin",CritMultiplier,12,3); Stat("Heart",Health,20,15);
        Stat("Steel",Armor,12,5); Stat("Stride",Speed,4,7);
        Stat("Focus",Mana,8,20); Stat("Flow",ManaRegen,1,12);
        Stat("Haste",Cooldown,3,11); Stat("Reach",GearStat.Area,6,14);
        Stat("Impact",AreaDamage,7,10); Stat("Seal",Resistance,4,4);
        Stat("Force",Strength,4,0); Stat("Grace",Dexterity,4,7);
        Stat("Insight",Intelligence,4,2); Stat("Vigor",Vitality,4,15);
        Stat("Wisdom",GearStat.Wisdom,4,20);
        Stat("Weight",AttackSpeed,-10,5); Stat("Price",Health,-30,3);
        Stat("Burden",Speed,-6,7); Stat("Drain",Mana,-10,2);
        Effect("Block",Power.Block,6,"#% chance to halve incoming hits",4);
        Effect("Evade",Power.Evade,4,"#% chance to evade enemy hits",7);
        Effect("Gather",Power.Pickup,18,"+# loot and XP pickup radius",17);
        Effect("Economy",Power.Thrift,1,"−# skill cost (minimum 1)",20);
        Effect("Breach",Power.Penetration,5,"Ignore #% positive elemental resistance",2);
        Effect("Cleave",Power.Melee,9,"+#% melee weapon damage",24);
        Effect("Aegis",Ward,20,"+# starting shield",51);
        Effect("Bloodlust",KillHeal,2,"+# life per kill",47);
        Effect("Harvest",KillGain,2,"+# resource per kill",17);
        Effect("Rhythm",StrikeGain,2,"+# resource per weapon attack that hits",0);
        Effect("Footwork",ContactGain,6,"+# resource every third weapon hit",38);
        Effect("Slip",ContactTime,15,"Every third weapon hit advances cooldowns by #/100 s",7);
        Effect("Defiance",HurtGain,3,"+# resource when hurt",5);
        Effect("Shelter",Guard,4,"Restore # shield and gain # barrier for 4s every third weapon hit",4);
        Effect("Drainlife",Leech,2,"+# life per weapon attack that hits",3);
        Effect("Bore",Power.Pierce,1,"+# weapon pierce",1);
        Effect("Fletching",Flight,15,"+#% weapon shot speed",1);
        Effect("Sight",Power.Reach,10,"+#% weapon range",1);
        Effect("Sorcery",Spell,6,"+#% damaging skill power",2);
        Effect("Hex",Afflicted,8,"+#% direct damage vs afflicted",13);
        Effect("Cull",Finish,12,"+#% direct damage vs targets below 35%",3);
        Effect("Ambush",Open,20,"+#% direct damage vs full life",1);
        Effect("Desperation",Low,30,"+#% direct damage below 35% life",0);
        Effect("Ferocity",Frenzy,10,"+#% attack rate above half resource",0);
        Effect("Momentum",Combo,4,"+#% attack rate per weapon hit, max 4 for 2s",3);
        Effect("Spellblade",Echo,20,"Hits empower next manual skill by #% damage",2);
        Effect("Rush",Sustain,12,"+#% attack rate for 3s after spending",7);
        Effect("Riposte",Power.Return,25,"+#% weapon damage for 2s after hurt",4);
        Effect("Eternal",NoDecay,1,"Stop idle Rage decay",20);
        Effect("Fortress",ArmorWard,40,"Gain #% of starting armor as shield",5);
        Effect("Bond",Pet,20,"+#% companion damage",44);
        Effect("Legion",Pack,1,"+# companion slot, −25% each companion damage",30);
        Effect("Powder",Trap,25,"+#% trap damage",45);
        Effect("Snare",Power.Snare,2,"+# seconds trap life",45);
        Effect("Reservoir",Reserve,1,"+1% skill damage per 5 maximum resource",20);
        Effect("Blight",Grave,1,"Weapon hits apply Chaos decay",13);
        Effect("Retinue",CapacityBonus,1,"+1 summon capacity (max 6)",8);
        Effect("Resolve",ForceBonus,6,"+6 barrier or empowerment points",4);
        Effect("Lasting",Power.Duration,15,"+#% field duration",11);
        Effect("Lingering",StatusTime,20,"+#% status duration",10);
        Effect("Expand",Radius,12,"+#% radius",14);
        Effect("Potency",PowerUp,12,"+#% damage",0);
        Effect("Recast",Power.Recast,6,"−#% cooldown",11);
        Effect("Split",Power.Shots,1,"+# projectile",42);
        Effect("Fork",Power.Chains,1,"+# target",12);
        Effect("Satellite",Power.Blades,1,"+# blade",13);
        Effect("Swiftness",Velocity,20,"+#% speed",7);
        Effect("Kindle",Ignite,1,"Apply Burn",10);
        Effect("Cinders",Inferno,1,"Impacts leave a burning field for 2s",10);
        Effect("Winter",Chill,1,"Apply Chill",14);
        Effect("Mend",Healing,6,"+# healing",15);
        Effect("Graceward",Blessing,10,"+# starting shield and restore # on heal",4);
        Effect("Pulse",Power.Pulse,10,"−#% hit interval",11);
        Effect("Thrift",Refund,3,"Refund up to # after payment, leave 1 spent",20);
        Effect("Leap",ChainRange,20,"+#% jump reach",12);
        Effect("Scorch",BurnPower,2,"+# burn base damage",10);
        Effect("Smaller",PowerUp,-20,"−20% damage",10);
        Effect("Delay",Power.Recast,-10,"+10% base cooldown",11);
        Effect("Narrow",Radius,-15,"−15% radius",14);
        Effect("Arcane",MagicPool,1,"Unlock 48 Mana, 2%/s or +16 native Mana",2);
        Effect("Anger",FuryPool,1,"Unlock 50 Rage (+8 hit, +5 hurt) or +2 Rage on weapon hit if native",0);
        Effect("Agile",EnergyPool,1,"Unlock 36 Energy, 9/s or +8 native Energy. Whirlwind uses 110% Energy (Rogue keeps 80%)",3);
        Effect("Infuse",Infuse,1,"Mana projectiles use 90% cost in Rage",10);
        Effect("Capacity",ChargeCap,1,"+# Combo Point capacity",17);
        Effect("Retention",Persistence,2,"+#s before Combo Point decay",20);
        Effect("Frequency",ChargeRate,25,"+#% Combo Point generation rate limit",11);
        Effect("Release",Finisher,2,"+#% manual damage per charge spent",0);
        Effect("IronScript",MuscleMagic,1,"Half Strength as % skill damage on Mana skills, +10% base cooldown",2);
        Effect("DeadCenter",PrecisionCast,1,"+2 non-blast pierces, −30% skill radius",27);
        Effect("Mercy",BloodWard,1,"Half overhealing becomes barrier for 4s, −20% healing power",15);
        Effect("Hammerfall",GreatBlow,1,"Manual melee hits stagger, −10% melee damage",24);
        Effect("Prism",ElementCycle,1,"Manual damage skills freeze, −10% skill damage",14);
        Effect("Veil",Nightfall,1,"Finishers grant 0.45s evasion, −15% finisher damage",38);
        Effect("SoulGuard",SoulGuard,1,"Summons give 12 barrier for 4s, −15% summon damage",30);
        Effect("Bastion",ReleaseWard,1,"Manual damage skills grant 8 barrier, −10% manual skill damage",4);
        Effect("Surge",ReleaseHaste,1,"Manual damage skills gain 20% cooldown reduction, −12% manual skill damage",11);
        Effect("Renewal",ReleaseHeal,1,"Manual damage skills heal 3, −12% manual skill damage",15);
        Effect("Cascade",ReleaseVolley,1,"Manual damage skills gain +2 shots or jumps, −15% shot or chain damage on manual casts",27);
        Effect("Horizon",ReleaseReach,1,"Manual damage skills gain +45% area radius, −12% area damage on manual casts",14);
        Effect("Corruption",ReleaseCurse,1,"Manual damage skills replace status with rot, −10% manual skill damage",29);
        // A skill owns only one pattern. The support layer can replace its shape.
        void PatternGift(string name,string description,int icon) =>
            Effect(name,Power.Pattern,1,description,icon);
        PatternGift("Crossfire","+2 shots, −20% damage",42);
        PatternGift("Packguard","+1 summon cap, −15% summon damage",30);
        PatternGift("Web","+3 jumps, −30% jump distance",12);
        PatternGift("Aftershock","Repeat at 0.35s for 0.4s, −25% damage",32);
        PatternGift("Fever","−30% hit interval, −15% damage",11);
        PatternGift("AmbushMine","Instant arming, −20% radius",46);
        PatternGift("Lifeline","Double drain cap, −10% damage",48);
        PatternGift("Vortex","+2 blades, −20% radius",13);
        return table;
    }

    private static Dictionary<string,Talent> Build()
    {
        var gifts = Gifts();
        var forks = Forks;
        var nodes = new Dictionary<string,Talent>();
        void Add(TreeKind kind,string tree,string[] rows)
        {
            // Each row is a branch. A slash names a node, plus joins effects.
            var paths = rows.Select(row => row.Split(' ')).ToArray();
            int count = rows.Length;
            int variant = tree.Sum(c => (int)c)%3;
            // Branch IDs are persisted in character ranks and saved builds.
            string Id(int b,int i) => tree+"."+(paths[b][0]=="Chaos_Step" ? "Shadow_Step" : paths[b][0])+"."+i;
            for (int b=0;b<count;b++)
            for (int i=1;i<paths[b].Length;i++)
            {
                var path = paths[b];
                var parts = path[i].Split('/');
                var giftsHere = parts[^1].Split('+').Select(key => gifts[key]).ToArray();
                if (tree=="rogue" && i==5)
                    giftsHere = [..giftsHere, gifts[new[]{"Capacity","Retention","Frequency"}[b]]];
                if (tree is "assassin" or "trickster" or "duelist" && b==2 && i==5)
                    giftsHere = [..giftsHere,gifts["Release"]];
                if (kind==TreeKind.Path && b==2 && i==path.Length-1)
                {
                    string release = tree switch
                    {
                        "juggernaut" or "templar" or "battlemage" => "Bastion",
                        "berserker" or "duelist" or "trickster" => "Surge",
                        "death-knight" or "soulbinder" or "beastmaster" => "Renewal",
                        "marksman" or "archmage" or "elementalist" => "Cascade",
                        "trapper" or "blademaster" or "crusader" => "Horizon",
                        _ => "Corruption"
                    };
                    var bonus=gifts[release];
                    if (tree is "assassin" or "duelist" or "trickster")
                        bonus=bonus with { Effects=bonus.Effects.Select(e=>e with {
                            Label=e.Label.Replace("Manual damage skills","Combo finishers").Replace("manual skill damage","finisher damage")
                        }).ToArray() };
                    giftsHere=[..giftsHere,bonus];
                }
                var gift = giftsHere[0];
                string name = parts.Length > 1 ? parts[0].Replace('_',' ') : gift.Name;
                bool key = i == path.Length-1;
                bool skill = kind == TreeKind.Skill;
                bool cross = i == (skill ? 2 : 3) || i == 7;
                int adjacent = (b+(variant == 1 ? 1 : count-1))%count;
                string[] routes = i == 1 ? [] : cross ? [Id(b,i-1),Id(adjacent,i-1)] : [Id(b,i-1)];
                if (i == 2 && kind == TreeKind.Shared)
                    routes = [..routes, new[]{"focus","impact","steel"}[b/2]];
                if (i == 2 && kind == TreeKind.Class)
                    routes = [..routes,tree+".training"];
                var shape = key ? NodeKind.Keystone : i == 1 || i == 5 ? NodeKind.Major :
                    cross || i == path.Length-2 ? NodeKind.Notable : NodeKind.Minor;
                float factor = variant switch { 0 => .8f+.05f*i, 1 => 1+.08f*Mathf.Sin(i), _ => 1 };
                bool expanded=kind is TreeKind.Shared or TreeKind.Class;
                var position = expanded ? new Vector2((b-(count-1)*.5f)*312,i*96) :
                    new Vector2((b-(count-1)*.5f)*214*factor, i*96 + (variant==2 ? b%2*20 : 0));
                string? group = key && b < 2 ? tree+".oath" : null;
                var n = new Talent(Id(b,i),tree,kind,path[0].Replace('_',' '),name,shape,gift.Icon,position,
                    !key && (i==2 || i==4 || i==6) && !giftsHere.Any(g=>g.Effects.Any(e=>e.Type is Grave or Ignite or Chill)) ? 2 : 1,key ? 2 : 1,
                    kind == TreeKind.Path ? Calling.Find(PathRule.All.Single(p=>p.Id==tree).ClassId).PrimaryLevel : 1,
                    key ? i-1 : 0,routes,group,giftsHere.SelectMany(g=>g.Stats).ToArray(),
                    giftsHere.SelectMany(g=>g.Effects).ToArray(),i<=2);
                nodes.Add(n.Id,n);
                if (expanded && i==3)
                {
                    string forkKey=tree+"."+path[0];
                    var pair=forks[forkKey];
                    AddFork(n,forkKey+".left",pair.Left,-1,b>0 ? tree+"."+paths[b-1][0]+".right.4" : null);
                    AddFork(n,forkKey+".right",pair.Right,1,b+1<count ? tree+"."+paths[b+1][0]+".left.6" : null);
                }
            }
        }
        void AddFork(Talent root,string prefix,string row,int direction,string? bridge)
        {
            string parent=root.Id;
            var entries=row.Split(' ');
            for (int j=0;j<entries.Length;j++)
            {
                var parts=entries[j].Split('/');
                var rewards=parts[^1].Split('+').Select(k=>gifts[k]).ToArray();
                bool end=j==entries.Length-1;
                var shape=end ? NodeKind.Keystone : j==2 ? NodeKind.Major : j==5 ? NodeKind.Notable : NodeKind.Minor;
                string id=prefix+"."+(j+1);
                var position=root.Position+new Vector2(direction*96,96*(j+1));
                // Stagger the two crossings so routes between adjacent branches never intersect.
                string[] routes=bridge!=null && j==(direction<0 ? 4 : 6) ? [parent,bridge] : [parent];
                // Only the two endpoints compete. Both routes can supply utility along the way.
                nodes.Add(id,new(id,root.Tree,root.Kind,root.Branch,parts[0].Replace('_',' '),
                    shape,rewards[0].Icon,position,j is 1 or 4 ? 2 : 1,end ? 2 : 1,1,
                    end ? 11 : 0,routes,end ? root.Id+".fork" : null,
                    rewards.SelectMany(g=>g.Stats).ToArray(),rewards.SelectMany(g=>g.Effects).ToArray(),false));
                parent=id;
            }
        }
        foreach (var p in Hero.Tree)
        {
            int i = Array.IndexOf(Hero.Tree,p);
            nodes.Add(p.Id,new(p.Id,"shared",TreeKind.Shared,(i/3) switch { 0=>"Arms",1=>"Magic",_=>"Vitality" },p.Name,NodeKind.Minor,
                i/3*2,new((i/3-1)*370,-270+i%3*95),1,1,1,0,p.Requires == null ? [] : [p.Requires],null,[p.Bonus],[],false));
        }
        foreach (var c in Calling.All)
        {
            string id = c.Id+".training";
            nodes.Add(id,new(id,c.Id,TreeKind.Class,"Training","Class training",NodeKind.Major,c.Icon,
                new(0,-76),1,1,1,0,[],null,[c.Training],[],false));
        }
        Add(TreeKind.Shared,"shared",Shared);
        foreach (var (id,rows) in Classes) Add(TreeKind.Class,id,rows);
        foreach (var (id,rows) in Paths) Add(TreeKind.Path,id,rows);
        var trees = Skills;
        foreach (var skill in SkillCatalog.All)
        {
            if (trees.ContainsKey(skill.Id)) continue;
            var e = skill.Effect;
            string force = e.Kind switch
            {
                EffectKind.Cry or EffectKind.Shield => "Resolve",
                EffectKind.Mark => "Lingering",
                _ => "Potency"
            };
            string shape = e.Kind switch
            {
                EffectKind.Chain => "Leap",
                EffectKind.Orbit => "Pulse",
                EffectKind.Summon => "Retinue",
                EffectKind.Projectile => "Split",
                EffectKind.Cry or EffectKind.Shield => "Lasting",
                EffectKind.Mark => "Lingering",
                EffectKind.Drain => "Winter",
                _ => "Expand"
            };
            string tempo = skill.Cost > 0 ? "Thrift" : "Recast";
            string utility = e.Status != null ? "Lingering" :
                e.Kind == EffectKind.Projectile ? "Swiftness" :
                e.Interval > 0 ? "Pulse" : e.Duration > 0 ? "Lasting" : "Recast";
            string pattern=e.Kind switch
            {
                EffectKind.Chain=>"Web", EffectKind.Summon=>"Packguard",
                EffectKind.Projectile=>"Crossfire", EffectKind.Trap=>"AmbushMine",
                EffectKind.Drain=>"Lifeline", EffectKind.Orbit=>"Vortex",
                EffectKind.Ground or EffectKind.Sweep or EffectKind.Pulse when e.Duration==0=>"Aftershock",
                EffectKind.Ground or EffectKind.Sweep or EffectKind.Pulse when e.Duration>e.Interval=>"Fever",
                _=>"Cadence/Recast+"+tempo
            };
            trees[skill.Id] = [
                $"Focus {force} {tempo} Overdrive/{force}+{force}+Delay",
                $"Reach Recast {utility} Flourish/{shape}+{utility}",
                $"Rhythm {tempo} {force} {pattern}"];
        }
        foreach (var (id,rows) in trees) Add(TreeKind.Skill,id,rows);
        void Side(string tree,string id,string parent,string gift,string name,int x,int y)
        {
            var source = nodes[parent];
            var g = gifts[gift];
            nodes.Add(id,new(id,tree,source.Kind,source.Branch,name,NodeKind.Notable,g.Icon,
                new(x,y),1,1,1,1,[parent],null,g.Stats,g.Effects,false));
        }
        Side("shared","parry","focus","Block","Parry",-570,16);
        Side("shared","breach","impact","Breach","Breach",-122,16);
        Side("shared","evade","steel","Evade","Evade",566,16);
        foreach (var (tree,left,right) in new[]{
            ("warrior","Cleave","Block"),("mage","Breach","Economy"),("rogue","Evade","Cleave"),
            ("ranger","Gather","Evade"),("necromancer","Economy","Gather"),("paladin","Block","Breach")})
        {
            string parent = tree+".training";
            Side(tree,tree+".left",parent,left,left,-240,3);
            Side(tree,tree+".right",parent,right,right,240,3);
        }
        Side("shared","arcane-initiation","spark","Arcane","Arcane Initiation",158,-202);
        Side("shared","open-fury","edge","Anger","Inner Rage",-520,-198);
        Side("shared","open-energy","heart","Agile","Quick Blood",524,-198);
        Side("shared","fury-infusion","open-fury","Infuse","Fury Infusion",-522,-95);
        // Keep the source keys and branch paths stable for existing builds.
        var titles=System.Globalization.CultureInfo.InvariantCulture.TextInfo;
        foreach (var id in nodes.Keys.ToArray())
        {
            var node=nodes[id];
            string name=titles.ToTitleCase(node.Name).Replace(" Of "," of ").Replace(" The "," the ").Replace(" And "," and ");
            nodes[id]=node with { Name=name };
        }
        Validate(nodes.Values);
        return nodes;
    }
}
