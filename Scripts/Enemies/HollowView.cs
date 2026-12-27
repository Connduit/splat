using Godot;

// The arena clocks the whole pool. Only changed atlas frames cross the engine boundary.
public partial class HollowView : Sprite2D
{
    private int _frame = -1;
    private bool _flash, _left;

    public void Present(in Enemy enemy, int tick)
    {
        int row = enemy.Type.Rank switch
        {
            EnemyRank.Guardian => 10,
            EnemyRank.Elite => 9,
            EnemyRank.Runner => 5,
            _ => enemy.Type.Role switch { Role.Archer => 7, Role.Mage => 8, Role.Heavy => 6, _ => 4 }
        };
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
