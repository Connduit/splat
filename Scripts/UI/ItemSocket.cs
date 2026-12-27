using Godot;

// Slots draw in a 48-unit coordinate system so the same art fits both racks.
public partial class ItemSocket : Button
{
    private static readonly Color Brass = new("d5a463");
    private Color MaterialTint => (Item?.Requirement ?? Item?.Attribute) is GearAttribute stat
        ? SupportGrid.Tint(stat) : new Color("9cadc2");
    private Gem? _gem;
    private static readonly Color Shadow = new("3b4053");
    public Gear? Item { get; private set; }
    public GearSlot? Placeholder { get; set; }
    public bool Preview { get; init; }
    private bool _equipped;
    private Control? _stack;
    public Orb? StackOrb { get; private set; }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        if (Disabled || (Item == null && _gem == null) || GetParent() is not InventoryView view || !view.CanDrag)
            return default;
        var preview = new ItemSocket { Size = new(58,58), Flat = true, Preview = true, MouseFilter = MouseFilterEnum.Ignore };
        if (_gem != null) preview.DisplayGem(_gem);
        else preview.Display(Item, false);
        SetDragPreview(preview);
        return this;
    }

    internal System.Action<Gear>? Stage { get; init; }

    private int SocketAt(Vector2 point)
    {
        // Forwarded pointer events can carry a different position than the system cursor.
        if (!new Rect2(Vector2.Zero, Size).HasPoint(point) && GetParent() is InventoryView view)
            point = GetGlobalTransformWithCanvas().AffineInverse() * view.Pointer;
        if (Item == null) return -1;
        // Honor a precise drop on an empty socket, otherwise fill the first gap.
        int first = -1;
        for (int i = 0; i < Item.SocketCount; i++)
        {
            if (Item.Sockets[i] != null) continue;
            if (point.DistanceTo(GemPosition(i)) <= 10) return i;
            if (first < 0) first = i;
        }
        return first;
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data)
    {
        if (data.VariantType != Variant.Type.Object) return false;
        if (data.AsGodotObject() is ItemSocket { _gem: Gem gem } from)
            return Item != null && GetParent() is InventoryView bag && from.GetParent() == bag
                && bag.CanSocket(Item, SocketAt(atPosition), gem);
        return data.AsGodotObject() is ItemSocket source && source.Item is Gear item &&
        (Stage != null ? source.Placeholder == null && source.GetParent() is InventoryView :
            GetParent() is InventoryView view && source.GetParent() == view && view.CanDrop(item, Placeholder));
    }

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        if (!_CanDropData(atPosition, data)) return;
        if (data.As<ItemSocket>()._gem is Gem gem)
        {
            GetParent<InventoryView>().SocketGem(Item!, SocketAt(atPosition), gem);
            return;
        }
        var gear = data.As<ItemSocket>().Item!;
        if (Stage != null) Stage(gear);
        else GetParent<InventoryView>().Drop(gear, Placeholder);
    }

    public void DisplayGem(Gem gem)
    {
        _gem = gem;
        Disabled = false;
        TooltipText = AccessibilityName = $"{gem.Name} · {gem.Attribute.ToString().ToUpperInvariant()} · {gem.Progress}\n" +
            (gem.Active is Skill active ? SkillBook.Info(active).Description : SkillBook.Description(gem.Modifier, gem.Level));
        _stack = new Control { Size = Size, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_stack);
        var icon = _stack;
        icon.Draw += () =>
        {
            var color = SupportGrid.Tint(gem.Attribute);
            icon.DrawSetTransform(Size / 2);
            icon.DrawCircle(Vector2.Zero, 22, color.Darkened(.75f));
            icon.DrawCircle(Vector2.Zero, 22, color, false, 2, true);
            if (gem.Active is Skill s) SkillSlot.DrawGlyph(icon, s, color);
            else SupportGrid.DrawGlyph(icon, gem.Modifier, color);
        };
    }

    internal static string StackName(Currency currency) => currency switch
    {
        Currency.Scroll => "Identification scroll",
        Currency.AlterationShard => "Alteration shard",
        Currency.ChaosShard => "Chaos shard",
        Currency.Gold or Currency.Iron or Currency.Dust => currency.ToString(),
        _ => $"{currency} orb"
    };

    public void DisplayStack(Currency currency, int count)
    {
        StackOrb = System.Enum.TryParse<Orb>(currency.ToString(), out var orb) ? orb : null;
        string name = StackName(currency);
        TooltipText = AccessibilityName = $"{name} ×{count}";
        if (currency is Currency.AlterationShard or Currency.ChaosShard)
            TooltipText += $"\n{CharacterBuild.ShardsPerOrb} matching shards automatically form one orb.";
        _stack = new Control { Size = Size, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_stack);
        float scale = Mathf.Min(1, (Size.Y - 10) / 40);
        var icon = MenuStyle.CurrencyIcon(_stack, currency, (int)(Size.X - 40 * scale) / 2, 1);
        icon.Scale = Vector2.One * scale;
        var label = new Label
        {
            Text = count.ToString(), Position = new(0, Size.Y - 21), Size = new(Size.X - 4, 20),
            HorizontalAlignment = HorizontalAlignment.Right, MouseFilter = MouseFilterEnum.Ignore
        };
        label.AddThemeFontSizeOverride("font_size", 14);
        label.AddThemeConstantOverride("outline_size", 5);
        _stack.AddChild(label);
    }

    public void Display(Gear? item, bool equipped)
    {
        if (_stack != null)
        {
            _stack.QueueFree();
            _stack = null;
            StackOrb = null;
            TooltipText = "";
        }
        _gem = null;
        Item = item;
        _equipped = equipped;
        Disabled = item == null;
        MouseDefaultCursorShape = Disabled ? CursorShape.Arrow : CursorShape.PointingHand;
        AccessibilityName = item?.Details ?? (Placeholder is GearSlot slot ? $"Empty {Crafting.Label(slot)}" : "Empty slot");
        QueueRedraw();
    }

    public Vector2 GemPosition(int index)
    {
        float inset = Size.X < 42 ? 6 : 10;
        return new(index % 2 == 0 ? inset : Size.X - inset,
            inset + index / 2 * (Size.Y - 2 * inset) / Mathf.Max(1, (Item!.SocketCount - 1) / 2));
    }

    public override void _Draw()
    {
        var tint = Item == null ? new Color("514639") : LootDrop.Tint(Item.Quality);
        var edge = !Disabled && (IsHovered() || HasFocus()) ? Colors.White : tint;
        var rect = new Rect2(Vector2.Zero, Size);
        DrawRect(rect, new Color("0b0c12"));
        DrawRect(rect.Grow(-3), new Color(tint, Disabled ? .04f : .1f));
        DrawRect(rect.Grow(-1), new Color(edge, Disabled ? .7f : .85f),  false, 1);
        DrawRect(rect.Grow(-4), new Color(edge,.14f), false);
        if (Placeholder == GearSlot.Offhand && Text == "2H")
        {
            DrawString(ThemeDB.FallbackFont, new(0, Size.Y/2 + 6), "2H", HorizontalAlignment.Center, Size.X, 18, Brass);
            return;
        }
        if (Item == null && Placeholder == null)
        {
            if (_stack == null) DrawCircle(Size/2, 2, tint);
            return;
        }

        float scale = (Mathf.Min(Size.X, Size.Y)-8)/56;
        DrawSetTransform(Size/2, 0, Vector2.One * scale);
        switch (Crafting.Base(Item?.Slot ?? Placeholder!.Value))
        {
            case GearSlot.Weapon:
                DrawSetTransform(Size/2, .65f, Vector2.One * scale);
                DrawWeapon(Item?.Weapon ?? WeaponType.Sword, Item?.TwoHanded == true);
                break;
            case GearSlot.Armor:
                if (Item?.Name == "Scout cloak")
                {
                    DrawColoredPolygon([new(-10,-12),new(0,-20),new(10,-12),new(19,19),new(-19,19)],MaterialTint);
                    DrawColoredPolygon([new(0,-12),new(10,17),new(-9,13)],Shadow);
                }
                else
                {
                    DrawColoredPolygon([new(-17,-15),new(17,-15),new(11,16),new(0,21),new(-11,16)],MaterialTint);
                    DrawColoredPolygon([new(0,-12),new(15,-12),new(11,16),new(0,21)],Shadow);
                    foreach (int d in new[] {-1,1})
                        DrawColoredPolygon([new(7*d,-19),new(18*d,-16),new(22*d,-5),new(11*d,-8)],Brass);
                    DrawPolyline([new(-12,6),new(0,11),new(12,6)],Brass,3,true);
                }
                DrawArc(new(0,-17),7,0,Mathf.Pi,16,Brass,3,true);
                DrawCircle(new(0,-6),3,new Color("992d40"));
                break;
            case GearSlot.Offhand:
                DrawColoredPolygon([new(-18,-19),new(18,-19),new(14,9),new(0,23),new(-14,9)],MaterialTint);
                DrawPolyline([new(-14,-13),new(0,16),new(14,-13)],Brass,4);
                break;
            case GearSlot.Helmet:
                DrawCircle(new(0,-3),18,MaterialTint);
                DrawRect(new Rect2(-16,-3,32,19),Shadow);
                DrawLine(new(-16,-1),new(16,-1),Brass,4);
                DrawLine(new(0,-15),new(0,18),Brass,5);
                break;
            case GearSlot.Gloves:
                DrawRect(new Rect2(-12,-5,24,23),MaterialTint);
                for (int i = -2; i <= 1; i++)
                    DrawLine(new(i*6+3,-4),new(i*6+3,-20+i*i),MaterialTint,5);
                DrawLine(new(-9,8),new(-20,-4),MaterialTint,6);
                DrawLine(new(-14,14),new(14,14),Brass,5);
                break;
            case GearSlot.Boots:
                DrawColoredPolygon([new(-12,-18),new(7,-18),new(3,4),new(19,12),new(19,18),new(-12,18)],MaterialTint);
                DrawLine(new(-14,-14),new(9,-14),Brass,5);
                break;
            case GearSlot.Belt:
                DrawRect(new Rect2(-23,-7,46,14),MaterialTint.Darkened(.35f));
                DrawRect(new Rect2(-10,-10,20,20),Brass,false,4);
                break;
            case GearSlot.Trinket:
                DrawColoredPolygon([new(0,-24),new(19,-4),new(0,24),new(-19,-4)],Brass);
                DrawColoredPolygon([new(0,-19),new(14,-4),new(0,18),new(-14,-4)],Shadow);
                DrawColoredPolygon([new(0,-14),new(10,-4),new(0,12),new(-10,-4)],MaterialTint);
                DrawLine(new(-6,-4),new(0,-11),Colors.White,2,true);
                break;
            case GearSlot.Ring:
                DrawArc(new(0,4),14,0,Mathf.Tau,32,Brass,4,true);
                DrawCircle(new(0,-11),7,MaterialTint);
                break;
            case GearSlot.Flask:
                DrawRect(new Rect2(-6,-17,12,16),MaterialTint);
                DrawCircle(new(0,6),15,MaterialTint);
                DrawCircle(new(0,6),12,new Color(Item?.Flask switch
                {
                    FlaskKind.Life => "c63842", FlaskKind.Mana => "337cef", _ => "9c5cd9"
                }));
                DrawLine(new(-8,-17),new(8,-17),Brass,5);
                break;
            case GearSlot.Charm:
                DrawPolyline([new(-15,-17),new(-10,-7),new(0,1),new(10,-7),new(15,-17)],Brass,2,true);
                if (Item?.Name == "Wolf tooth")
                    DrawColoredPolygon([new(-7,0),new(7,0),new(5,12),new(-6,22),new(-2,11)],Colors.Ivory);
                else
                {
                    DrawCircle(new(0,8),11,Brass);
                    DrawColoredPolygon([new(0,-2),new(8,8),new(0,18),new(-8,8)],
                        MaterialTint);
                    DrawLine(new(-4,8),new(0,3),Colors.Ivory,2,true);
                }
                break;
        }
        DrawSetTransform(Vector2.Zero);
        if (Item?.Dawnforged == true)
        {
            var sun = new Vector2(Size.X / 2, 6);
            DrawCircle(sun, 4, Brass);
            DrawLine(sun - new Vector2(9,0), sun + new Vector2(9,0), Brass, 1);
        }
        if (!Preview && Item == null) DrawRect(rect.Grow(-2), new Color("110d16ba"));
        if (Item is { Identified: false })
        {
            float radius = Mathf.Clamp(Mathf.Min(Size.X, Size.Y) * .17f, 7f, 11f);
            var center = new Vector2(Size.X - radius - 2, radius + 2);
            DrawCircle(center, radius, new Color("851e2c"), antialiased: true);
            DrawCircle(center, radius, new Color("ffbe87"), false, 1.2f, true);
            int fontSize = Mathf.RoundToInt(radius * 1.55f);
            DrawString(ThemeDB.FallbackFont, center + new Vector2(-radius, fontSize * .36f),
                "?", HorizontalAlignment.Center, radius * 2, fontSize, Colors.White);
        }
        if (!Preview && Item != null)
        {
            for (int i = 0; i < Item.SocketCount; i++)
            {
                if (Item.Sockets[i] is not Gem gem)
                {
                    if (Placeholder != null)
                    {
                        DrawCircle(GemPosition(i), 7, new Color("100e17"));
                        DrawCircle(GemPosition(i), 7, Brass, false, 1, true);
                    }
                    continue;
                }
                var center = GemPosition(i);
                var color = SupportGrid.Tint(gem.Attribute);
                DrawCircle(center, Size.X < 42 ? 6 : 9, new Color("0b0912"), antialiased: true);
                DrawCircle(center, Size.X < 42 ? 5 : 7, color, gem.Active != null, gem.Active != null ? -1 : 2, true);
                DrawCircle(center - new Vector2(2,2), 2, Colors.White);
            }
        }
        if (_equipped)
        {
            DrawColoredPolygon([new(0,0),new(20,0),new(0,20)],Brass);
            DrawPolyline([new(3,7),new(6,10),new(11,4)],Colors.Black,2,true);
        }
    }

    private void DrawWeapon(WeaponType type, bool heavy)
    {
        var wood = new Color("aa6941");
        var crystal = MaterialTint;
        if (type == WeaponType.Bow)
        {
            DrawPolyline([new(5,-26),new(-6,-18),new(-12,0),new(-6,18),new(5,26)],MaterialTint,4,true);
            DrawPolyline([new(5,-26),new(12,0),new(5,26)],Colors.Ivory,1.5f,true);
            DrawLine(new(14,0),new(-21,0),Brass,2,true);
            DrawColoredPolygon([new(-24,0),new(-15,-5),new(-15,5)],MaterialTint);
            return;
        }
        if (type == WeaponType.Claw)
        {
            DrawRect(new Rect2(-14,2,28,14),wood);
            DrawRect(new Rect2(-15,0,30,5),Brass);
            for (int x = -10; x <= 10; x += 10)
                DrawColoredPolygon([new(x-3,0),new(x-3,-15),new(x+4,-24),new(x+3,0)],MaterialTint);
            return;
        }
        DrawLine(new(0,heavy ? 25 : 21),new(0,-16),wood,heavy ? 6 : 4);
        DrawCircle(new(0,heavy ? 25 : 21),3,Brass);
        switch (type)
        {
            case WeaponType.Axe:
                DrawColoredPolygon([new(-16,-20),new(10,-15),new(7,-5),new(-16,1),new(-19,-9)],MaterialTint);
                DrawPolyline([new(-16,-20),new(-19,-9),new(-16,1)],Colors.Ivory,3,true);
                if (heavy) DrawColoredPolygon([new(0,-15),new(16,-20),new(19,-9),new(16,1),new(0,-5)],MaterialTint);
                DrawRect(new Rect2(-3,-18,6,16),Brass);
                break;
            case WeaponType.Mace:
                DrawCircle(new(0,-12),heavy ? 14 : 10,MaterialTint);
                for (int x = -6; x <= 6; x += 6)
                    DrawLine(new(x,-21),new(x,-3),Shadow,3,true);
                DrawLine(new(-10,-12),new(10,-12),Brass,4,true);
                break;
            case WeaponType.Sceptre:
                DrawColoredPolygon([new(-13,-21),new(-6,-15),new(0,-26),new(6,-15),new(13,-21),new(6,-5),new(-6,-5)],Brass);
                DrawCircle(new(0,-13),5,MaterialTint);
                break;
            case WeaponType.Staff:
                DrawArc(new(0,-14),11,-1,4.2f,24,Brass,4,true);
                DrawCircle(new(0,-14),6,crystal);
                break;
            case WeaponType.Wand:
                DrawLine(new(0,8),new(0,-13),Brass,3,true);
                DrawColoredPolygon([new(0,-26),new(6,-16),new(0,-8),new(-6,-16)],crystal);
                DrawCircle(new(0,-16),2,Colors.White);
                break;
            case WeaponType.Dagger:
                DrawColoredPolygon([new(-6,6),new(0,-17),new(6,6)],MaterialTint);
                DrawLine(new(0,6),new(0,-15),Colors.Ivory,2,true);
                DrawLine(new(-9,7),new(9,7),Brass,4,true);
                break;
            case WeaponType.Sword:
                int width = heavy ? 7 : 4;
                DrawColoredPolygon([new(-width,6),new(-width,-16),new(0,-26),new(width,-16),new(width,6)],MaterialTint);
                DrawLine(new(0,5),new(0,-23),Colors.Ivory,2,true);
                DrawLine(new(-12,6),new(12,6),Brass,4,true);
                break;
        }
    }
}
