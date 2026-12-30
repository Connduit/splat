using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// One checked upload per sheet. Use imported textures in exports and source PNGs
// on a fresh editor checkout where the import cache may not exist yet.
internal sealed record Sheet(string File,int Width,int Height,bool Shared=false)
{
    internal string Path=>"res://Art/"+File+".png";
    internal bool Missing { get; private set; }
    internal Texture2D Load()
    {
        if (!OS.HasFeature("editor"))
        {
            if (ResourceLoader.Exists(Path) && GD.Load<Texture2D>(Path) is {} texture &&
                texture.GetWidth()==Width && texture.GetHeight()==Height) return texture;
        }
        else if (FileAccess.FileExists(Path))
        {
            using var source=new Image();
            if (source.LoadPngFromBuffer(FileAccess.GetFileAsBytes(Path))==Error.Ok &&
                source.GetWidth()==Width && source.GetHeight()==Height)
                return ImageTexture.CreateFromImage(source);
        }
        Missing=true;
        GD.PushWarning($"Missing or invalid {Path}, expected {Width} × {Height}");
        using var fallback=Image.CreateEmpty(Width,Height,false,Image.Format.Rgba8);
        if (File is not ("halo" or "wardrobe"))
            for (int y=0;y<Height;y+=8)
                for (int x=0;x<Width;x+=8)
                    if ((x+y)%16==0) fallback.FillRect(new(x,y,8,8),new Color("ec5799"));
        return ImageTexture.CreateFromImage(fallback);
    }
}

internal static class Sheets
{
    internal static readonly Sheet Light=new("halo",64,64), Body=new("vestments",128,960,true),
        Gear=new("wardrobe",128,3840,true), Actors=new("procession",128,3560,true),
        Props=new("cloister",512,64,true), Tiles=new("slate",256,64,true),
        Relics=new("relics",192,192,true), Insignia=new("UI/insignia",192,24),
        Provinces=new("Environments/provinces",512,448), Threshold=new("Environments/threshold",224,144),
        Links=new("UI/links",192,24), Sigils=new("sigils",192,96), Armory=new("armory",256,120), Sparks=new("sparks",192,24,true);
    internal static readonly Sheet[] All=[Light,Body,Gear,Actors,Props,Tiles,Relics,Insignia,Sparks,Threshold,Armory,Provinces,Sigils,Links];
    internal static readonly Dictionary<string,int> Classes=new()
    {
        ["warrior"]=0, ["mage"]=1, ["rogue"]=2, ["ranger"]=3, ["necromancer"]=4, ["paladin"]=5
    };
    internal static readonly Dictionary<string,int> Icons=new()
    {
        ["ring"]=60, ["staff"]=61, ["sword"]=62, ["shield"]=63,
        ["fireball"]=64, ["cleave"]=65, ["skeleton"]=66, ["nova"]=67
    };
    internal static Rect2 VaultTile(int index)=>new(index is >=0 and <4 ? index*64 : 0,32,24,24);

    internal static IEnumerable<string> Audit()
    {
        _=Art.Icon(0);
        foreach (var sheet in All)
        {
            if (sheet.Missing) yield return sheet.Path;
            if (sheet.Shared) GD.Print("Shared art / partial coverage   "+sheet.Path);
        }
        foreach (string path in new[]{"res://Art/ember.gdshader","res://Art/Shaders/veil.gdshader"})
            if (!ResourceLoader.Exists(path) || GD.Load<Shader>(path)==null) yield return "Invalid shader "+path;
        if (Classes.Values.Distinct().Count()!=Classes.Count) yield return "Duplicate class row";
        foreach (var c in Calling.All)
            if (!Classes.TryGetValue(c.Id,out int row) || row<0 || (row+1)*160>Body.Height)
                yield return "Missing class row "+c.Id;
        foreach (var id in ItemCatalog.Items.Select(d=>d.Id).Concat(SkillCatalog.All.Select(s=>s.Id)))
            if (Art.Glyph(id)==8) yield return "Fallback icon "+id;
        foreach (var item in ItemCatalog.Items)
            if ((item.Slots & (GearSlot.Main | GearSlot.Off))!=0 && Relic.For(item.Id).Cell is <0 or >=24)
                yield return "Missing held art "+item.Id;
        foreach (var (id,index) in Icons)
            if (index<60 || index>=60+Insignia.Width/24 || !ItemCatalog.Items.Any(i=>i.Id==id) &&
                !SkillCatalog.All.Any(s=>s.Id==id)) yield return "Invalid icon "+id;
        foreach (var state in Enum.GetValues<Motion>())
            if (!Poses.Hero.TryGetValue(state,out var clip) || clip.Frames.Length==0 ||
                clip.Fps<=0 || clip.Frames.Any(n=>n<0 || n>=4)) yield return "Bad clip "+state;
        foreach (var state in Poses.Hero.Keys)
            if (!Enum.IsDefined(state)) yield return "Unknown animation "+state;
        foreach (var type in Enum.GetValues<DamageType>())
            if (!EffectLook.All.TryGetValue(type,out var look) || look.Stamp<0 ||
                look.Stamp>=Sparks.Width/24 || look.Duration<=0 || look.Size<=0)
                yield return "Invalid effect "+type;
        int distinct=SkillCatalog.All.Select(s=>Art.Glyph(s.Id)).Distinct().Count();
        GD.Print($"Glyph coverage   {SkillCatalog.All.Count} skills / {distinct} distinct cells, "+
            $"{ItemCatalog.Items.Count} bases / {ItemCatalog.Items.Select(d=>Art.Glyph(d.Id)).Distinct().Count()} distinct cells");
        GD.Print($"RGBA8 base level {All.Sum(s=>s.Width*s.Height*4)} bytes");
    }
}
