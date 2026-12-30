using Godot;
using System;
using System.Linq;

public partial class SurvivalMode
{
    private void Cards()
    {
        var offer = Run.Choices;
        var grid = new GridContainer { Columns = Math.Min(3, offer.Count) };
        grid.AddThemeConstantOverride("h_separation", 14);
        grid.AddThemeConstantOverride("v_separation", 14);
        _menu.AddChild(grid);
        Ui.Reveal(grid);
        for (int i = 0; i < offer.Count; i++)
        {
            int index = i;
            var item = offer[i];
            var edge = ItemCatalog.Qualities[(int)item.Rarity].Color;
            var color = new Color(edge);
            var button = new ItemSlot { CustomMinimumSize = new(378, 272), FocusMode = Control.FocusModeEnum.None };
            Art.Dress(button);
            button.AddThemeStyleboxOverride("normal", Art.Frame("151e2c", edge));
            button.AddThemeStyleboxOverride("hover", Art.Frame("304048", edge));
            button.Pressed += () => Callable.From(() => Select(offer, index)).CallDeferred();
            grid.AddChild(button);

            void Line(string text, int y, int size, Color tint, int x = 18)
            {
                var label = new Label
                {
                    AutowrapMode = TextServer.AutowrapMode.WordSmart,
                    MaxLinesVisible = y==84 ? 2 : 1, TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis, Text = text, Position = new(x, y), Size = new(360-x, 0), MouseFilter = Control.MouseFilterEnum.Ignore
                };
                label.AddThemeFontSizeOverride("font_size", size);
                label.AddThemeColorOverride("font_color", tint);
                button.AddChild(label);
            }

            int glyph = item.Id.StartsWith("rank-") ? Art.Glyph(item.Id[5..]) : item.Id switch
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
                UpgradeCategory.Skill => "Improve skills",
                UpgradeCategory.Weapon => "Weapon",
                _ => "Character"
            };
            Line($"[{i+1}]   {item.Rarity}   •   {type}", 14, 15, color, 80);
            Line(item.Name, 36, 22, color, 80);
            button.Draw += () =>
            {
                button.DrawLine(new(18,76),new(360,76),new Color(color,.5f));
                for (int n = 0; n < Math.Min(12,item.Limit); n++)
                    button.DrawRect(new(18+n*25,177,21,4), n < Run.Upgrades.Stacks(item) ? color :
                        n == Run.Upgrades.Stacks(item) ? new Color(color,.5f) : new Color("354150"));
            };
            Line(Run.Upgrades.Describe(item), 84, 15, Colors.White);
            int stacks = Run.Upgrades.Stacks(item);
            var stats=Actor.Body.BaseStats;
            string delta=item.Id switch
            {
                "life" or "reserve"=>$"Base HP  {stats.MaxHealth.Value:0} → {stats.MaxHealth.Value+item.Value:0}",
                "ward"=>$"Shield  {Actor.Body.MaxShield} → {Actor.Body.MaxShield+(int)item.Value}",
                "bastion"=>$"Base armor  {stats.Armor.Value:0} → {stats.Armor.Value+item.Value:0}",
                "crit"=>$"Base critical  {stats.CritChance.Value:P1} → {stats.CritChance.Value+item.Value:P1}",
                _=>""
            };
            if (delta!="" && item.Excludes==null && item.Prerequisite==null) Line(delta,154,13,new Color(Ui.Jade));
            button.TooltipText=$"{item.Name}  •  {item.Rarity}\n{Run.Upgrades.Describe(item)}\n";
            var tags = item.Requires;
            if (item.Id is "inscribe" or "shelter") Line("Once per 2.5s",134,14,Colors.LightSteelBlue);
            else Line($"{stacks} → {stacks+1} / {item.Limit}" + (tags == 0 ? "" : $"    {tags}"), 134, 14, Colors.LightSteelBlue);
            if (item.Prerequisite!=null || item.Excludes!=null)
            {
                string NameOf(string id) => Upgrade.Pool.First(u=>u.Id==id).Name;
                string needs=item.Prerequisite==null ? "" : "Needs "+NameOf(item.Prerequisite);
                string blocks=item.Excludes==null ? "" : "   Locks "+NameOf(item.Excludes);
                Line(needs+blocks,154,13,Colors.Wheat);
            }
            int y = 193;
            string targets=Run.Upgrades.Targets(item);
            if (delta!="") button.TooltipText+=delta+"\n";
            if (targets!="")
            {
                button.TooltipText+=targets+"\n";
                Line(targets.Length>36 ? targets[..33]+"…" : targets,y,14,Colors.Wheat);
                y+=24;
            }
            foreach (var rule in Run.Upgrades.Links)
            {
                int next = Run.Upgrades.Progress(rule, item);
                if (next <= Run.Upgrades.Progress(rule)) continue;
                button.TooltipText += Run.Upgrades.Explain(rule)+$"\nAfter pick   {next}/{rule.Needed}\n";
                if (y > 240) continue;
                Line(next == rule.Needed ? $"Unlocks {rule.Name}" : $"{rule.Name}    {next}/{rule.Needed}", y, 15, Colors.Aquamarine);
                y += 22;
            }
        }
    }
}
