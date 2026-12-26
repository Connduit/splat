using Godot;

public partial class SkillSlot : Control
{
    public int Index { get; set; }
    public System.Action? Assigned { get; init; }
    public Player Player { get; init; } = null!;
    private Skill? _skill;
    private Support _link;
    private PassiveEffects? _effects;
    private int _revision;
    private int _damage;
    private int _tenths = -1;
    private bool _emptyMana;
    private static readonly Color Brass = new("deb379");

    public override void _GuiInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
        AcceptEvent();
        var book = Player.Build.Skills;
        if (book.Owned.Count == 0) return;
        var menu = new PopupMenu();
        AddChild(menu);
        foreach (var skill in SkillBook.SortedSkills)
            if ((!SkillBook.IsAura(skill) || book.UseSecondaryBar) && book.Source(skill) != null) menu.AddItem(SkillBook.Info(skill).Name, (int)skill);
        if (menu.ItemCount == 0)
        {
            menu.AddItem("Socket a skill gem first");
            menu.SetItemDisabled(0, true);
        }
        // Ctrl may be released while the popup is open.
        int target = Index;
        menu.IdPressed += id =>
        {
            book.Equip((Skill)id, target);
            Assigned?.Invoke();
        };
        menu.PopupHide += menu.QueueFree;
        menu.ResetSize();
        menu.Popup(new Rect2I((Vector2I)GetScreenPosition() - new Vector2I(0, menu.Size.Y), menu.Size));
    }

    public override void _Process(double delta)
    {
        var book = Player.Build.Skills;
        var next = book[Index];
        int damage = next.HasValue ? Player.Build.DamageFor(next.Value) : 0;
        int time = next is Skill skill ? Mathf.CeilToInt(book.Remaining(skill) * 10) : 0;
        bool low = next is Skill known && Player.Mana.Current < book.Effective(known).Mana;
        var link = next.HasValue ? book.Linked(next.Value) : Support.None;
        if (_revision == book.Revision && _effects == book.Effects && _skill == next && time == _tenths && low == _emptyMana && _link == link && _damage == damage) return;
        _revision = book.Revision;
        _effects = book.Effects;
        _link = link;
        _damage = damage;
        _tenths = time;
        _emptyMana = low;
        _skill = next;
        if (next is Skill selected)
        {
            var info = book.Effective(selected);
            if (SkillBook.IsAura(selected))
                TooltipText = $"{info.Name} · {(book.AuraEnabled(selected) ? "On" : "Off")}\n{info.Description}\nPress the bound key to toggle. Reserves 25% mana.";
            else TooltipText = $"{info.Name}   ·   {book.ActiveGem(selected)?.Progress}\n   {info.Mana} mana   ·   {info.Cooldown:0.##}s\n{info.Description}\n{book.Preview(selected, Player.Stats, _damage)}   ·   Support: {link}";
        }
        else TooltipText = "Click to assign a socketed skill.";
        QueueRedraw();
    }

    public override void _Draw()
    {
        var tint = _skill is Skill skill ? SupportGrid.Tint(SkillBook.AttributeOf(skill)) : Brass;
        DrawRect(new Rect2(0,0,62,56), new Color("15121c"));
        DrawRect(new Rect2(1,1,60,54), tint.Darkened(.35f), false);
        DrawCircle(new(31,21),17,new Color(tint,.13f));
        if (_skill is Skill aura && SkillBook.IsAura(aura))
        {
            bool enabled = Player.Build.Skills.AuraEnabled(aura);
            DrawCircle(new(51, 10), 4, enabled ? Colors.LightGreen : Colors.Gray);
            if (enabled) DrawRect(new Rect2(1,1,60,54), Colors.LightGreen, false, 2);
        }
        if (_link != Support.None)
            DrawString(ThemeDB.FallbackFont, new(46,15), System.Numerics.BitOperations.PopCount((uint)_link).ToString(), fontSize: 13, modulate: Brass);
        DrawSetTransform(new(31,21));
        DrawGlyph(this, _skill, tint);
        DrawSetTransform(Vector2.Zero);
        if (_tenths > 0 || _emptyMana)
        {
            DrawRect(new Rect2(1,1,60,38),new Color("100c18ce"));
            DrawString(ThemeDB.FallbackFont,new(0,26),_tenths > 0 ? $"{_tenths/10f:0.0}" : "Mana",
                HorizontalAlignment.Center,62,14,_tenths > 0 ? Colors.White : Colors.SkyBlue);
        }
        DrawRect(new Rect2(17,39,28,22),new Color("100e16"));
        DrawRect(new Rect2(17,39,28,22),Brass,false);
    }

    internal static void DrawGlyph(CanvasItem canvas, Skill? skill, Color tint)
    {
        switch (skill)
        {
            case Skill.IronWard or Skill.Windstep or Skill.Mindfire:
                canvas.DrawCircle(Vector2.Zero, 15, tint, false, 2, true);
                canvas.DrawCircle(Vector2.Zero, 10, tint, false, 1, true);
                canvas.DrawColoredPolygon([new(0,-8), new(5,0), new(0,8), new(-5,0)], tint);
                break;
            case Skill.Frost:
                for (int i = 0; i < 6; i++)
                {
                    var ray = Vector2.Up.Rotated(i*Mathf.Tau/6);
                    canvas.DrawLine(Vector2.Zero,ray*15,tint,2,true);
                    canvas.DrawLine(ray*8,ray*11+ray.Orthogonal()*4,tint,2,true);
                }
                break;
            case Skill.Lance:
                canvas.DrawColoredPolygon([new(8,-16),new(-11,2),new(-2,2),new(-7,16),new(11,-3),new(2,-3)],tint);
                break;
            case Skill.Frostbolt:
                canvas.DrawColoredPolygon([new(-13,13),new(-6,-5),new(13,-13),new(5,6)],tint);
                canvas.DrawLine(new(-11,11),new(11,-11),Colors.White,2,true);
                break;
            case Skill.Cleave:
                canvas.DrawArc(new(0,6),17,-2.9f,-.24f,24,tint,5,true);
                canvas.DrawLine(new(-11,12),new(9,-6),tint,3,true);
                break;
            case Skill.Stab:
                canvas.DrawColoredPolygon([new(-9,4),new(14,-14),new(-4,9)],tint);
                canvas.DrawLine(new(-12,0),new(0,12),Colors.White,2,true);
                canvas.DrawLine(new(-13,13),new(-6,6),tint,3,true);
                break;
            case Skill.Rain:
                for (int i = -1; i <= 1; i++)
                {
                    var tip = new Vector2(i*10,14-5*Mathf.Abs(i));
                    canvas.DrawLine(tip,tip+new Vector2(4,-22),tint,2,true);
                    canvas.DrawPolyline([tip+new Vector2(-3,-6),tip,tip+new Vector2(5,-5)],tint,2,true);
                }
                break;
            case Skill.Inferno:
                canvas.DrawColoredPolygon([new(-11,6),new(-8,-7),new(-3,-1),new(2,-16),new(11,4),new(7,12),new(-5,13)],tint);
                canvas.DrawCircle(new(0,7),5,Colors.Ivory);
                break;
            default:
                canvas.DrawLine(new(-10,0),new(10,0),tint,skill == null ? 2 : 6);
                canvas.DrawLine(new(0,-10),new(0,10),tint,skill == null ? 2 : 6);
                break;
        }
    }
}
