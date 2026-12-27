using Godot;

public partial class HollowView : Sprite2D
{
    private EnemyRank _rank;
    private Role _role;
    private bool _flash;
    public void Present(in Enemy enemy)
    {
        var rank = enemy.Type.Rank;
        var role = enemy.Type.Role;
        bool flash = GameShell.Flashes && enemy.Flash > 0;
        if (_rank == rank && _role == role && flash == _flash) return;
        _role = role;
        _flash = flash;
        QueueRedraw();
        _rank = rank;
        Modulate = flash ? new Color(2,2,2) : rank switch
        {
            EnemyRank.Runner => Colors.LightSkyBlue,
            EnemyRank.Elite => Colors.Gold,
            EnemyRank.Guardian => Colors.Tomato,
            _ => role switch { Role.Mage => Colors.Plum, Role.Archer => Colors.PaleGreen, Role.Heavy => Colors.SandyBrown, _ => Colors.White }
        };
        Scale = Vector2.One * (rank switch { EnemyRank.Guardian => 2.4f, EnemyRank.Elite => 1.4f, EnemyRank.Runner => .84f, _ => role == Role.Heavy ? 1.25f : 1 });
    }

    public override void _Draw()
    {
        if (_rank is EnemyRank.Guardian or EnemyRank.Elite)
            DrawPolyline([new(-8,-28),new(-6,-22),new(6,-22),new(8,-28)], Colors.White, 3);
        else if (_role == Role.Archer)
            DrawArc(new(10,-10),10,-1.4f,1.4f,8,Colors.White,3);
        else if (_role == Role.Mage)
            DrawCircle(new(0,-32),5,Colors.White);
        else if (_role == Role.Heavy)
            DrawRect(new(-16,-17,32,7),Colors.White);
    }

    // Rasterize the old Hollow silhouette once for all Y-sorted sprites.
    public static Texture2D CreateTexture()
    {
        using var image = new Image();
        image.LoadSvgFromString("""
            <svg xmlns="http://www.w3.org/2000/svg" width="26" height="34">
              <ellipse cx="13" cy="27" rx="12" ry="6" fill="#080610" opacity=".72"/>
              <path d="M3 27 L6 10 H20 L23 27 L16 24 L13 27 L9 24 Z" fill="#47616a"/>
              <circle cx="13" cy="8" r="7" fill="#c4c4ad"/>
              <g fill="#ff693d" stroke="#201525" stroke-width="1.5">
                <circle cx="10" cy="9" r="2"/><circle cx="16" cy="9" r="2"/>
              </g>
            </svg>
            """);
        return ImageTexture.CreateFromImage(image);
    }
}
