using Godot;

public partial class GameShell
{
    private int _targets=1,_resistance;
    private void RangeMenu()
    {
        Ui.Window(_panel,604,322,.94f);
        Ui.PanelTitle(_panel,24,556,"Training Range",Art.Glyph("bow"));
        Ui.Caption(_panel,304,29,276,"No rewards or career records",15,Ui.Muted,HorizontalAlignment.Right);

        Text(24,102,"Targets",17,Ui.Paper);
        Text(24,156,"Defense",17,Ui.Paper);
        string[] defenses=["None","100 armor","50% resist"];
        for (int i=0;i<3;i++)
        {
            int value=i, count=2*i+1, x=144+i*148;
            Button(x,94,140,count==1 ? "1 target" : $"{count} targets",
                ()=>{ _targets=count; Render(); },selected:_targets==count);
            var defense=Button(x,148,140,defenses[i],
                ()=>{ _resistance=value; Render(); },selected:_resistance==value);
            if (value==2) defense.TooltipText="50% resistance to fire, cold, lightning and poison.";
        }
        Ui.Caption(_panel,24,204,556,_resistance switch {
            1=>"Each target has 100 armor against physical damage.",
            2=>"Targets resist 50% of fire, cold, lightning and poison damage.",
            _=>"Test your current loadout against stationary, undefended targets."
        },16,Ui.Jade);
        Ui.Rule(_panel,24,242,556);
        Text(24,265,$"{Binding("interact")}   Setup     ·     Esc   End practice",15,Ui.Muted);
        Button(308,256,108,"Return",Resume);
        Ui.Primary(Button(426,256,154,"Begin Practice",()=>{ Resume(); _haven!.Practice(_targets,_resistance); }));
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
