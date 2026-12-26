using Expedition;
using Godot;
using System;
using System.Linq;

public partial class MobViewTest : Node2D
{
    public override async void _Ready()
    {
        try
        {
            YSortEnabled = true;
            var fight = new Battle(new Journey(32, Route.Vigil), new Profile());
            fight.Enemies.Clear();
            foreach (var kind in Enum.GetValues<Kind>())
                fight.Enemies.Add(new Foe(new Vector2(180 + 150 * (int)kind, 250), kind, 20));

            var field = new FieldView { Fight = fight };
            AddChild(field);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            fight.Enemies.Add(new Foe(new Vector2(630, 250), Kind.Shade, 20));
            for (int i = 0; i < 3; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            var views = GetChildren().OfType<ShadeView>().ToArray();
            foreach (var enemy in fight.Enemies)
                if (views.Single(v => v.Enemy == enemy).Position != enemy.Point)
                    throw new InvalidOperationException("Missing or misplaced mob");

            if (DisplayServer.GetName() != "headless")
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using var pixels = GetViewport().GetTexture().GetImage();
                foreach (var enemy in fight.Enemies)
                {
                    var center = (Vector2I)(GetGlobalTransformWithCanvas() * enemy.Point);
                    int bright = 0;
                    for (int y = -60; y < -5; y++)
                    for (int x = -20; x <= 20; x++)
                    {
                        var c = pixels.GetPixel(center.X + x, center.Y + y);
                        if (c.G > .42f || c.R > .6f) bright++;
                    }
                    if (bright < 10) throw new InvalidOperationException($"Invisible {enemy.Kind} at {center}");
                }
                GD.Print("PASS rendered mob pixels");
            }
            GD.Print("PASS initial enemies and reinforcements");
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PushError(ex.ToString());
            GetTree().Quit(1);
        }
    }
}
