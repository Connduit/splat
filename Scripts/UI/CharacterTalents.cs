using Godot;
using static MenuStyle;

public partial class CharacterPanel
{
    private readonly Control _talents = new() { Position = new(29, 120), Size = new(1162, 464) };
    private readonly Button[] _talentButtons = new Button[Talent.Branches.Length * Talent.Width];
    private bool ShowingTalents => Build.ExpeditionMode;

    private void BuildTalents()
    {
        _talents.Show();
        var titleLabel = Caption(_treePanel, "SKILL TREE", 34);
        titleLabel.Position = new(256, 34);
        titleLabel.Size = new(210, 32);
        titleLabel.AddThemeFontSizeOverride("font_size", 20);
        _points = Caption(_treePanel, "", 84);
        _refund = ActionButton(_treePanel, "ResetTalents", 918, 24, 134, () =>
        {
            if (Build.ResetTalents()) Refresh();
            else _detail.Text = "Not enough gold to reset talents.";
        });
        _refund.AddThemeFontSizeOverride("font_size", 14);
        for (int b = 0; b < Talent.Branches.Length; b++)
        {
            var branch = Talent.Branches[b];
            var info = SkillBook.Info(branch.Skill);
            var tint = new Color(info.Color);
            int x = b * 166;
            int root = b * Talent.Width;
            var title = Caption(_talents, info.Name, 55);
            title.Position = new(x, 55);
            title.Size = new(158, 25);
            title.Modulate = tint;
            title.AddThemeFontSizeOverride("font_size", 16);
            _talents.Draw += () =>
            {
                var center = new Vector2(x + 79, 29);
                _talents.DrawCircle(center, 23, tint.Darkened(.8f));
                _talents.DrawArc(center, 23, 0, Mathf.Tau, 40, tint, 2, true);
                _talents.DrawSetTransform(center);
                SkillSlot.DrawGlyph(_talents, branch.Skill, tint);
                _talents.DrawSetTransform(Vector2.Zero);
                for (int side = 0; side < 2; side++)
                {
                    float mid = x + 38 + side * 82;
                    var edge = Build.Rank(root + 1 + side) > 0 ? tint : new Color("574d5a");
                    _talents.DrawLine(new(x+79,165), new(mid,215), Build.Rank(root) > 0 ? tint : edge, 3, true);
                    _talents.DrawLine(new(mid,295), new(x+79,350), edge, 3, true);
                }
            };
            NodeButton(root, x, 95, 158, 72, "Power", "+8% damage");
            NodeButton(root+1, x, 212, 76, 84, "Haste", "−5% CD");
            NodeButton(root+2, x+82, 212, 76, 84, "Focus", "−10% MP");
            NodeButton(root+3, x, 347, 158, 88, branch.Name, branch.Bonus);
        }
    }

    private void NodeButton(int index, int x, int y, int width, int height, string name, string bonus)
    {
        var button = ActionButton(_talents, $"Talent{index}", x, y, width, () =>
        {
            if (Build.Train(index)) Refresh();
        });
        _talentButtons[index] = button;
        button.Size = new(width, height);
        button.AddThemeFontSizeOverride("font_size", width < 100 ? 12 : 14);
        button.AccessibilityName = $"{name}\n{bonus}";
        button.TooltipText = bonus.Replace("CD", "cooldown").Replace("MP", "mana cost") + " per rank";
        button.GuiInput += input =>
        {
            if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }) return;
            if (Build.RefundTalent(index)) Refresh();
            else _detail.Text = "Refunds cost 1 gold and must leave a path to each learned talent.";
            button.AcceptEvent();
        };
    }

    private void RefreshTalents()
    {
        _stats.Text = "Talents improve socketed skills. Buy skill gems from Mara and manage them with the Gems panel.";
        _refund.Text = $"Reset · {Build.TalentCost} gold";
        _points.Text = $"Skill talents    ·    {Build.Points} points available    ·    {Build.Funds} gold";
        _detail.Text = "Start with any skill. Spend one rank to open each path. Click to train or right-click to refund for 1 gold.";
        for (int i = 0; i < _talentButtons.Length; i++)
        {
            var button = _talentButtons[i];
            int rank = Build.Rank(i);
            bool open = Build.Unlocked(i);
            var tint = SkillBook.Info(Talent.Branches[i / Talent.Width].Skill).Color;
            button.Text = button.AccessibilityName + "\n" + (open ? $"{rank} / {Talent.MaxRank}" : "Locked");
            button.Disabled = !open || (Build.Points == 0 && rank == 0);
            button.AddThemeStyleboxOverride("normal", Frame(rank == 0 ? "211d27" : "383038",
                rank == Talent.MaxRank ? "ffcf75" : tint));
            button.AddThemeStyleboxOverride("disabled", Frame("191720", "433b48"));
            button.AddThemeColorOverride("font_disabled_color", new Color("988fa1"));
            button.AddThemeColorOverride("font_color", new Color(rank == Talent.MaxRank ? "ffcf75" : "f3eae0"));
        }
        _talents.QueueRedraw();
    }
}
