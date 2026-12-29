using Godot;

public partial class GameShell
{
    private int _targets=1,_resistance;
    private void RangeMenu()
    {
        Ui.Surface(_panel,260,122,760,472);
        Text(300,162,"Training Grounds",28,Ui.Brass);
        Text(300,230,"Targets",16,Ui.Jade);
        foreach (int count in new[]{1,3,5})
            Button(490+(count/2)*164,218,150,count==1 ? "Single" : count+" targets",()=>{ _targets=count; Render(); },selected:_targets==count);
        Text(300,306,"Defenses",16,Ui.Jade);
        string[] labels=["Neutral","100 armor","50% magic"];
        for (int i=0;i<labels.Length;i++)
        {
            int value=i;
            Button(490+i*164,294,150,labels[i],()=>{ _resistance=value; Render(); },selected:i==value);
        }
        Wrap(300,378,680,$"Use your current weapons and skills against stationary targets. No rewards or career records. {Binding("interact")} reopens setup. Esc ends practice.");
        Button(300,500,260,"Return",Resume);
        Ui.Primary(Button(596,500,380,"Begin Practice",()=>{ Resume(); _haven!.Practice(_targets,_resistance); }));
    }
}

public partial class Haven
{
    private Node2D? _range;
    private EnemySimulation? _dummies;
    private CombatSystem? _practice;
    private Label? _report;
    private double _refresh;
    internal long SampleDamage=>_practice?.Dealt ?? 0;
    internal bool Practicing=>_range!=null;

    private void EndPractice()
    {
        if (_range==null) return;
        Hud.Skills.Clear();
        Actor.Body.SpeedFactor=1;
        RemoveChild(_range);
        _range.QueueFree();
        _range=null;
        _practice=null;
        _dummies=null;
        _report=null;
    }

    internal void Practice(int count,int defense)
    {
        RefreshLoadout();
        var actor=Actor;
        actor.Position=new(0,-374);
        var enemies=_dummies=new EnemySimulation(count,Bounds);
        var combat=_practice=new CombatSystem(enemies,Bounds,actor.Body);
        var skills=new SkillSystem(enemies,combat,actor.Body,actor.Gear.Character!.CreateSlots()){Training=false};
        skills.Configure(actor.Gear);
        Hud.Skills=skills;
        combat.Meter=skills.Resource.Meter=skills.Triggers.Meter=new CombatMeter();
        var stage=_range=new Node2D();
        AddChild(stage);
        var dummy=new EnemyDefinition("Training effigy",0,10000000,0,Experience:0);
        for (int i=0;i<count;i++)
            enemies.TrySpawn(dummy,new((i-count/2)*48,-462),actor.Position);
        float resist=defense==2 ? .5f : 0;
        foreach (var e in enemies.Active)
            e.Body.UpdateStats(dummy.Stats with { Armor=defense==1 ? 100 : 0,Fire=resist,Cold=resist,Lightning=resist,Poison=resist });
        stage.Draw+=()=>{
            foreach (var e in enemies.Active)
            {
                var p=e.Position;
                stage.DrawCircle(p,22,new Color("090e18ab"));
                stage.DrawRect(new(p+new Vector2(-4,-48),new(8,50)),new Color("865839"));
                stage.DrawRect(new(p+new Vector2(-20,-32),new(40,7)),new Color("d8a660"));
                foreach (int radius in new[]{16,11,6})
                    stage.DrawCircle(p+new Vector2(0,-32),radius,new Color(radius==11 ? "eaca8a" : "90352c"));
            }
        };
        var view=new CombatView();
        view.Bind(combat);
        stage.AddChild(view);
        actor.GetNode<Adventurer>("Adventurer").Bind(combat,skills);
        skills.Ring+=view.Ring;
        skills.Reposition+=p=>actor.Position=p;
        var debug=new CanvasLayer { Visible=false };
        stage.AddChild(debug);
        var effects=new SkillView();
        effects.Bind(skills,debug);
        stage.AddChild(effects);
        effects.SetProcessUnhandledInput(false);
        var layer=new CanvasLayer { Layer=6 };
        stage.AddChild(layer);
        _report=new Label { Position=new(762,24),Size=new(493,160),MouseFilter=Control.MouseFilterEnum.Ignore };
        _report.AddThemeFontSizeOverride("font_size",14);
        _report.AddThemeStyleboxOverride("normal",Art.Frame("101722ea"));
        layer.AddChild(_report);
        _refresh=0;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_practice==null) return;
        var actor=Actor;
        var skills=Hud.Skills;
        var meter=_practice.Meter!;
        meter.Tick(delta,skills.Statuses.Count>0);
        skills.Step(actor.Position,actor.Facing,actor.SkillRequests,(float)delta);
        _practice.Step(new(actor.Position,actor.Facing,actor.Attacking),actor.Gear.Main,(float)delta,false);
        skills.Triggers.Flush((float)delta);
        foreach (var e in _dummies!.Active) e.Body.Restore();
        _refresh-=delta;
        if (_refresh>0) return;
        _refresh=.25;
        _report!.Text=$"   PRACTICE     /     {GameShell.Binding("interact")}  Setup      Esc  Finish\n   "+meter.PracticeReport();
        if (actor.Position.DistanceTo(new(0,-462))>300) RefreshLoadout();
    }
}
