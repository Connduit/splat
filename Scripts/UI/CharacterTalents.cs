using Godot;
using static MenuStyle;

public partial class CharacterPanel
{
    private readonly Control _talents = new() { Position = new(30, 122), Size = new(1160, 464) };
    private readonly Label[] _branches = new Label[Talent.Branches.Length];
    private readonly Button[] _talentButtons = new Button[Talent.All.Length];
    private bool ShowingTalents => Build.ExpeditionMode && !_classView;

    private void BuildTalents()
    {
        for (int branch = 0; branch < _branches.Length; branch++)
        {
            int x = branch * 390;
            var heading = _branches[branch] = Caption(_talents, "", 0);
            heading.Position = new(x, 0);
            heading.Size = new(380, 30);
            heading.Modulate = new Color(Accents[branch]);
            heading.AddThemeFontSizeOverride("font_size", 18);
            for (int row = 0; row < Talent.Rows; row++)
            {
                int index = branch * Talent.Rows + row;
                var button = ActionButton(_talents, $"Talent{index}", x, 39 + row * 60, 380, () =>
                {
                    if (Build.Train(index)) Refresh();
                });
                _talentButtons[index] = button;
                button.AddThemeFontSizeOverride("font_size", 14);
                button.GuiInput += input =>
                {
                    if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }) return;
                    if (Build.RefundTalent(index)) Refresh();
                    else _detail.Text = "Refunds require 1 gold and must preserve later tiers and gear requirements.";
                    button.AcceptEvent();
                };
            }
        }
    }

    private void RefreshTalents()
    {
        _refund.Text = $"Reset · {Build.TalentCost} gold";
        _points.Text = $"Talents    ·    {Build.Points} points available    ·    {Build.Funds} gold";
        _detail.Text = "Click to learn  ·  Right-click to refund for 1 gold  ·  Every 3 points in a branch unlock another tier";
        for (int branch = 0; branch < _branches.Length; branch++)
            _branches[branch].Text = $"{Talent.Branches[branch]}    ·    {Build.Spent(branch)} / {Talent.Rows * Talent.MaxRank}";
        for (int i = 0; i < Talent.All.Length; i++)
        {
            var talent = Talent.All[i];
            int branch = i / Talent.Rows;
            int rank = Build.Rank(i);
            var button = _talentButtons[i];
            bool unlocked = Build.Unlocked(i);
            string state = unlocked ? $"{rank} / {Talent.MaxRank}" : $"Requires {Build.Required(i)} points";
            button.Text = $"{talent.Name}     ·     {state}\n{talent.Bonus} per rank";
            button.Disabled = !unlocked || (Build.Points == 0 && rank == 0);
            button.TooltipText = unlocked ? $"{talent.Bonus} per rank" :
                $"Spend {Build.Required(i) - Build.Spent(branch)} more points in {Talent.Branches[branch]}.";
            button.AddThemeStyleboxOverride("normal", Frame(rank == 0 ? "211d27" : "383038",
                rank == Talent.MaxRank ? "ffcf75" : Accents[branch]));
            button.AddThemeStyleboxOverride("disabled", Frame("191720", "433b48"));
            button.AddThemeColorOverride("font_disabled_color", new Color("988fa1"));
            button.AddThemeColorOverride("font_color", new Color(rank == Talent.MaxRank ? "ffcf75" : "f3eae0"));
        }
    }
}
