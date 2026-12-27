using System;
using System.Linq;

internal sealed record Talent(string Name, string Bonus, Trait Effect, int Value)
{
    internal const int MaxRank = 5;
    internal const int Rows = 7;
    internal static readonly string[] Branches = ["Vanguard", "Arcanist", "Skirmisher"];
    internal static readonly Talent[] All =
    [
        new("Might", "+3 Strength", Trait.Strength, 3),
        new("Vitality", "+6 life", Trait.Health, 6),
        new("Tempered Steel", "+1 armor", Trait.Armor, 1),
        new("Heavy Blows", "+2 physical damage", Trait.Damage, 2),
        new("Second Wind", "+1 life on kill", Trait.HealthOnKill, 1),
        new("Fortitude", "+10 life", Trait.Health, 10),
        new("Giant Slayer", "+6% boss damage", Trait.BossDamage, 6),

        new("Insight", "+3 Intelligence", Trait.Intelligence, 3),
        new("Deep Well", "+6 mana", Trait.Mana, 6),
        new("Channeling", "+1 mana per second", Trait.ManaRegen, 1),
        new("Spellcraft", "+2 spell damage", Trait.SpellDamage, 2),
        new("Quick Chant", "+4% cast speed", Trait.CastRate, 4),
        new("Barrier", "+6 energy shield", Trait.Shield, 6),
        new("Overcharge", "+6% skill power", Trait.SkillPower, 6),

        new("Finesse", "+3 Dexterity", Trait.Dexterity, 3),
        new("Footwork", "+3% move speed", Trait.Speed, 3),
        new("Elusion", "+30 evasion", Trait.Evasion, 30),
        new("Quick Hands", "+4% attack speed", Trait.AttackRate, 4),
        new("Precision", "+2 physical damage", Trait.Damage, 2),
        new("Adaptability", "+2 all attributes", Trait.AllAttributes, 2),
        new("Momentum", "−4% skill cooldown", Trait.Recovery, 4)
    ];
}

public sealed partial class CharacterBuild
{
    private int[] _ranks = new int[Talent.All.Length];
    internal int TalentCost => _ranks.Sum();
    internal int Rank(int index) => _ranks[index];
    internal int Spent(int branch) => _ranks.Skip(branch * Talent.Rows).Take(Talent.Rows).Sum();
    internal int Required(int index) => index % Talent.Rows * 3;
    internal bool Unlocked(int index) => Spent(index / Talent.Rows) >= Required(index);

    private static bool ValidRanks(int[] ranks)
    {
        if (ranks.Length != Talent.All.Length) return false;
        int spent = 0;
        for (int i = 0; i < ranks.Length; i++)
        {
            if (i % Talent.Rows == 0) spent = 0;
            if (ranks[i] is < 0 or > Talent.MaxRank || (ranks[i] > 0 && spent < i % Talent.Rows * 3)) return false;
            spent += ranks[i];
        }
        return true;
    }

    internal bool Train(int index)
    {
        if (!ExpeditionMode || Points <= 0 || !Unlocked(index) || Rank(index) >= Talent.MaxRank) return false;
        _ranks[index]++;
        ApplyPassives();
        return true;
    }

    internal bool RefundTalent(int index)
    {
        if (Rank(index) == 0) return false;
        int[] next = [.. _ranks];
        next[index]--;
        return RefundRanks(next, 1);
    }

    internal bool ResetTalents() => RefundRanks(new int[Talent.All.Length], TalentCost);

    private bool RefundRanks(int[] next, int cost)
    {
        if (!ValidRanks(next) || !SupportsEquipment(_learned, next) || !SpendGold(cost)) return false;
        _ranks = next;
        ApplyPassives();
        return true;
    }
}
