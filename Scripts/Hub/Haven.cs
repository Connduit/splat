using Godot;

public enum Service { None, Gate, Stash, Merchant, Forge, Training, Skills, Paths, Talents, Debug }

public partial class Haven : Crypt
{
    public BattleHud Hud { get; private set; } = null!;

    public void RefreshLoadout()
    {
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
        ("Dungeon gate", Service.Gate, new(105, 175)),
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
                _ => 20
            };
            Art.Glow(this, station.Position, new Color("ff98407a"), 210);
            marker.Draw += () =>
            {
                var color = station.Page == Service.Gate ? Colors.Aquamarine : Colors.Wheat;
                if (station.Page is Service.Merchant or Service.Forge)
                {
                    bool smith = station.Page == Service.Forge;
                    marker.DrawCircle(new(0,-6),20,new Color("05091088"));
                    marker.DrawTextureRectRegion(Art.Actors,new(-32,-66,64,80),
                        new(0,smith ? 240 : 280,32,40),smith ? new Color("ffc18b") : new Color("8affdd"));
                    marker.DrawTextureRect(Art.Icon(glyph),new(12,-33,30,30),false);
                }
                else
                {
                    marker.DrawCircle(Vector2.Zero, 30, new Color("161c30"));
                    marker.DrawArc(Vector2.Zero, 30, 0, Mathf.Tau, 36, color, 2);
                    marker.DrawTextureRect(Art.Icon(glyph), new(-24, -24, 48, 48), false);
                    marker.DrawArc(default, 34, -2.8f, -.35f, 18, color, 2);
                }
                int top = station.Page is Service.Merchant or Service.Forge ? -96 : -65;
                marker.DrawRect(new Rect2(-67, top, 134, 26), new Color("101628ed"));
                marker.DrawString(ThemeDB.FallbackFont, new(-66, top+19), station.Name,
                    HorizontalAlignment.Center, 132, 15, color);
            };
            AddChild(marker);
        }
    }
}
