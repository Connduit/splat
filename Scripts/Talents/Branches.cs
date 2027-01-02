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
            "Subterfuge Haste Flow Hex Spark Shade/Aegis Seal Shelter Riposte Chaos_Blade/Blight+Burden+Veil"],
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
    // Each main branch splits after tier three. Keep the keys independent of display names.
    private static Dictionary<string,(string Left,string Right)> Forks => new()
    {
        ["shared.Steel"]=(
            "Force Edge Breaker/Close Vigor Reach Sundering_Arc/Impact Tempo Ruin Siege_Hammer/Close+Impact+Reach+Weight",
            "Grace Tempo Steel_Dance/Stride Edge Rhythm Quick_Cut/Precision Heart Rush Dancing_Steel/Tempo+Drainlife+Edge+Price"),
        ["shared.Mystic"]=(
            "Insight Spark Static_Field/Reach Focus Sorcery Conduit/Breach Precision Flow Storm_Lattice/Jumping+Spark+Price",
            "Wisdom Lingering Slow_Burn/DecayPower Spark Hex Kindling/DecayPower Vigor Haste Ashen_Wake/DecayPower+Lingering+Hex+Drain"),
        ["shared.Ballistics"]=(
            "Grace Sight Longbow/Missile Precision Fletching Eagle_Eye/Ambush Ruin Cull Far_Horizon/Missile+Ruin+Ambush+Weight",
            "Tempo Missile Skirmish/Stride Grace Reach Scatter/Impact Haste Flow Split_Flight/Salvo+Fletching+Price"),
        ["shared.Bastion"]=(
            "Steel Vigor Bracing/Block Heart Defiance Iron_Wall/Steel Seal Riposte Rampart/Block+Heart+Steel+Burden",
            "Wisdom Aegis Light_Guard/Seal Flow Aegis Gleaming_Shell/Shelter Focus Insight Crystal_Skin/Aegis+Aegis+Seal+Price"),
        ["shared.Well"]=(
            "Focus Wisdom Still_Waters/Flow Heart Haste Conservation/Economy Vigor Seal Bottomless_Spring/Flow+Focus+Economy+Weight",
            "Rhythm Grace Siphoning_Edge/Drainlife Tempo Harvest War_Chest/Defiance Force Rush Blood_Price/Rhythm+Harvest+Bloodlust+Price"),
        ["shared.Wayfarer"]=(
            "Stride Grace Trailblazer/Gather Heart Reach Pathfinder/Gather Wisdom Haste Treasure_Hunter/Gather+Stride+Heart+Drain",
            "Grace Precision Sidestep/Evade Stride Tempo Counterstep/Riposte Seal Footwork Wind_Dancer/Evade+Slip+Tempo+Price"),

        ["warrior.Might"]=(
            "Force Close Skull_Splitter/Ruin Edge Precision Headsman/Cull Vigor Close Giant_Slayer/Cull+Ruin+Close+Weight",
            "Reach Edge Wide_Swing/Impact Heart Force Earthquake/Reach Close Haste Fault_Line/Impact+Impact+Reach+Drain"),
        ["warrior.Fortitude"]=(
            "Heart Steel Redoubt/Block Defiance Seal Shield_Wall/Shelter Vigor Steel Last_Rampart/Fortress+Block+Burden",
            "Vigor Heart Blood_Recovery/Bloodlust Force Tempo Retaliate/Riposte Edge Defiance Blood_Iron/Drainlife+Riposte+Heart+Weight"),
        ["warrior.Discipline"]=(
            "Rhythm Force War_Drum/Tempo Vigor Defiance Unending_Rage/Eternal Heart Precision War_Furnace/Defiance+Ferocity+Rhythm+Burden",
            "Grace Stride Pursuit/Footwork Close Haste Onslaught/Rush Edge Precision Avalanche/Slip+Close+Stride+Price"),
        ["mage.Arcana"]=(
            "Focus Insight Blue_Flame/Flow Wisdom Sorcery Mana_Weave/Economy Spark Haste Deep_Current/Focus+Flow+Sorcery+Price",
            "Aegis Wisdom Crystal_Ward/Seal Heart Insight Rune_Shell/Aegis Steel Flow Spell_Aegis/Fortress+Aegis+Burden"),
        ["mage.Elements"]=(
            "Spark Lingering Embers/DecayPower Hex Insight Wildfire/Reach Impact Breach Endless_Pyre/DecayPower+Hex+Lingering+Drain",
            "Precision Spark Overload/Ruin Missile Focus Static_Jump/Jumping Haste Insight Thunderhead/Jumping+Ruin+Spark+Price"),
        ["mage.Spellcraft"]=(
            "Grace Missile Guided_Bolt/Precision Spark Reach Prism_Shard/Missile Ruin Breach Refraction/Salvo+Missile+Drain",
            "Force Tempo Rune_Edge/Spellblade Insight Edge Channeling/Rhythm Spark Haste Arcane_Duel/Spellblade+Tempo+Sorcery+Price"),
        ["rogue.Lethality"]=(
            "Grace Precision Hidden_Knife/Ambush Close Ruin Weak_Point/Precision Edge Tempo First_Blood/Ambush+Ruin+Stride+Drain",
            "Edge Close Cutthroat/Cull Ruin Grace Final_Stroke/Release Precision Haste Guillotine/Release+Cull+Close+Price"),
        ["rogue.Agility"]=(
            "Stride Grace Fleet_Foot/Tempo Rhythm Haste Flash_Step/Slip Edge Footwork Blurring_Speed/Tempo+Stride+Rush+Price",
            "Heart Grace Roll/Evade Seal Stride Feint/Riposte Vigor Haste Ghost_Dance/Evade+Riposte+Seal+Drain"),
        ["rogue.Subterfuge"]=(
            "Lingering Hex Venom/DecayPower Grace Chaos_Art/ChaosArt Toxic_Edge/DecayPower Precision Breach Black_Lotus/DecayPower+Hex+ChaosArt+Price",
            "Reach Haste Tripwire/Hex Insight Impact Sabotage/Powder Flow Stride Minefield/Powder+Reach+Impact+Drain"),
        ["ranger.Precision"]=(
            "Sight Missile Hawk_Eye/Precision Grace Ruin Sharpshooter/Ambush Edge Cull Bullseye/Ruin+Ambush+Missile+Weight",
            "Tempo Fletching Rapid_Fire/Missile Grace Stride Broadside/Bore Precision Rhythm Arrow_Rain/Salvo+Tempo+Price"),
        ["ranger.Wilderness"]=(
            "Heart Vigor Animal_Bond/Bond Grace Seal Pack_Leader/Bond Wisdom Harvest Wild_Kin/Legion+Bond+Heart",
            "Lingering Grace Barbed_Arrow/DecayPower Missile Hex Serration/DecayPower Precision Haste Toxic_Trail/DecayPower+Lingering+Missile+Drain"),
        ["ranger.Tactics"]=(
            "Haste Reach Pitfall/Lingering Grace Impact Deadfall/Powder Flow Focus Kill_Zone/Powder+Impact+Reach+Price",
            "Stride Tempo Moving_Target/Evade Missile Rhythm Disengage/Slip Grace Sight Running_Shot/Missile+Stride+Ferocity+Drain"),
        ["necromancer.Death_Magic"]=(
            "Chaos_Art/ChaosArt Hex Atrophy/DecayPower Lingering Insight Pestilence/Reach Haste Breach Plague_Bearer/ChaosArt+DecayPower+Hex+Price",
            "Spark Reach Burial_Rite/Impact Wisdom Harvest Bone_Storm/Sorcery Precision Ruin Catacomb/Impact+Reach+ChaosArt+Drain"),
        ["necromancer.Summoning"]=(
            "Wisdom Bond Ossuary/Minions Focus Harvest War_Host/Minions Flow Haste Endless_Host/Legion+Minions+Focus",
            "Vigor Minions Grave_Guard/Aegis Heart Seal Bone_Shield/Shelter Steel Bond Royal_Guard/Bond+Minions+Aegis+Burden"),
        ["necromancer.Soulcraft"]=(
            "Flow Harvest Soul_Well/Focus Wisdom Haste Dark_Pact/Economy Insight Sorcery Soul_Torrent/Flow+Harvest+Sorcery+Price",
            "Heart Bloodlust Blood_Rite/ChaosArt Vigor Seal Soul_Thief/Drainlife Tempo Spellblade Death_Grip/Bloodlust+ChaosArt+Heart+Weight"),
        ["paladin.Devotion"]=(
            "Wisdom Flow Hymn/Focus Haste Vigor Benediction/Seal Heart Harvest Sanctuary/Flow+Heart+Seal+Weight",
            "Radiance Spark Sunbeam/Reach Insight Breach Divine_Flame/Impact Precision Haste Daybreak/Radiance+Impact+Reach+Drain"),
        ["paladin.Protection"]=(
            "Steel Heart Tower_Guard/Block Vigor Seal Vigil/Shelter Aegis Defiance Holy_Bulwark/Fortress+Block+Burden",
            "Force Close Rebuke/Riposte Heart Tempo Counterblow/Rhythm Radiance Block Retribution/Riposte+Radiance+Close+Drain"),
        ["paladin.Divine_Power"]=(
            "Edge Force Blessed_Blade/Radiance Close Tempo Smite/Spellblade Precision Ruin Dawnblade/Close+Radiance+Ruin+Price",
            "Reach Radiance Halo/Impact Wisdom Haste Litany/Flow Spark Breach Solar_Crown/Radiance+Sorcery+Reach+Weight"),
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
            "Chaos_Step Stride Evade Footwork Seal Slip Untouchable/Aegis+Shelter",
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
