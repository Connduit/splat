using Godot;

// A single screen-aligned pass over terrain. All actionable marks render above it.
public partial class Atmosphere : Node2D
{
    private ShaderMaterial? _veil;
    private float _strength=-1;
    private bool _still;
    public override void _Ready()
    {
        ZIndex=Depth.Haze;
        const string path="res://Art/Shaders/veil.gdshader";
        if (!ResourceLoader.Exists(path)) { Hide(); SetProcess(false); return; }
        _veil=new ShaderMaterial { Shader=GD.Load<Shader>(path) };
        _veil.SetShaderParameter("hue",GetParent() is Haven ? new Color("f0ae71") : new Color(GetParent<Crypt>().Region.Tint));
        Material=_veil;
        _Process(0);
    }

    public override void _Process(double delta)
    {
        float strength=GameShell.Veil*.5f;
        if (_strength!=strength || _still!=Ui.Reduced)
        {
            _strength=strength;
            _still=Ui.Reduced;
            Visible=strength>0;
            _veil!.SetShaderParameter("strength",strength);
            _veil.SetShaderParameter("drift",_still ? 0f : 1f);
        }
        if (Visible) Transform=GetCanvasTransform().AffineInverse();
    }

    public override void _Draw()=>DrawRect(GetViewportRect().Grow(64),Colors.White);
}
