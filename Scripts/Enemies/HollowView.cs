using Godot;

// The arena clocks the whole pool. Only changed atlas frames cross the engine boundary.
public partial class HollowView : Sprite2D
{
    private int _healthWidth;
    private int _rankRow;
    private Pattern? _tell;
    public override void _Draw()
    {
        if (_rankRow==9) DrawTextureRect(Art.Icon(23),new(-6,-48,12,12),false);
        if (_rankRow==10)
        {
            DrawArc(new(0,-20),16,-2.9f,-.25f,16,new Color("ffd481"),1);
            if (_tell is {} move)
                DrawTextureRect(Art.Icon(move switch { Pattern.Fan=>42, Pattern.Bolt=>35, Pattern.Mortar=>36, _=>32 }),new(-7,-52,14,14),false);
        }
        if (_healthWidth == 0) return;
        DrawRect(new(-12,-39,24,4),new Color("130f17"));
        DrawRect(new(-11,-38,_healthWidth,2),new Color("e45656"));
    }

    private int _frame = -1;
    private bool _flash, _left;

    public void Present(in Enemy enemy, int tick, Pattern? tell)
    {
        var body = enemy.Body;
        int width = body.Dead || body.Health >= body.Maximum ? 0 :
            Mathf.Clamp(Mathf.RoundToInt(22f*body.Health/body.Maximum),1,21);
        if (width != _healthWidth)
        {
            _healthWidth = width;
            QueueRedraw();
        }
        int row = enemy.Type.Rank switch
        {
            EnemyRank.Guardian => 10,
            EnemyRank.Elite => 9,
            EnemyRank.Runner => 5,
            _ => enemy.Type.Role switch { Role.Archer => 7, Role.Mage => 8, Role.Heavy => 6, _ => 4 }
        };
        if (_rankRow!=row || tell!=_tell)
        {
            _rankRow=row;
            _tell=tell;
            QueueRedraw();
        }
        int stride = tick + (int)(enemy.Id % 4);
        int pose = enemy.Windup > 0 || (row is 4 or 5 && enemy.Cooldown > .81f) ? 3 :
            enemy.State == EnemyState.Holding ? stride / 4 % 2 : (stride / (row == 5 ? 1 : 2)) % 3;
        if (_frame / 4 != row)
        {
            Scale = Vector2.One * (row switch { 10 => 3, 9 => 2, 6 => 1.5f, _ => 1 });
            ZIndex = row >= 9 ? 6 : 0;
        }
        int next = row * 4 + pose;
        if (_frame != next) Frame = _frame = next;
        bool flash = GameShell.Flashes && enemy.Flash > 0;
        if (_flash != flash)
        {
            _flash = flash;
            Modulate = flash ? new Color(2, 2, 2) : Colors.White;
        }
        if (enemy.Heading.X != 0 && _left != (enemy.Heading.X < 0))
        {
            _left = enemy.Heading.X < 0;
            FlipH = _left;
        }
    }
}
