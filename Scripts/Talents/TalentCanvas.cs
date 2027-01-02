using Godot;
using System;
using System.Linq;

public partial class TalentCanvas : Control
{
    public Talent[] Nodes = [];
    public Hero Hero = null!;
    public Talent Selected = null!;
    public Action<Talent> Pick = null!;
    public Vector2 Offset;
    public float Zoom = 1;
    public string Root = "";
    private static readonly string[] Accents = ["efad62","72c8c3","c69dea","aecc77","80adff","e98986"];
    private Vector2 At(Talent n) => n.Position*Zoom+Offset;
    private static float Radius(Talent n) => n.Shape switch
    {
        NodeKind.Keystone => 34, NodeKind.Minor => 21, NodeKind.Notable => 29, _ => 26
    };
    public void Fit()
    {
        float min = Root.Length>0 ? -48 : Nodes.Min(n=>n.Position.Y)-72;
        float max = Nodes.Max(n=>n.Position.Y)+60;
        Zoom = Mathf.Min(Mathf.Min(1,(Size.Y-12)/(max-min)),(Size.X-96)/(2*Nodes.Max(n=>Math.Abs(n.Position.X))+1));
        Offset = Size/2-new Vector2(0,(max+min)*Zoom/2);
        QueueRedraw();
    }
    public override Control _MakeCustomTooltip(string text) => Ui.Tooltip(text,talent:true);

    public override string _GetTooltip(Vector2 atPosition)
    {
        var n = Nodes.FirstOrDefault(t=>At(t).DistanceTo(atPosition)<Radius(t)*Zoom+4);
        if (n == null) return "";
        return $"{n.Branch}   /   {n.Name}   •   {Hero.Rank(n.Id)}/{n.MaxRank}\n{n.Describe(1)} per rank\n{Hero.Lock(n) ?? "Available"}";
    }

    public override void _GuiInput(InputEvent input)
    {
        if (input is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Left))
        {
            Offset += motion.Relative;
            QueueRedraw();
        }
        if (input is not InputEventMouseButton { Pressed:true } m) return;
        if (m.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            float next = Mathf.Clamp(Zoom*(m.ButtonIndex==MouseButton.WheelUp ? 1.18f : .85f),.25f,2);
            Offset = m.Position + (Offset-m.Position)*(next/Zoom);
            Zoom = next;
            QueueRedraw();
        }
        else if (m.ButtonIndex == MouseButton.Left)
        {
            var node = Nodes.FirstOrDefault(n=>At(n).DistanceTo(m.Position)<Radius(n)*Zoom+4);
            if (node != null && node != Selected) Pick(node);
        }
    }

    public override void _Draw()
    {
        var branches = Nodes.Select(n=>n.Branch).Distinct().ToArray();
        Color Accent(Talent node) => new(Accents[Array.IndexOf(branches,node.Branch)%Accents.Length]);
        var root = Offset + new Vector2(0,8*Zoom);
        var path = new System.Collections.Generic.HashSet<string>();
        void Trace(Talent n)
        {
            if (path.Add(n.Id)) foreach (var id in n.Routes) Trace(TalentGraph.Nodes[id]);
        }
        Trace(Selected);
        foreach (var n in Nodes)
        {
            if (n.Kind == TreeKind.Path && n.Routes.Length == 0) DrawLine(root,At(n),new Color(Ui.Brass),2,true);
            foreach (string id in n.Routes)
            {
                var from = TalentGraph.Nodes[id];
                bool live = Hero.Rank(id)>0 && Hero.Rank(n.Id)>0;
                DrawLine(At(from),At(n),live ? new Color(Ui.Brass) : path.Contains(n.Id) ? Accent(n) : new Color("465060"),live ? 4 : 2,true);
            }
        }
        if (Root.Length>0)
        {
            DrawRect(new(root-new Vector2(115,16),new Vector2(230,32)),new Color("302621"));
            DrawString(ThemeDB.FallbackFont,root+new Vector2(-115,6),Root,HorizontalAlignment.Center,230,16,new Color(Ui.Brass));
        }
        foreach (var n in Nodes)
        {
            Vector2 p = At(n);
            float r = Radius(n)*Zoom;
            int rank = Hero.Rank(n.Id);
            bool locked = Hero.Lock(n)!=null && rank==0;
            var edge = rank>0 ? new Color(Ui.Brass) : locked ? new Color("626a78") : Accent(n);
            if (n==Selected) DrawArc(p,r+6,0,Mathf.Tau,48,Colors.White,2,true);
            if (n.Shape is NodeKind.Keystone or NodeKind.Notable)
            {
                float d = r*1.21f;
                DrawColoredPolygon([p+new Vector2(0,-d),p+new Vector2(d,0),p+new Vector2(0,d),p+new Vector2(-d,0)],edge);
            }
            DrawCircle(p,r,edge);
            DrawCircle(p,r-2,new Color(rank>0 ? "553922" : "0c111c"));
            if (n.Shape==NodeKind.Keystone) DrawArc(p,r-5,0,Mathf.Tau,40,edge,1,true);
            DrawTextureRect(Art.Icon(n.Icon),new(p-Vector2.One*r*.56f,Vector2.One*r*1.12f),false,locked ? Colors.Gray : Colors.White);
            if (n.Routes.Length==0)
                DrawString(ThemeDB.FallbackFont,p+new Vector2(-85,-r-7),n.Branch,HorizontalAlignment.Center,170,Zoom<.55f ? 11 : 14,Accent(n));
            if (Zoom<=.6f && rank>0 && n.MaxRank>1)
            {
                for (int i=0;i<n.MaxRank;i++)
                    DrawCircle(p+new Vector2(i*6-3,r+3),2,i<rank ? new Color(Ui.Brass) : Colors.DimGray);
            }
            if (Zoom>.6f && (rank>0 || n==Selected || Hero.Lock(n)?.StartsWith("Conflicts")==true))
                DrawString(ThemeDB.FallbackFont,p+new Vector2(-91,r+16),rank>0 ? $"{rank}/{n.MaxRank}" : n==Selected ? n.Name : "×",HorizontalAlignment.Center,182,13,edge);
        }
    }
}
