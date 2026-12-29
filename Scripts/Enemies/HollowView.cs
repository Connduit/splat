using Godot;

// The arena clocks the whole pool. Only changed atlas frames cross the engine boundary.
public partial class HollowView : Sprite2D
{
    private Province? _faction;
    private string? _trait;
    private bool _protected, _rallied;
    private int _rankRow;
    private Pattern? _tell;
    public override void _Draw()
    {
        if (_rallied) DrawArc(new(0,-14),18,0,Mathf.Tau,24,Colors.Orange,2);
        if (_protected) DrawArc(new(0,-14),16,0,Mathf.Tau,24,Colors.LightSkyBlue,1.5f);
        if (_trait!=null) DrawString(ThemeDB.FallbackFont,new(-60,_rankRow==9 ? -51 : -39),_trait,HorizontalAlignment.Center,120,10,Colors.Wheat);
        if (_rankRow==9) DrawTextureRect(Art.Icon(23),new(-6,-48,12,12),false);
        if (_rankRow==10)
        {
            if (_faction==Province.Woods)
            {
                foreach (int sign in new[]{-1,1})
                {
                    DrawLine(new(5*sign,-30),new(13*sign,-43),Colors.MediumAquamarine,2);
                    DrawLine(new(10*sign,-38),new(16*sign,-39),Colors.MediumAquamarine,2);
                }
            }
            else if (_faction==Province.Depths)
                for (int i=-1;i<=1;i++) DrawRect(new(i*4-1,-22,2,7),Colors.OrangeRed);
            DrawArc(new(0,-20),16,-2.9f,-.25f,16,new Color("ffd481"),1);
            if (_tell is {} move)
                DrawTextureRect(Art.Icon(move switch { Pattern.Fan=>42, Pattern.Bolt=>35, Pattern.Mortar=>36, _=>32 }),new(-7,-52,14,14),false);
        }
    }

    internal static int Row(in Enemy enemy) => enemy.Type.Rank switch
    {
        EnemyRank.Guardian => 10, EnemyRank.Elite => 9, EnemyRank.Runner => 5,
        _ => enemy.Type.Role switch { Role.Archer => 7, Role.Mage => 8, Role.Heavy => 6, _ => 4 }
    };

    internal static float SizeOf(int row) => row switch { 10 => 3, 9 => 2, 6 => 1.5f, _ => 1 };

    private int _frame = -1;
    private bool _flash, _left;

    public void Present(in Enemy enemy, int tick, Pattern? tell)
    {
        int row = Row(enemy);
        string? trait=row==9 || enemy.Type.Tactic is Tactic.Guard or Tactic.Heal or Tactic.Call ? enemy.Type.Name : null;
        bool guarded=enemy.Body.Barrier>0 || enemy.Body.Shield>0;
        if (_rallied!=(enemy.RallyTime>0) || guarded!=_protected || _rankRow!=row || tell!=_tell || trait!=_trait || _faction!=enemy.Type.Faction)
        {
            _protected=guarded;
            _rallied=enemy.RallyTime>0;
            _trait=trait;
            _rankRow=row;
            _tell=tell;
            QueueRedraw();
        }
        int stride = tick + (int)(enemy.Id % 4);
        int pose = enemy.Windup > 0 || (row is 4 or 5 && enemy.Cooldown > .81f) ? 3 :
            enemy.State == EnemyState.Holding ? stride / 4 % 2 : (stride / (row == 5 ? 1 : 2)) % 3;
        if (_frame / 4 != row)
        {
            Scale = Vector2.One * SizeOf(row);
            ZIndex = row >= 9 ? 6 : 0;
        }
        int next = row * 4 + pose;
        if (_frame != next) Frame = _frame = next;
        bool flash = GameShell.Flashes && enemy.Flash > 0;
        if (_flash != flash || _faction!=enemy.Type.Faction)
        {
            _faction=enemy.Type.Faction;
            _flash = flash;
            Modulate = flash ? new Color(2, 2, 2) : _faction==null ? Colors.White : new Color(_faction.Tint);
        }
        if (enemy.Heading.X != 0 && _left != (enemy.Heading.X < 0))
        {
            _left = enemy.Heading.X < 0;
            FlipH = _left;
        }
    }
}
