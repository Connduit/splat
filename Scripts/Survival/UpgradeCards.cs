using Godot;
using System;

public partial class SurvivalMode
{
    private void Cards()
    {
        var offer = Run.Choices;
        var grid = new GridContainer { Columns = Math.Min(3, offer.Count) };
        grid.AddThemeConstantOverride("h_separation", 14);
        grid.AddThemeConstantOverride("v_separation", 14);
        _menu.AddChild(grid);
        for (int i = 0; i < offer.Count; i++)
        {
            int index = i;
            var item = offer[i];
            var edge = ItemCatalog.Qualities[(int)item.Rarity].Color;
            var color = new Color(edge);
            var button = new Button { CustomMinimumSize = new(378, 254), FocusMode = Control.FocusModeEnum.None };
            Art.Dress(button);
            button.AddThemeStyleboxOverride("normal", Art.Frame("151e2c", edge));
            button.AddThemeStyleboxOverride("hover", Art.Frame("304048", edge));
            button.Pressed += () => Callable.From(() => Select(offer, index)).CallDeferred();
            grid.AddChild(button);

            void Line(string text, int y, int size, Color tint, int x = 18)
            {
                var label = new Label
                {
                    Text = text, Position = new(x, y), Size = new(360-x, 0),
                    AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = Control.MouseFilterEnum.Ignore
                };
                label.AddThemeFontSizeOverride("font_size", size);
                label.AddThemeColorOverride("font_color", tint);
                button.AddChild(label);
            }

            int glyph = item.Learn != null ? Art.Glyph(item.Learn.Id) : item.Id switch
            {
                "guard" or "ward" or "bastion" => 4,
                "life" or "regen" or "vigor" => 15,
                "move" or "haste" => 8,
                _ => item.Category == UpgradeCategory.Weapon ? 0 : 16
            };
            button.AddChild(new TextureRect
            {
                Texture = Art.Icon(glyph), Position = new(18,18), Size = new(48,48),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = Control.MouseFilterEnum.Ignore
            });
            string type = item.Category switch
            {
                UpgradeCategory.Learn => "Unlock skill",
                UpgradeCategory.Skill => "Improve skills",
                UpgradeCategory.Weapon => "Weapon",
                _ => "Character"
            };
            Line($"[{i+1}]   {item.Rarity}   •   {type}", 14, 15, color, 80);
            Line(item.Name, 36, 22, color, 80);
            Line(item.Description, 80, 16, Colors.White);
            int stacks = Run.Upgrades.Stacks(item);
            var tags = item.Learn?.Tags ?? item.Requires;
            Line($"{stacks} → {stacks+1} / {item.Limit}" + (tags == 0 ? "" : $"    {tags}"), 147, 14, Colors.LightSteelBlue);
            int y = 195;
            foreach (var rule in Run.Upgrades.Links)
            {
                int next = Run.Upgrades.Progress(rule, item);
                if (next <= Run.Upgrades.Progress(rule)) continue;
                Line(next == rule.Needed ? $"Unlocks {rule.Name}" : $"{rule.Name}    {next}/{rule.Needed}", y, 15, Colors.Aquamarine);
                y += 22;
            }
        }
    }
}
