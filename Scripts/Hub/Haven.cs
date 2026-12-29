using Godot;

public enum Service { None, Stylist, Archive, Range, Alchemist, Gate, Contracts, Honours, Builds, Stash, Merchant, Forge, Training, Skills, Paths, Talents, Debug }

public partial class Haven : Crypt
{
    public BattleHud Hud { get; private set; } = null!;

    public void RefreshLoadout()
    {
        EndPractice();
        var actor = Actor;
        actor.Body.ClearWard();
        actor.Body.SetGear(actor.Gear.Bonuses());
        actor.Body.Restore();
        // Resolve the same starting pools and talents as a run without ticking combat.
        var enemies = new EnemySimulation(1,Bounds);
        var combat = new CombatSystem(enemies,Bounds,actor.Body);
        var skills = new SkillSystem(enemies,combat,actor.Body,actor.Gear.Character!.CreateSlots());
        skills.Configure(actor.Gear);
        Hud ??= BattleHud.Attach(this,actor,skills);
        Hud.Skills = skills;
        Hud.QueueRedraw();
    }

    public Player Actor => GetNode<Player>("Player");
    public static readonly (string Name, Service Page, Vector2 Position)[] Stations =
    [
        ("Stylist", Service.Stylist, new(-350,5)),
        ("Archivist", Service.Archive, new(-126,-92)),
        ("Alchemist", Service.Alchemist, new(126,-92)),
        ("Builds", Service.Builds, new(-100,205)),
        ("Training Range", Service.Range, new(0,-212)),
        ("Gate  ·  G", Service.Gate, new(105, 175)),
        ("Stash", Service.Stash, new(-175, 85)),
        ("Merchant", Service.Merchant, new(175, 85)),
        ("Blacksmith", Service.Forge, new(345, 5))
    ];

    public Service Nearest()
    {
        float range = 90 * 90;
        var nearest = Service.None;
        foreach (var station in Stations)
        {
            float distance = Actor.Position.DistanceSquaredTo(station.Position);
            if (distance > range) continue;
            nearest = station.Page;
            range = distance;
        }
        return nearest;
    }

    public override void _Ready()
    {
        base._Ready();
        foreach (var station in Stations)
        {
            var marker = new Node2D { Position = station.Position };
            int glyph = station.Page switch
            {
                Service.Gate => 23,
                Service.Stash => 21,
                Service.Merchant => 17,
                Service.Forge => 22,
                Service.Alchemist => Art.Glyph("orb"),
                Service.Stylist => Art.Glyph("helm"),
                Service.Archive => Art.Glyph("book"),
                _ => 20
            };
            Art.Glow(this, station.Position, new Color("ff98407a"), 210);
            int job=station.Page switch {
                Service.Stylist=>0, Service.Archive=>1, Service.Alchemist=>2,
                Service.Merchant=>3, Service.Forge=>4, Service.Gate=>5, _=>-1
            };
            if (job>=0)
            {
                var timer=new Timer { WaitTime=.24,Autostart=true };
                marker.AddChild(timer);
                timer.Timeout+=marker.QueueRedraw;
            }
            marker.Draw += () =>
            {
                marker.DrawSetTransform(default,0,new(1,.47f));
                marker.DrawArc(default,86,0,Mathf.Tau,64,new Color("dbb97d66"),2);
                marker.DrawArc(default,79,.2f,2.9f,24,new Color("dbb97d88"),2);
                marker.DrawSetTransform(default);
                var color = station.Page == Service.Gate ? Colors.Aquamarine : Colors.Wheat;
                if (station.Page is Service.Merchant or Service.Forge or Service.Stylist or Service.Archive or Service.Alchemist)
                {
                    bool smith = station.Page == Service.Forge;
                    var hue=station.Page switch {
                        Service.Alchemist=>"a7f4ba", Service.Stylist=>"edbaff", Service.Archive=>"9fbcfa",
                        Service.Forge=>"ffdbb0", _=>"ffdfa4" };
                    marker.DrawSetTransform(new(35,-3),0);
                    marker.DrawRect(new(-36,-91,72,19),new Color(hue).Darkened(.55f));
                    marker.DrawLine(new(-36,-91),new(36,-91),Colors.Wheat,2);
                    Art.Prop(marker,smith ? 1 : 0,default,118);
                    marker.DrawSetTransform(default);
                    marker.DrawCircle(new(0,-6),20,new Color("05091088"));
                }
                else
                {
                    if (station.Page==Service.Range)
                    {
                        marker.DrawRect(new(-5,-32,10,42),new Color("9f6038"));
                        foreach (int r in new[]{25,18,10})
                            marker.DrawCircle(new(0,-31),r,new Color(r==18 ? "edd2a0" : "9e362b"));
                    }
                    else if (station.Page==Service.Builds)
                        marker.DrawTextureRect(Art.Icon(Art.Glyph("book")),new(-32,-53,64,64),false);
                    else Art.Prop(marker,station.Page==Service.Gate ? 3 : 2,new(0,20),88);
                }
                if (job>=0)
                {
                    bool near=Actor.Position.DistanceSquaredTo(station.Position)<=8100;
                    int frame=near ? 3 : (int)(Time.GetTicksMsec()/240+(ulong)job)%8;
                    if (frame>3) frame%=2;
                    marker.DrawTextureRectRegion(Art.Actors,new(job==5 ? 24 : -32,-66,64,80),
                        new(frame*32,(83+job)*40,32,40));
                }
                int top = station.Page is Service.Merchant or Service.Forge or Service.Stylist or Service.Archive or Service.Alchemist ? -126 : -80;
                marker.DrawRect(new Rect2(-67, top, 134, 26), new Color("101628ed"));
                marker.DrawString(ThemeDB.FallbackFont, new(-66, top+19), station.Name,
                    HorizontalAlignment.Center, 132, 15, color);
            };
            AddChild(marker);
        }
    }
}
