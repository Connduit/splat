using System.Collections.Generic;

public static partial class TalentGraph
{
    private static string[] Shared =>
    [
        "Steel Edge Tempo Rhythm Force Precision Ruin Drainlife Heavy_Hand/Edge+Force+Weight",
        "Mystic Spark Insight Sorcery Breach Focus Lingering Hex Arcane_Covenant/Sorcery+Spark+Price+IronScript",
        "Ballistics Sight Grace Fletching Precision Ambush Ruin Cull Throughshot/Bore+Sight",
        "Bastion Heart Steel Aegis Seal Vigor Defiance Shelter Stoneheart/Fortress+Burden",
        "Well Focus Flow Harvest Economy Defiance Rhythm Footwork Deep_Well/Reservoir+Price",
        "Wayfarer Stride Haste Footwork Gather Slip Reach Impact Quickstep/Slip+Stride+Drain"
    ];
    private static Dictionary<string,string[]> Classes => new()
    {
        ["warrior"] = [
            "Might Heavy_Hand/Cleave Force Bloodlust Ruin Crushing_Blows/Impact Precision Cull Titan/Force+Reach Kingslayer/Cull+Ruin+Weight+Hammerfall",
            "Fortitude Iron_Skin/Steel Heart Block Seal Unyielding/Riposte Vigor Aegis Shelter Iron_Resolve/Fortress+Steel+Burden",
            "Discipline Precision Tempo Momentum Focus Battle_Rhythm/Rhythm Haste Rush Ferocity Relentless/Rush+Tempo+Drain"],
        ["mage"] = [
            "Arcana Focus Wisdom Flow Insight Reservoir/Reservoir Sorcery Haste Aegis Arcane_Well/Focus+Flow+Price",
            "Elements Spark Impact Lingering Reach Reaction/Hex Precision Ruin Cull Flashover/Impact+Spark+Drain+Prism",
            "Spellcraft Haste Grace Spellblade Flow Quickening/Rush Insight Footwork Slip Afterimage/Slip+Spellblade+Burden"],
        ["rogue"] = [
            "Lethality Precision Ruin Ambush Edge Execution/Cull Tempo Force Drainlife Coup_de_Grace/Cull+Ruin+Price",
            "Agility Stride Grace Slip Haste Evasive_Step/Footwork Tempo Rhythm Momentum Fleetfoot/Stride+Slip+Drain",
            "Subterfuge Haste Flow Hex Spark Shade/Aegis Seal Shelter Riposte Shadow_Blade/Blight+Burden+Veil"],
        ["ranger"] = [
            "Precision Sight Fletching Ambush Precision Deadeye/Ruin Grace Cull Edge Pinpoint/Bore+Weight+DeadCenter",
            "Wilderness Stride Heart Bloodlust Seal Trailcraft/Footwork Vigor Harvest Defiance Survivalist/Heart+Drainlife+Burden",
            "Tactics Focus Flow Rhythm Tempo Volley/Momentum Haste Spellblade Reach Tactical_Retreat/Slip+Footwork+Price"],
        ["necromancer"] = [
            "Death_Magic Spark Insight Hex Lingering Decay/Blight Sorcery Cull Ruin Soul_Rend/Hex+Spark+Price",
            "Summoning Heart Vigor Harvest Aegis Spirit_Ward/Shelter Wisdom Seal Bloodlust Soul_Armor/Fortress+Aegis+SoulGuard",
            "Soulcraft Focus Flow Spellblade Haste Soul_Rush/Rush Impact Reach Sorcery Soul_Engine/Reservoir+Harvest+Price"],
        ["paladin"] = [
            "Devotion Heart Wisdom Harvest Seal Prayer/Flow Haste Vigor Bloodlust Sacred_Font/Harvest+Bloodlust+Drain+Mercy",
            "Protection Steel Aegis Defiance Seal Vow/Shelter Vigor Heart Riposte Citadel/Fortress+Aegis+Burden",
            "Divine_Power Force Edge Rhythm Impact Judgment/Spellblade Spark Reach Rush Zealous_Blade/Spellblade+Spark+Weight"],
    };
    private static Dictionary<string,string[]> Paths => new()
    {
        ["berserker"] = [
            "Blood_Rage Harvest Heart Bloodlust Drainlife Carnage/Cull Eternal_Fury/Eternal+Harvest",
            "Rampage Tempo Grace Momentum Rhythm Bloodstorm/Impact Avatar_of_War/Momentum+Ferocity",
            "Fury Force Ruin Rush Edge Recklessness/Precision Last_Stand/Desperation+Price"],
        ["juggernaut"] = [
            "Iron_Fortress Steel Aegis Shelter Seal Vigor Living_Fortress/Fortress+Steel",
            "Retaliation Defiance Force Riposte Edge Precision Vengeful_Guard/Riposte+Defiance",
            "Endurance Heart Seal Bloodlust Steel Drainlife Immovable/Heart+Steel+Seal+Burden"],
        ["blademaster"] = [
            "Weapon_Mastery Edge Force Rhythm Tempo Sight Perfect_Form/Momentum+Edge",
            "Precision Precision Ruin Cull Grace Ambush Masters_Edge/Ruin+Cull",
            "Battle_Forms Tempo Focus Spellblade Haste Rush Flowing_Steel/Spellblade+Rhythm"],
        ["elementalist"] = [
            "Elemental_Mastery Spark Insight Sorcery Focus Ruin Primal_Flame/Spark+Sorcery",
            "Reactions Lingering Precision Hex Reach Cull Primal_Conduit/Hex+Lingering",
            "Overload Impact Reach Rush Wisdom Spellblade Unstable_Elements/Spark+Impact+Sorcery+Drain"],
        ["archmage"] = [
            "Mana_Reservoir Focus Wisdom Flow Haste Harvest Infinite_Reservoir/Reservoir+Wisdom",
            "Arcane_Power Sorcery Breach Hex Precision Impact Arcane_Surge/Rush+Spellblade",
            "Spell_Weaving Tempo Grace Rhythm Slip Footwork Mystic_Aegis/Aegis+Shelter+Flow"],
        ["battlemage"] = [
            "Spellblade Spark Tempo Spellblade Precision Rhythm Spellforged/Spellblade+Sorcery",
            "Arcane_Armor Steel Vigor Aegis Seal Defiance Arcane_Vanguard/Fortress+Riposte",
            "Combat_Casting Edge Insight Ferocity Flow Haste Arcane_Reversal/Rush+Edge"],
        ["assassin"] = [
            "Execution Precision Ruin Cull Tempo Grace Death_Mark/Cull+Ruin",
            "Venom Lingering Spark Hex Impact Sorcery Toxic_Execution/Blight+Cull",
            "Ambush Stride Grace Ambush Slip Footwork Silent_Killer/Ambush+Precision"],
        ["trickster"] = [
            "Illusions Spark Focus Spellblade Tempo Sorcery Phantom_Echo/Spellblade+Footwork",
            "Shadow_Step Stride Evade Footwork Seal Slip Untouchable/Aegis+Shelter",
            "Distortion Haste Flow Slip Wisdom Rush Distorted_Time/Slip+Haste"],
        ["duelist"] = [
            "Blade_Dance Edge Grace Rhythm Tempo Precision Dancing_Blades/Momentum+Ruin",
            "Riposte Steel Block Riposte Vigor Defiance Perfect_Riposte/Riposte+Precision",
            "Momentum Stride Tempo Momentum Focus Ferocity Relentless_Tempo/Rhythm+Rush"],
        ["marksman"] = [
            "Sharpshooting Precision Grace Cull Ruin Ambush Bullseye/Cull+Precision",
            "Ballistics Sight Fletching Bore Tempo Rhythm Unbroken_Volley/Bore+Fletching",
            "Sniper Edge Sight Ambush Ruin Force Patient_Hunter/Ambush+Edge+Ruin+Weight"],
        ["beastmaster"] = [
            "Pack_Leader Grace Edge Bond Tempo Rhythm Wild_Legion/Legion",
            "Primal_Bond Heart Aegis Shelter Seal Bloodlust Guardian_Beast/Bond+Aegis",
            "Predator Stride Precision Cull Ruin Harvest Alpha_Bond/Bond+Rhythm"],
        ["trapper"] = [
            "Explosives Impact Spark Powder Insight Ambush Powder_Keg/Powder+Spark",
            "Snares Stride Slip Snare Focus Footwork Killing_Ground/Snare+Hex",
            "Chain_Reaction Haste Reach Hex Flow Rush Patient_Artificer/Powder+Slip"],
        ["lich"] = [
            "Decay Spark Lingering Hex Impact Insight Endless_Decay/Blight+Lingering",
            "Forbidden_Magic Focus Wisdom Reservoir Flow Sorcery Soulfire/Rush+Sorcery",
            "Sacrifice Heart Precision Harvest Ruin Spellblade Undying_Pact/Spark+Sorcery+Harvest+Price"],
        ["soulbinder"] = [
            "Soul_Harvest Focus Flow Harvest Wisdom Bloodlust Soul_Reclamation/Harvest+Bloodlust",
            "Undead_Legion Spark Insight Bond Haste Hex Legion_Commander/Legion",
            "Spirit_Bonds Heart Seal Aegis Vigor Shelter Bound_Spirits/Bond+Defiance"],
        ["death-knight"] = [
            "Blood Heart Vigor Drainlife Tempo Bloodlust Crimson_Armor/Aegis+Shelter+Drainlife",
            "Necrosis Spark Insight Blight Lingering Hex Graveblade/Hex+Spellblade",
            "Dark_Bulwark Steel Seal Defiance Aegis Riposte Deathless_Guardian/Fortress+Defiance"],
        ["templar"] = [
            "Sanctuary Heart Flow Bloodlust Wisdom Footwork Sacred_Bastion/Aegis+Harvest",
            "Divine_Shield Steel Block Shelter Aegis Vigor Divine_Intervention/Fortress+Shelter",
            "Retribution Edge Force Riposte Defiance Precision Shield_of_Judgment/Riposte+Rhythm"],
        ["crusader"] = [
            "Holy_Wrath Spark Force Spellblade Ruin Precision Divine_Judgment/Spark+Cull",
            "Zeal Tempo Grace Ferocity Focus Rhythm Eternal_Zeal/Momentum+Rush",
            "Consecration Impact Reach Hex Haste Sorcery Hallowed_Ground/Reach+Impact"],
        ["inquisitor"] = [
            "Judgment Precision Insight Hex Ruin Cull Heretics_Bane/Hex+Cull",
            "Condemnation Spark Lingering Blight Reach Impact Unyielding_Judgment/Hex+Lingering",
            "Divine_Insight Focus Flow Harvest Wisdom Spellblade Revelation/Reservoir+Rush"],
    };
    private static Dictionary<string,string[]> Skills => new()
    {
        ["fireball"] = [
            "Projectile Swiftness Split_Flame/Split Fire_Barrage/Split+Smaller",
            "Explosion Potency Blast_Radius/Expand Cataclysm/Expand+Potency+Delay",
            "Burning Lingering Searing_Heat/Scorch Inferno/Cinders"],
        ["lightning"] = [
            "Conduction Leap Fork Stormfront/Fork+Leap+Delay",
            "Voltage Potency Recast Thunderhead/Potency+Potency+Delay",
            "Static Recast Static_Recovery/Recast Cold_Current/Winter"],
        ["orbit"] = [
            "Blades Satellite Swiftness Serrated_Ring/Satellite+Pulse+Narrow",
            "Orbit Expand Lasting Outer_Rim/Expand+Swiftness+Delay",
            "Embers Potency Pulse Sun_Wheel/Kindle"],
        ["nova"] = [
            "Rime Lingering Expand Permafrost/Lingering+Expand+Delay",
            "Shatter Potency Recast Ice_Lance/Potency+Potency+Narrow",
            "Hail Recast Lingering Whiteout/Recast+Lingering"],
        ["aura"] = [
            "Restoration Mend Thrift Wellspring/Mend+Mend+Delay",
            "Vigil Recast Mend Dawn_Chorus/Recast+Recast",
            "Sanctuary Graceward Recast Golden_Veil/Graceward+Graceward+Delay"],
        ["whirlwind"] = [
            "Cyclone Pulse Lasting Gale/Pulse+Lasting+Narrow",
            "Sweep Expand Potency Hurricane/Expand+Potency+Delay",
            "Rhythm Thrift Recast Second_Wind/Thrift+Lasting"],
    };
}
