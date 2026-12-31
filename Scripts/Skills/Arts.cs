using System.Collections.Generic;
using static DamageType;
using static StatusDefinition;

// Each entry specifies its own cast pattern. The factory derives tags and aim
// from the same effect used by combat, support compatibility and previews.
internal static class Arts
{
    private static SkillEffect Shot(int power,DamageType type,int count,int hits,float speed,StatusDefinition? status=null,int blast=0) =>
        new(EffectKind.Projectile,power,type,blast,Count:count,Speed:speed,Status:status,Pierce:hits);
    private static SkillEffect Jump(int power,DamageType type,int count,int reach,StatusDefinition? status=null) =>
        new(EffectKind.Chain,power,type,Count:count,ChainRange:reach,Status:status);
    private static SkillEffect Zone(EffectKind kind,int power,DamageType type,int radius,StatusDefinition? status=null,
        float life=0,float tick=0,float delay=0) => new(kind,power,type,radius,life,tick,Status:status,Delay:delay);
    private static SkillEffect Pet(int power,DamageType type,int cap,int reach,float rate,int speed,StatusDefinition? status=null) =>
        new(EffectKind.Summon,power,type,Count:cap,Speed:speed,Reach:reach,Interval:rate,Status:status);
    private static SkillEffect Drain(int power,DamageType type,int heal,StatusDefinition? status=null) =>
        new(EffectKind.Drain,power,type,Count:heal,Status:status);
    private static SkillEffect Wheel(int power,DamageType type,int count,int radius,float speed,float tick,StatusDefinition? status=null) =>
        new(EffectKind.Orbit,power,type,radius,3,tick,count,speed,Status:status);
    private const EffectKind Sweep=EffectKind.Sweep, Pulse=EffectKind.Pulse, Ground=EffectKind.Ground, Trap=EffectKind.Trap;
    internal static IEnumerable<SkillDefinition> Library()
    {
        string school="Warrior";
        SkillDefinition Make(string id,string name,int level,int cost,float cooldown,SkillEffect e,bool auto)
        {
            var tags=SkillTags.Damage | (e.Kind switch
            {
                EffectKind.Projectile=>SkillTags.Projectile, EffectKind.Chain=>SkillTags.Chain,
                EffectKind.Summon=>SkillTags.Summon, EffectKind.Orbit=>SkillTags.Orbit,
                Sweep=>SkillTags.Melee, Trap=>SkillTags.Trap, EffectKind.Drain=>SkillTags.Healing, _=>0
            });
            if (e.Radius>0) tags|=SkillTags.Area;
            if (e.Duration>0) tags|=SkillTags.Duration;
            if (e.Status!=null) tags|=SkillTags.Status;
            var target=e.Kind switch
            {
                Sweep=>Targeting.Direction, Pulse when !auto=>Targeting.Self,
                EffectKind.Projectile when !auto=>Targeting.Direction, _=>Targeting.Nearest
            };
            if (id is "blizzard" or "starfall-basin" or "briar-snare") target=Targeting.Cursor;
            float range=e.Kind switch { Sweep or Pulse=>e.Radius, EffectKind.Orbit=>190, EffectKind.Projectile=>630, _=>410 };
            string action=e.Kind switch
            {
                Ground when target==Targeting.Cursor=>"Call a storm at the cursor",
                Sweep=>"Cut a forward arc", Pulse=>"Pulse around yourself", Ground=>"Strike the nearest foe's location",
                Trap=>"Arm a proximity trap", EffectKind.Summon=>$"Call an ally at {e.Reach:0} reach",
                EffectKind.Drain=>$"Steal half the damage as life (max {e.Count})",
                EffectKind.Chain=>"Arc between distinct foes", EffectKind.Orbit=>"Circle yourself with blades",
                _=>e.Radius>0?"Launch explosive shots":e.Pierce>1?"Fire piercing shots":"Fire a volley"
            };
            string fuel=school switch { "Warrior"=>"Rage","Ranger" or "Rogue"=>"Energy",_=>"Mana" };
            return new(id,name,$"{action} • {e.Type}"+
                (e.Status==null?"":" • "+e.Status.Id),auto?Activation.Automatic:Activation.Manual,
                target,cooldown,cost,range,tags,e,Fuel:fuel,Reserve:auto?8:0,School:school,UnlockLevel:level);
        }
        SkillDefinition M(string id,string name,int level,int cost,float cd,SkillEffect e)=>Make(id,name,level,cost,cd,e,false);
        SkillDefinition A(string id,string name,int level,int cost,float cd,SkillEffect e)=>Make(id,name,level,cost,cd,e,true);

        yield return M("shield-bash","Shield Bash",4,8,.8f,Zone(Sweep,23,Physical,102,Stagger));
        yield return M("weapon-throw","Weapon Throw",7,12,.7f,Shot(28,Physical,1,5,520));
        yield return A("war-stomp","War Stomp",10,12,3,Zone(Pulse,28,Physical,148,Smoke));
        yield return M("seismic-rift","Seismic Rift",13,20,3,Zone(Ground,16,Physical,120,Stagger,2,.7f,.3f));
        yield return A("ancestral-guard","Ancestral Guard",16,16,5,Pet(24,Physical,1,88,1.4f,120,Stagger));
        yield return M("rending-strike","Rending Strike",19,14,1.4f,Zone(Sweep,12,Physical,146,Rot,.7f,.24f));
        yield return A("iron-shower","Iron Shower",22,10,2,Shot(14,Physical,3,2,400,Smoke));
        yield return M("blood-tithe","Blood Tithe",25,18,2,Drain(45,Physical,14));
        yield return A("cinder-flail","Cinder Flail",28,14,4,Wheel(14,Fire,2,89,5,.5f,Burn));
        yield return M("thunder-maul","Thunder Maul",31,19,1.8f,Jump(38,Lightning,3,92,Stagger));
        yield return A("barbed-pit","Barbed Pit",34,12,4,Zone(Trap,59,Physical,132,Rot,6,delay:.5f));
        yield return M("glacier-break","Glacier Break",37,22,3,Zone(Sweep,55,Cold,181,Freeze));
        yield return A("iron-avalanche","Iron Avalanche",40,16,3,Zone(Ground,24,Physical,96,null,1,.3f));
        yield return M("furnace-breath","Furnace Breath",44,20,2,Zone(Sweep,13,Fire,194,Burn,1,.25f));

        school="Mage";
        yield return M("ice-lance","Ice Lance",4,12,.65f,Shot(26,Cold,1,4,950,Chill));
        yield return A("lightning-orb","Lightning Orb",7,15,3,Wheel(11,Lightning,4,80,3,.3f));
        yield return M("blizzard","Blizzard",10,24,4,Zone(Ground,9,Cold,185,Chill,3,.45f));
        yield return A("ember-relay","Ember Relay",13,14,2,Jump(19,Fire,4,138,Burn));
        yield return M("arcane-barrage","Arcane Barrage",16,20,.85f,Shot(13,Arcane,5,2,820));
        yield return A("gravity-well","Gravity Well",19,18,4,Zone(Ground,8,Arcane,144,Smoke,2,.35f));
        yield return M("flame-wall","Flame Wall",22,17,2,Zone(Sweep,10,Fire,224,Burn,1.6f,.5f));
        yield return A("glacial-prison","Glacial Prison",25,21,4,Zone(Trap,46,Cold,165,Freeze,7,delay:.25f));
        yield return M("storm-cone","Storm Cone",28,19,1,Shot(18,Lightning,3,3,680,Stagger));
        yield return A("aether-siphon","Aether Siphon",31,16,3,Drain(30,Arcane,8,Chill));
        yield return M("sunspot","Sunspot",34,24,3,Zone(Pulse,18,Fire,157,Burn,1,.4f));
        yield return A("rime-spirit","Rime Spirit",37,18,5,Pet(11,Cold,2,245,1.2f,195,Chill));
        yield return M("prism-fracture","Prism Fracture",40,22,2,Jump(34,Arcane,7,102,Smoke));
        yield return A("thunderstorm","Thunderstorm",44,25,5,Zone(Ground,21,Lightning,195,null,2,.5f,.25f));

        school="Rogue";
        var venom=StatusDefinition.Poison;
        var toxin=DamageType.Poison;
        yield return M("fan-of-knives","Fan of Knives",4,13,.7f,Shot(11,Physical,7,1,615));
        yield return A("poison-cloud","Poison Cloud",7,16,3,Zone(Ground,6,toxin,142,venom,2,.5f));
        yield return M("blade-dance","Blade Dance",10,18,2,Wheel(10,Physical,5,82,6,.22f));
        yield return A("ambush","Ambush",13,14,2,Zone(Pulse,34,Shadow,103,Stagger));
        yield return M("hemorrhage","Hemorrhage",16,15,1.2f,Drain(26,Physical,7,Rot));
        yield return A("black-needle","Black Needle",19,10,1,Shot(19,Shadow,1,3,920,Rot));
        yield return M("toxic-strike","Toxic Strike",22,12,.65f,Zone(Sweep,19,toxin,125,venom));
        yield return A("caltrops","Caltrops",25,12,2,Zone(Trap,37,Physical,117,Smoke,5,delay:.2f));
        yield return M("shadow-daggers","Shadow Daggers",28,18,1,Shot(22,Shadow,3,1,880,Smoke,47));
        yield return A("widow-silk","Widow Silk",31,14,2,Jump(13,toxin,5,135,venom));
        yield return M("flash-powder","Flash Powder",34,20,3,Zone(Pulse,23,Fire,190,Stagger));
        yield return A("night-bat","Night Bat",37,17,5,Pet(8,Shadow,3,66,.8f,358,Rot));
        yield return M("dusk-reaper","Dusk Reaper",40,21,2,Zone(Sweep,25,Shadow,134,null,.65f,.26f));
        yield return A("frost-wire","Frost Wire",44,19,3,Jump(26,Cold,3,208,Freeze));

        school="Ranger";
        yield return M("explosive-arrow","Explosive Arrow",4,14,.9f,Shot(42,Fire,1,1,865,null,118));
        yield return A("ricochet-shot","Ricochet Shot",7,11,1.4f,Jump(22,Physical,5,165));
        yield return M("frost-arrow","Frost Arrow",10,15,1,Shot(31,Cold,1,1,880,Freeze,66));
        yield return A("bear-companion","Bear Companion",13,19,5,Pet(38,Physical,1,95,1.6f,160,Smoke));
        yield return M("falcon-strike","Falcon Strike",16,18,2,Zone(Ground,56,Physical,86,Stagger));
        yield return A("snare-trap","Snare Trap",19,14,3,Zone(Trap,38,Cold,180,Chill,9,delay:.1f));
        yield return M("poison-volley","Poison Volley",22,20,1,Shot(14,toxin,5,2,720,venom));
        yield return A("windshot","Windshot",25,12,1.3f,Shot(26,Physical,1,7,1160,Smoke));
        yield return M("storm-cage","Storm Cage",28,22,3,Zone(Trap,80,Lightning,160,Stagger,8,delay:1));
        yield return A("thorn-spiral","Thorn Spiral",31,17,4,Wheel(10,toxin,3,98,4,.45f,venom));
        yield return M("split-timber","Split Timber",34,16,1,Shot(23,Physical,2,4,940,Stagger));
        yield return A("ember-hawks","Ember Hawks",37,18,5,Pet(13,Fire,2,124,1.1f,330,Burn));
        yield return M("bramble-lash","Bramble Lash",40,17,1.6f,Zone(Sweep,41,Physical,225,Smoke));
        yield return A("flare-volley","Flare Volley",44,20,3,Shot(17,Fire,4,1,560,Burn,51));

        school="Necromancer";
        yield return M("bone-spear","Bone Spear",4,11,.6f,Shot(24,Physical,1,6,900,Rot));
        yield return A("bone-prison","Bone Prison",7,18,4,Zone(Ground,15,Physical,120,Stagger,2,.85f));
        yield return M("raise-golem","Raise Golem",10,26,5,Pet(48,Physical,1,100,1.9f,130,Stagger));
        yield return A("raise-wraith","Raise Wraith",13,16,4,Pet(13,Shadow,2,260,1.2f,186,Rot));
        yield return M("death-coil","Death Coil",16,16,1.2f,Jump(25,Shadow,4,190,Rot));
        yield return A("blood-nova","Blood Nova",19,18,3,Zone(Pulse,40,Shadow,175,Rot));
        yield return M("soul-harvest","Soul Harvest",22,22,2.5f,Drain(49,Shadow,24,Smoke));
        yield return A("withering-curse","Withering Curse",25,16,4,Zone(Ground,10,Shadow,208,Rot,3,.8f));
        yield return M("grave-spikes","Grave Spikes",28,20,2,Zone(Trap,70,Shadow,147,Rot,6,delay:.4f));
        yield return A("pale-lanterns","Pale Lanterns",31,18,4,Wheel(14,Cold,3,83,3,.6f,Chill));
        yield return M("ossuary","Ossuary",34,21,1.8f,Shot(17,Physical,5,1,505,Stagger,45));
        yield return A("bile-leech","Bile Leech",37,13,2,Drain(23,toxin,9,venom));
        yield return M("funeral-pyre","Funeral Pyre",40,24,4,Zone(Ground,24,Fire,130,Rot,2,.6f,.5f));
        yield return A("carrion-swarm","Carrion Swarm",44,14,3,Pet(6,toxin,4,52,.7f,290,venom));

        school="Paladin";
        yield return M("blessed-hammer","Blessed Hammer",4,13,1,Shot(30,Holy,1,3,500,Stagger));
        yield return A("radiant-burst","Radiant Burst",7,16,3,Zone(Pulse,36,Holy,147,Smoke));
        yield return M("sacred-ground","Sacred Ground",10,21,3,Zone(Ground,12,Holy,160,Chill,2,.55f));
        yield return A("guardian-spirit","Guardian Spirit",13,20,5,Pet(23,Holy,1,205,1,205,Stagger));
        yield return M("holy-lance","Holy Lance",16,17,1,Shot(19,Holy,3,4,960));
        yield return A("purifying-flame","Purifying Flame",19,17,3,Jump(21,Holy,5,110,Burn));
        yield return M("sunlit-vow","Sunlit Vow",22,15,1.5f,Drain(29,Holy,12));
        yield return A("crown-of-thorns","Crown of Thorns",25,16,4,Wheel(14,Holy,4,85,4,.38f,Smoke));
        yield return M("dawn-cleave","Dawn Cleave",28,16,1,Zone(Sweep,29,Holy,161,Burn));
        yield return A("votive-seal","Votive Seal",31,19,4,Zone(Trap,72,Holy,150,Stagger,8,delay:.7f));
        yield return M("pilgrim-star","Pilgrim Star",34,23,2,Shot(36,Holy,1,1,640,Chill,140));
        yield return A("censer-mist","Censer Mist",37,18,4,Zone(Pulse,10,Holy,135,Burn,2,.5f));
        yield return M("bell-of-mercy","Bell of Mercy",40,23,3,Jump(30,Holy,6,154,Stagger));
        yield return A("twin-vigils","Twin Vigils",44,20,5,Pet(13,Holy,2,75,.9f,230,Chill));

        // Append new skills so existing catalog indices stay stable.
        school="Warrior";
        yield return M("fault-line","Fault Line",9,15,1.6f,Shot(32,Physical,1,7,460,Stagger));
        yield return A("forge-wolves","Forge Wolves",23,18,5,Pet(14,Fire,2,64,1.1f,260,Burn));
        school="Mage";
        yield return M("starfall-basin","Starfall Basin",15,19,3.2f,Zone(Ground,16,Arcane,128,Smoke,2,.5f,.35f));
        yield return A("rime-needle","Rime Needle",8,11,1.8f,Shot(17,Cold,2,3,870,Chill));
        school="Rogue";
        yield return M("night-toll","Night Toll",12,15,1.6f,Drain(33,Shadow,10,Rot));
        yield return A("glass-hornets","Glass Hornets",26,16,4,Pet(7,toxin,3,62,.8f,330,venom));
        school="Ranger";
        yield return M("briar-snare","Briar Snare",11,17,2.6f,Zone(Trap,48,toxin,132,Smoke,7,delay:.28f));
        yield return A("sunburst-arrow","Sunburst Arrow",21,15,2.4f,Shot(31,Fire,1,1,720,Burn,108));
        school="Necromancer";
        yield return M("marrow-scythe","Marrow Scythe",8,13,1.1f,Zone(Sweep,19,Shadow,138,Rot,.42f,.21f));
        yield return A("grave-current","Grave Current",24,17,3,Jump(21,Cold,5,152,Chill));
        school="Paladin";
        yield return M("dawnwheel","Dawnwheel",18,20,4,Wheel(12,Holy,3,84,5,.42f,Judgment));
        yield return A("oath-tithe","Oath Tithe",12,12,4,Drain(24,Holy,8,Judgment));
    }
}
