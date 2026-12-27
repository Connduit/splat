using Godot;
using System;

public partial class ItemSlot : Button
{
    public Item? Item { get; init; }
    public Loadout? Gear { get; init; }

    public override Control _MakeCustomTooltip(string text)
    {
        if (Item is not { } current) return new Label { Text = text, Theme = Ui.Theme };
        var row = new HBoxContainer { Theme = Ui.Theme, MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation",Ui.Gap);
        void Card(Item item,string heading)
        {
            var panel = new PanelContainer();
            var frame = Art.Frame(Ui.Ink,LootView.Tint(item).ToHtml(false));
            frame.SetContentMarginAll(Ui.Gap);
            panel.AddThemeStyleboxOverride("panel",frame);
            row.AddChild(panel);
            var lines = new VBoxContainer();
            panel.AddChild(lines);
            void Line(string value,Color tint,int size)
            {
                var label = new Label { Text = value, Modulate = tint };
                label.AddThemeFontSizeOverride("font_size",size);
                lines.AddChild(label);
            }
            Line(heading,new Color(Ui.Muted),13);
            string[] details = InventoryView.Describe(item,Gear).Split('\n');
            for (int i = 0; i < details.Length; i++)
            {
                var value = details[i];
                Color tint = i < 2 ? LootView.Tint(item) :
                    value.StartsWith("Requires") && Gear != null && Gear.Level < item.Definition.RequiredLevel ||
                    value.StartsWith("At risk") || value.Contains('−') ? Colors.Salmon :
                    value.StartsWith("Protected") || value.StartsWith("Implicit") ? Colors.Aquamarine : Colors.White;
                Line(value,tint,i == 0 ? 19 : 14);
            }
        }
        Card(current,text);
        if (Gear != null)
            foreach (var slot in Enum.GetValues<GearSlot>())
                if (InventoryView.Fits(current,slot,Gear) && Gear.Worn(slot) is { } worn && worn != current)
                    Card(worn,"Equipped   •   "+slot);
        return row;
    }
}
