using Godot;

// The arena clocks the whole pool. Only changed atlas frames cross the engine boundary.
public partial class HollowView : Sprite2D
{
    private Province? _faction;
    private string? _trait;
    private bool _rallied, _enraged;
    private string? _traits;
    private float _shieldFraction;
    private int _rankRow, _phase, _sheetRow, _releaseTick;
    private EnemyDefinition? _type;
    private long _owner=-1;
    private float _cooldown;
    private bool _winding;
    private Pattern? _tell;
    public override void _Draw()
    {
        if (_traits!=null)
        {
            float y=_rankRow==9 ? -72 : _rankRow==10 ? -64 : _trait!=null ? -59 : -43;
            DrawString(ThemeDB.FallbackFont,new(-65,y),_traits,HorizontalAlignment.Center,130,9,Colors.LightSkyBlue);
        }
        if (_enraged) DrawArc(new(0,-14),18,0,Mathf.Tau,24,Colors.OrangeRed,2);
        else if (_rallied) DrawArc(new(0,-14),18,0,Mathf.Tau,24,Colors.Orange,2);
        if (_shieldFraction>0)
        {
            DrawArc(new(0,-14),16,0,Mathf.Tau,24,Colors.LightSkyBlue,1.5f);
            float y = _rankRow==9 ? -68 : _rankRow==10 ? -59 : _trait!=null ? -55 : -39;
            DrawRect(new(-15,y,30,5),new Color("102333"));
            DrawRect(new(-14,y+1,28*_shieldFraction,3),Colors.LightSkyBlue);
        }
        if (_trait!=null) DrawString(ThemeDB.FallbackFont,new(-60,_rankRow==9 ? -51 : -39),_trait,HorizontalAlignment.Center,120,10,Colors.Wheat);
        if (_rankRow==9) DrawTextureRect(Art.Icon(23),new(-6,-48,12,12),false);
        if (_rankRow==10)
        {
            for (int i=0;i<_phase;i++)
                DrawRect(new(-4+i*5,-40,3,4),Colors.OrangeRed);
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

    internal static int SheetRow(in Enemy enemy)
    {
        var type=enemy.Type;
        if (type.Faction is not {} region) return Row(enemy);
        int role=Row(enemy)-4;
        if (role==6)
        {
            if (type.Name==Pinnacle.For(region.Id).Name) role=11;
            else if (type.Name==region.Captain || type.Name==region.Lieutenant) role=10;
        }
        else if (role!=5) role=type.Tactic switch {
            Tactic.Guard=>7, Tactic.Heal=>8, Tactic.Call or Tactic.Revive=>9, _=>role
        };
        return 11+12*region.Index+role;
    }

    private int _frame = -1;
    private bool _flash, _left;

    internal static float ShieldFraction(Combatant body)
    {
        int maximum = body.MaxBarrier + body.MaxShield;
        return maximum > 0 ? (float)(body.Barrier + body.Shield) / maximum : 0;
    }

    public void Present(in Enemy enemy, int tick, Pattern? tell, bool idle=false)
    {
        int row = Row(enemy);
        string? trait=row==9 || enemy.Type.Tactic is Tactic.Guard or Tactic.Heal or Tactic.Call ? enemy.Type.Name : null;
        float fraction=ShieldFraction(enemy.Body);
        bool rallied=enemy.RallyTime>0;
        if (_traits!=enemy.Traits || _enraged!=enemy.Enraged || _phase!=enemy.Phase || _rallied!=rallied || fraction!=_shieldFraction || _rankRow!=row || tell!=_tell || trait!=_trait || _faction!=enemy.Type.Faction)
        {
            _traits=enemy.Traits;
            _enraged=enemy.Enraged;
            _phase=enemy.Phase;
            _shieldFraction=fraction;
            _rallied=rallied;
            _trait=trait;
            _rankRow=row;
            _tell=tell;
            QueueRedraw();
        }
        int stride = tick + (int)(enemy.Id % 4);
        if (_owner!=enemy.Id || _frame<0 || !ReferenceEquals(_type,enemy.Type))
        {
            _type=enemy.Type;
            _owner=enemy.Id;
            _sheetRow=SheetRow(enemy);
            _cooldown=enemy.Cooldown;
            _winding=false;
            _releaseTick=-1;
            Scale = Vector2.One * SizeOf(row);
            ZIndex = row >= 9 ? Depth.Champion : Depth.Actor;
        }
        bool winding=enemy.Windup>0;
        if (!winding && (_winding || enemy.Cooldown>_cooldown)) _releaseTick=tick;
        _winding=winding;
        _cooldown=enemy.Cooldown;
        int pose=winding ? 3 : tick==_releaseTick ? 1 :
            enemy.Flash>0 || enemy.Body.SpeedFactor==0 ? 2 :
            Poses.EnemyFrame(row,stride,false,idle || enemy.State==EnemyState.Holding);
        int next = _sheetRow * 4 + pose;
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
