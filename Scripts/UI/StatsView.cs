using Godot;
using System;
using static MenuStyle;

public partial class StatsView : Panel
{
    private readonly Label[] _attributes = new Label[3];
    private readonly Label[] _bonuses = new Label[3];
    private Label _resists = null!;
    private Label _progress = null!;
    private Label _values = null!;

    public void Bind(Player player, Action close, Action inventory, Action passives)
    {
        Name = "CharacterStats";
        Size = new(560, 660);
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        AddThemeStyleboxOverride("panel", Frame("15121c", "bd9058"));
        var hero = player.Character;
        Text(this, $"{hero.Name}   ·   {hero.Class}", 30, 24, 500, 24, "ffdcaa");
        _progress = Text(this, "", 30, 65, 500, 16, "c5b7bf");
        AttributeCard(0, "STR   Strength", "f49a87");
        AttributeCard(1, "DEX   Dexterity", "a7d39b");
        AttributeCard(2, "INT   Intelligence", "91bcfa");

        Text(this, "C O M B A T", 30, 258, 500, 15, "edc68e");
        var names = Text(this, "Health\nMana\nEnergy shield\nAccuracy rating\nEvasion rating\nPhysical / spell damage\nAttack / cast speed\nArmor\nMovement speed\nPassive points available",
            44, 295, 472, 15, "d7cad0");
        names.HorizontalAlignment = HorizontalAlignment.Left;
        _values = Text(this, "", 44, 295, 472, 15, "ffdcaa");
        _values.HorizontalAlignment = HorizontalAlignment.Right;
        names.AddThemeConstantOverride("line_spacing", 3);
        _values.AddThemeConstantOverride("line_spacing", 3);
        _resists = Text(this, "", 12, 548, 536, 15, "a6d8ed");
        _resists.TooltipText = "Damage resistance · capped at 75%";
        ShortcutButton(this, "Inventory", Command.Inventory, 30, 585, 160, inventory);
        ShortcutButton(this, "Skill Tree", Command.Passives, 201, 585, 178, passives);
        ShortcutButton(this, "Close", Command.Stats, 390, 585, 140, close);
    }

    private void AttributeCard(int index, string title, string color)
    {
        var card = new Panel { Position = new(30 + index * 171, 110), Size = new(158, 126) };
        card.AddThemeStyleboxOverride("panel", Frame("211d27", "53404a"));
        AddChild(card);
        Text(card, title, 0, 14, 158, 15, color);
        _attributes[index] = Text(card, "", 0, 37, 158, 32, "fff1da");
        _bonuses[index] = Text(card, "", 0, 77, 158, 13, color);
    }

    private static Label Text(Control parent, string text, int x, int y, int width, int size, string color)
    {
        var label = new Label { Text = text, Position = new(x,y), Size = new(width,0),
            HorizontalAlignment = HorizontalAlignment.Center, Modulate = new Color(color) };
        label.AddThemeFontSizeOverride("font_size", size);
        parent.AddChild(label);
        return label;
    }

    public void Refresh(Player player)
    {
        var build = player.Build;
        var stats = player.Stats;
        _attributes[0].Text = stats.Strength.ToString();
        _attributes[1].Text = stats.Dexterity.ToString();
        _attributes[2].Text = stats.Intelligence.ToString();
        _bonuses[0].Text = $"+{stats.BonusHealth} health\n+{stats.MeleePercent}% melee physical";
        _bonuses[1].Text = $"+{stats.ActionSpeed}% attack/cast speed\n+{stats.EvasionPercent}% evasion";
        _bonuses[2].Text = $"+{stats.BonusMana} mana\n+{stats.ShieldPercent}% energy shield";
        _resists.Text = $"Fire {build.Resistance(IncomingDamage.Fire)}%    Lightning {build.Resistance(IncomingDamage.Lightning)}%    Cold {build.Resistance(IncomingDamage.Cold)}%    Chaos {build.Resistance(IncomingDamage.Chaos)}%";
        _progress.Text = $"{build.Progress}     ·     {player.Character.Difficulty}";
        _values.Text = $"{player.Health.Current} / {player.Health.Maximum}\n{player.Mana.Current} / {player.Mana.Maximum}  ({player.Build.Skills.Reservation}% reserved)\n" +
            $"{player.ShieldText}\n{stats.Accuracy}   ·   {100 * (1 - stats.MissChance):0.00}% hit\n{build.Evasion}   ·   {100 * build.EvadeChance:0.00}% evade\n{build.PhysicalDamage} / {build.SpellDamage}\n{build.AttackRate}% / {build.CastRate}%\n{build.Armor}\n{player.MovementSpeed:0}\n{build.Points} skill {(build.ExpeditionMode ? "" : $"· {build.ClassPoints} class")}";
    }
}
