using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public sealed class Mastery
{
    public const int Max = 10, Step = 100, RankCap = 3;
    public static readonly Passive[] Nodes = [
        new("life","Fortitude","+12 health",new(GearStat.Health,12)),
        new("armor","Iron skin","+8 armor",new(GearStat.Armor,8)),
        new("speed","March","+2% movement",new(GearStat.Speed,2)),
        new("mana","Reservoir","+4 resource capacity",new(GearStat.Mana,4)),
        new("reach","Scavenger","+10 pickup radius",new(GearStat.FindRadius,10)),
        new("duration","Continuity","+3% duration",new(GearStat.Duration,3))
    ];
    public int Experience { get; set; }
    public Dictionary<string, int> Ranks { get; set; } = new();
    [JsonIgnore] public int Level => Experience / Step;
    [JsonIgnore] public int Free => Level - Ranks.Values.Sum();
    public bool Valid(int level) => Experience >= 0 && Experience <= Max * Step &&
        (Experience == 0 || level == Hero.Rules.Cap) && Ranks != null &&
        Ranks.All(p => p.Value is > 0 and <= RankCap && Nodes.Any(n => n.Id == p.Key)) && Free >= 0;
    public bool Allocate(Passive node)
    {
        int rank = Ranks.GetValueOrDefault(node.Id);
        if (Free <= 0 || rank >= RankCap || !Nodes.Contains(node)) return false;
        Ranks[node.Id] = rank + 1;
        return true;
    }
}

public partial class GameShell
{
    private void Honours(Hero hero)
    {
        var m = hero.Mastery;
        var world = Account.World;
        var j = hero.Journey;
        Text(40, 91, $"Character mastery   {m.Level}/{Mastery.Max}    •    {m.Experience}/{Mastery.Max * Mastery.Step} XP    •    {m.Free} points", 22, Ui.Brass);
        Wrap(40, 139, 1120, $"Earn points from successful endgame runs at level {Hero.Rules.Cap}. Each choice has {Mastery.RankCap} ranks. Refund all for {hero.Price} gold per point.");
        int i = 0;
        foreach (var node in Mastery.Nodes)
        {
            int rank = m.Ranks.GetValueOrDefault(node.Id);
            Button(40, 205 + i++ * 56, 554, $"{node.Name}   {rank}/{Mastery.RankCap}     •     {node.Description}", () => Change(m.Allocate(node)),
                _mode == null && m.Free > 0 && rank < Mastery.RankCap);
        }
        int cost = (m.Level - m.Free) * hero.Price;
        Button(40, 560, 554, $"Refund mastery   /   {cost} gold", () => Confirm("Refund mastery?", $"Spend {cost} gold to return all mastery points.", () =>
        {
            Account.Pack.Collect(-cost, 0);
            m.Ranks.Clear();
            Change(true);
        }), _mode == null && m.Ranks.Count > 0 && Account.Pack.Gold >= cost);
        Ui.Surface(_panel, 625, 200, 600, 404);
        Text(646, 219, $"Account    •    {world.Renown}/900 renown", 22, Ui.Jade);
        Wrap(646, 267, 544, $"Every successful endgame run adds renown. Gain a build slot every 300, up to five per character. Available slots   {world.BuildLimit}.");
        Text(646, 348, "Personal bests", 20, Ui.Brass);
        Text(646, 390, $"Depth   {j.Depth}    •    Survival   {j.Seconds}s    •    Pinnacles   {j.Trials.Count}/2");
        Wrap(646, 445, 546, string.Join("    •    ", RouteCard.All.Select(r => $"{r.Name} T{j.Completed.GetValueOrDefault(r.Type)}")), Ui.Jade);
        Wrap(40, 644, 900, _message, Ui.Brass);
    }
}
