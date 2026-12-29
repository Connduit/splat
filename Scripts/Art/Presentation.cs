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

internal enum Motion { Idle, Move, Attack, Cast, Channel, Dodge, Block, Hit, Death, Special }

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
    // Forward actions use the existing attachments until dedicated keys arrive.
    internal static readonly Dictionary<Motion,Clip> Hero=new()
    {
        [Motion.Idle]=new([0,2],1.75f,true), [Motion.Move]=new([0,1,2,3],7,true),
        [Motion.Attack]=new([1,3,0],16), [Motion.Cast]=new([2,0],9),
        [Motion.Channel]=new([0,2],4,true), [Motion.Dodge]=new([1,2,3],12),
        [Motion.Block]=new([2,0],10), [Motion.Hit]=new([3,0],15),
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
    internal static EffectLook Status(StatusSystem active,long id) =>
        For(active.Has(id,"freeze") || active.Has(id,"chill") ? DamageType.Cold :
            active.Has(id,"poison") ? DamageType.Poison : active.Has(id,"burn") ? DamageType.Fire :
            active.Has(id,"judgment") ? DamageType.Holy : DamageType.Shadow);
}
