using System.Linq;

internal sealed record Talent(Skill Skill, string Name, string Bonus)
{
    // Append new branches so existing save indices stay stable.
    internal static readonly Talent[] Branches =
    [
        new(Skill.Frost, "Deep Freeze", "+0.5s chill"),
        new(Skill.Frostbolt, "Shatter", "+12% vs chilled"),
        new(Skill.Inferno, "Wildfire", "+10 blast radius"),
        new(Skill.Lance, "Arc Lightning", "+1 chain"),
        new(Skill.Rain, "Siege Volley", "+15% vs bosses"),
        new(Skill.Cleave, "Blood Draw", "Heal 1 per swing"),
        new(Skill.Stab, "Finish Them", "+20% vs <50% life")
    ];
    internal const int Width = 4;
    internal const int MaxRank = 5;
    internal static int Index(Skill skill) => System.Array.FindIndex(Branches, b => b.Skill == skill) * Width;
    internal static bool Open(int[] ranks, int i)
    {
        int start = i / Width * Width;
        return (i - start) switch
        {
            0 => true,
            1 or 2 => ranks[start] > 0,
            _ => ranks[start + 1] > 0 || ranks[start + 2] > 0
        };
    }
}

public sealed partial class CharacterBuild
{
    private int[] _ranks = new int[Talent.Branches.Length * Talent.Width];
    internal int TalentCost => _ranks.Sum();
    internal int Rank(int index) => _ranks[index];
    internal int Specialty(Skill skill) => Skills.TalentRank(skill, 3);
    internal bool Unlocked(int index) => Talent.Open(_ranks, index);

    private static bool ValidRanks(int[] ranks)
    {
        if (ranks.Length != Talent.Branches.Length * Talent.Width) return false;
        for (int i = 0; i < ranks.Length; i++)
            if (ranks[i] is < 0 or > Talent.MaxRank || (ranks[i] > 0 && !Talent.Open(ranks, i))) return false;
        return true;
    }

    internal bool Train(int index)
    {
        if (!ExpeditionMode || Points <= 0 || !Unlocked(index) || Rank(index) >= Talent.MaxRank) return false;
        _ranks[index]++;
        Skills.SetTalents(_ranks);
        return true;
    }

    internal bool RefundTalent(int index)
    {
        if (Rank(index) == 0) return false;
        int[] next = [.. _ranks];
        next[index]--;
        return RefundRanks(next, 1);
    }

    internal bool ResetTalents() => RefundRanks(new int[_ranks.Length], TalentCost);

    private bool RefundRanks(int[] next, int cost)
    {
        if (!ValidRanks(next) || !SpendGold(cost)) return false;
        _ranks = next;
        Skills.SetTalents(_ranks);
        return true;
    }
}
