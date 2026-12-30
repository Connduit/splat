using Godot;
using System;
using System.Collections.Generic;

// World Z only. Equipment stays in the owning draw pass, relative to the hand pivot.
internal static class Depth
{
    internal const int Terrain=-5, Decor=-4, Haze=-3, Shadows=-1, Actor=0, Pickup=1,
        Loot=2, Portal=3, Ability=4, Effects=5, Champion=6, Player=7, Indicator=8, Hazard=9, Danger=10;
    internal const int Hud=22;
}

internal enum Motion { Idle, Move, Attack, Cast, Channel, Dodge, Block, Hit, Death, Sprint, Heavy, Interact, Stagger, Special }

internal readonly record struct Clip(int[] Frames,float Fps,bool Loop=false)
{
    internal int Sample(float seconds)
    {
        int frame=Math.Max(0,(int)(seconds*Fps));
        return Frames[Loop ? frame%Frames.Length : Math.Min(frame,Frames.Length-1)];
    }
}

internal static class Poses
{
    internal static readonly Dictionary<Motion,Clip> Hero=new()
    {
        [Motion.Idle]=new([0,2],1.75f,true), [Motion.Move]=new([0,1,2,3],7,true),
        [Motion.Attack]=new([1,3,0],16), [Motion.Cast]=new([2,0],9),
        [Motion.Channel]=new([0,2],4,true), [Motion.Dodge]=new([1,2,3],12),
        [Motion.Block]=new([2,0],10), [Motion.Hit]=new([3,0],15),
        [Motion.Sprint]=new([0,1,2,3],11,true), [Motion.Heavy]=new([1,2,3,0],13),
        [Motion.Interact]=new([2,1,0],10), [Motion.Stagger]=new([3,2,0],10),
        [Motion.Death]=new([0],1), [Motion.Special]=new([2,3,0],12)
    };
    internal static int Direction(Vector2 aim) => Mathf.Abs(aim.X)>Mathf.Abs(aim.Y)
        ? aim.X>0 ? 1 : 3 : aim.Y>0 ? 0 : 2;
    internal static int Torso(string? id) =>
        id?.StartsWith("heavy",StringComparison.Ordinal)==true ? 2 :
        id?.StartsWith("medium",StringComparison.Ordinal)==true ? 1 : 0;
    internal static Vector2 Hand(float side,float bob,float cast) => new(side*18,-18+bob-cast*25);
    internal static int EnemyFrame(int row,int stride,bool attacking,bool holding) =>
        attacking ? 3 : holding ? stride/4%2 : stride/(row==5 ? 1 : 2)%3;
    internal static Color Flash(bool active,Color normal,Color flash) =>
        GameShell.Flashes && active ? flash : normal;
    internal static void Shadow(CanvasItem view,Vector2 foot,float radius)
    {
        view.DrawSetTransform(foot,0,new(1,.42f));
        view.DrawCircle(default,radius,new Color("080618ae"));
        view.DrawSetTransform(default);
    }
}

internal readonly record struct EffectLook(Color Tint,int Stamp,float Size,float Duration,float Intensity,int Detail)
{
    internal static readonly Dictionary<DamageType,EffectLook> All=new()
    {
        [DamageType.Physical]=new(new("ffe0ac"),1,24,.22f,.85f,1),
        [DamageType.Fire]=new(new("ff7537"),0,29,.35f,1,1),
        [DamageType.Cold]=new(new("8ff6ff"),7,24,.32f,.9f,1),
        [DamageType.Lightning]=new(new("a4cfff"),2,27,.18f,1,2),
        [DamageType.Poison]=new(new("a8dc50"),0,19,.44f,.8f,1),
        [DamageType.Shadow]=new(new("ad77db"),3,28,.42f,.8f,2),
        [DamageType.Holy]=new(new("ffdb71"),3,22,.36f,1,1),
        [DamageType.Arcane]=new(new("9894ff"),7,30,.30f,.95f,2)
    };
    internal static EffectLook For(DamageType type)=>All.TryGetValue(type,out var look) ? look : All[DamageType.Physical];
    internal static DamageType Status(StatusSystem active,long id) =>
        active.Has(id,"freeze") || active.Has(id,"chill") ? DamageType.Cold :
        active.Has(id,"poison") ? DamageType.Poison : active.Has(id,"burn") ? DamageType.Fire :
        active.Has(id,"stagger") ? DamageType.Physical : active.Has(id,"shock") ? DamageType.Lightning :
        active.Has(id,"judgment") ? DamageType.Holy : DamageType.Shadow;

    internal static void Sigil(CanvasItem view,DamageType type,Vector2 at,float size,float time,float alpha=1)
    {
        var look=For(type);
        int frame=Ui.Reduced || GameShell.Effects==0 ? 0 : (int)(time*3/look.Duration)&3;
        view.DrawTextureRectRegion(Art.Sigils,new(at-Vector2.One*size/2,Vector2.One*size),
            new(24*(int)type,24*frame,24,24),new Color(look.Tint,alpha));
    }
}
internal enum Grip { Slash, Sweep, Stab, Chop, Crush, Thrust, Draw, Shoot, Flick, Staff, Guard, Focus, Back, Knot }

internal readonly record struct Relic(int Cell, Grip Grip)
{
    private static readonly Dictionary<string,Relic> Held=new()
    {
        ["sword"]=new(0,Grip.Slash), ["oath"]=new(0,Grip.Slash), ["greatsword"]=new(1,Grip.Sweep),
        ["dagger"]=new(2,Grip.Stab), ["rapier"]=new(3,Grip.Stab), ["axe"]=new(4,Grip.Chop),
        ["greataxe"]=new(5,Grip.Chop), ["mace"]=new(6,Grip.Crush), ["hammer"]=new(7,Grip.Crush),
        ["maul"]=new(8,Grip.Crush), ["spear"]=new(9,Grip.Thrust), ["polearm"]=new(10,Grip.Thrust),
        ["halberd"]=new(11,Grip.Sweep), ["pike"]=new(12,Grip.Thrust), ["bow"]=new(13,Grip.Draw),
        ["crossbow"]=new(14,Grip.Shoot), ["wand"]=new(15,Grip.Flick), ["staff"]=new(16,Grip.Staff),
        ["scepter"]=new(17,Grip.Crush), ["shield"]=new(18,Grip.Guard), ["tower"]=new(19,Grip.Guard),
        ["orb"]=new(20,Grip.Focus), ["book"]=new(21,Grip.Focus), ["quiver"]=new(22,Grip.Back),
        ["guard"]=new(23,Grip.Knot)
    };
    internal static Relic For(string id)
    {
        int split=id.IndexOf('/');
        return Held.GetValueOrDefault(split<0 ? id : id[..split],new Relic(-1,Grip.Stab));
    }

    internal (float Turn,float Reach) Gesture(float power,float lift,float brace) => Grip switch
    {
        Grip.Slash => (1.75f*power,10*power), Grip.Sweep => (2.45f*power,14*power),
        Grip.Chop => (1.95f*power,8*power), Grip.Crush => (1.55f*power,13*power),
        Grip.Stab => (1.2f*power,19*power), Grip.Thrust => (1.3f*power,27*power),
        Grip.Draw => (0,10*power), Grip.Shoot => (0,-7*power),
        Grip.Flick => (.8f*(power+lift),6*power), Grip.Staff => (1.1f*power-.45f*lift,8*power),
        Grip.Guard => (0,12*brace), _ => (0,0)
    };
}
