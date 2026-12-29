using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public sealed record Appearance
{
    public int Body { get; init; }
    public int Skin { get; init; }
    public int Hair { get; init; }
    public int Color { get; init; }
    public int Face { get; init; }
    public int Beard { get; init; }
    public int Palette { get; init; }
    public int Trim { get; init; }
    public int Dye { get; init; }
    public int Jewel { get; init; }
    public Dictionary<GearSlot,string> Looks { get; init; }=new();
    public static readonly GearSlot[] Visible=[GearSlot.Main,GearSlot.Off,GearSlot.Helmet,GearSlot.Chest,
        GearSlot.Gloves,GearSlot.Boots,GearSlot.Belt,GearSlot.Amulet];
    internal static bool Fits(ItemDefinition actual,ItemDefinition look,GearSlot slot) =>
        actual.Category==look.Category && look.Slots.HasFlag(slot) && actual.Slots.HasFlag(slot) &&
        actual.Weapon?.Category==look.Weapon?.Category && actual.Weapon?.TwoHanded==look.Weapon?.TwoHanded &&
        actual.Weapon?.Behavior==look.Weapon?.Behavior &&
        actual.RequiresMain==look.RequiresMain;
    internal string? Resolve(Loadout gear,GearSlot slot)
    {
        if (gear.Worn(slot) is not {} item) return null;
        if (!Looks.TryGetValue(slot,out var id)) return item.Definition.Id;
        if (id=="hidden" && slot is not (GearSlot.Main or GearSlot.Off)) return null;
        foreach (var look in ItemCatalog.Items)
            if (look.Id==id && Fits(item.Definition,look,slot)) return id;
        return item.Definition.Id;
    }
    internal Appearance Change(GearSlot slot,string? id)
    {
        var next=this with { Looks=new(Looks) };
        if (id==null) next.Looks.Remove(slot);
        else next.Looks[slot]=id;
        return next;
    }
    internal bool Valid() => Looks!=null && Looks.All(p=>Visible.Contains(p.Key) && p.Value!=null && p.Value.Length<=80) &&
        new[]{Body,Skin,Hair,Color,Face,Beard,Palette,Dye,Trim,Jewel}.All(n=>n>=0 && n<4);
}

public sealed record Outfit(Guid Id,string Name,Appearance Style);

public sealed partial class Hero
{
    public Appearance Style { get; set; }=new();
    public List<Outfit> Outfits { get; init; }=new();
    internal void ValidateStyle()
    {
        if (Style?.Valid()!=true || Records==null || Outfits==null || Outfits.Count>6 ||
            Outfits.Any(o=>o==null || o.Id==Guid.Empty || string.IsNullOrWhiteSpace(o.Name) ||
                o.Name.Length>20 || o.Style?.Valid()!=true) || Outfits.Select(o=>o.Id).Distinct().Count()!=Outfits.Count)
            throw new InvalidDataException("Invalid wardrobe");
        Records.Validate();
    }
}
