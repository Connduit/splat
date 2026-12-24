using Godot;
using System;
using static MenuStyle;

public partial class StatsView : Panel
{
    private Label _progress = null!;
    private Label _values = null!;

    public void Bind(Player player, Action close, Action inventory, Action passives)
    {
        Name = "CharacterStats";
        Size = new(560, 570);
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        AddThemeStyleboxOverride("panel", Frame("15121c", "bd9058"));
        var hero = player.Character;
        var stats = hero.Stats;
        Text(this, $"{hero.Name}   ·   {hero.Class}", 30, 24, 500, 24, "ffdcaa");
        _progress = Text(this, "", 30, 65, 500, 16, "c5b7bf");
        AttributeCard(30, "STR   Strength", stats.Strength, $"+{stats.BonusHealth} health", "f49a87");
        AttributeCard(201, "DEX   Dexterity", stats.Dexterity, $"+{stats.BonusSpeed} speed", "a7d39b");
        AttributeCard(372, "INT   Intelligence", stats.Intelligence, $"+{stats.BonusMana} mana", "91bcfa");

        Text(this, "C O M B A T", 30, 258, 500, 15, "edc68e");
        var names = Text(this, $"Health\nMana\n{player.Attack.Name} damage\nArmor\nMovement speed\nPassive points available",
            44, 295, 472, 17, "d7cad0");
        names.HorizontalAlignment = HorizontalAlignment.Left;
        _values = Text(this, "", 44, 295, 472, 17, "ffdcaa");
        _values.HorizontalAlignment = HorizontalAlignment.Right;
        names.AddThemeConstantOverride("line_spacing", 7);
        _values.AddThemeConstantOverride("line_spacing", 7);
        ActionButton(this, "Inventory   [I]", 30, 490, 160, inventory);
        ActionButton(this, "Passive Tree   [P]", 201, 490, 178, passives);
        ActionButton(this, "Close   [C]", 390, 490, 140, close);
    }

    private void AttributeCard(int x, string title, int value, string bonus, string color)
    {
        var card = new Panel { Position = new(x, 110), Size = new(158, 126) };
        card.AddThemeStyleboxOverride("panel", Frame("211d27", "53404a"));
        AddChild(card);
        Text(card, title, 0, 14, 158, 15, color);
        Text(card, value.ToString(), 0, 37, 158, 32, "fff1da");
        Text(card, bonus, 0, 89, 158, 15, color);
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
        _progress.Text = $"Level {build.Level}     ·     {build.Experience} / {build.NextLevel} XP     ·     {player.Character.Difficulty}";
        _values.Text = $"{player.Health.Current} / {player.Health.Maximum}\n{player.Mana.Current} / {player.Mana.Maximum}\n" +
            $"{build.Damage}\n{build.Armor}\n{player.MovementSpeed:0}\n{build.Points}";
    }
}
