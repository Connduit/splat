using Godot;
using System;
using System.Linq;

public partial class GameShell
{
    private static readonly string[] Actions = ["move_up","move_left","move_down","move_right","dodge",
        "skill_1","skill_2","skill_3","skill_4","attack","inventory","character","skills","passives","debug_hud"];
    private static readonly Key[] WindowKeys = [Key.I, Key.U, Key.J, Key.C, Key.Slash, Key.Period, Key.Apostrophe, Key.Minus, Key.Y, Key.Key0];
    private bool _windowKeys;

    private static bool Occupied(Key code, string? except) =>
        Actions.Any(action => action != except && InputMap.ActionGetEvents(action)
            .Any(e => e is InputEventKey k && (k.PhysicalKeycode == code || k.Keycode == code)));

    public static bool Shortcut(InputEventKey key, string action)
    {
        if (key.CtrlPressed || key.AltPressed || key.ShiftPressed) return false;
        var binding = (InputEventKey)InputMap.ActionGetEvents(action)[0];
        return (key.PhysicalKeycode == Key.None ? key.Keycode : key.PhysicalKeycode) == binding.PhysicalKeycode;
    }

    private static readonly Vector2I[] Sizes = [new(960, 540), new(1280, 720), new(1600, 900), new(1920, 1080)];
    private string? _capture;
    public static bool Lighting = true;
    public static bool Numbers = true, Flashes = true;
    public static float Shake = 1, Opacity = 1, CameraScale = 1;
    public static int Effects = 64;

    private int Option(string name, int fallback, int max) =>
        Math.Clamp((int)_preferences.GetValue("options", name, fallback), 0, max);

    private void ApplyOptions(bool display)
    {
        Lighting = Option("Atmospheric light", 1, 1) > 0;
        Numbers = Option("Damage numbers", 1, 1) > 0;
        Flashes = Option("Hit flashes", 1, 1) > 0;
        Shake = Option("Screen shake", 1, 2) * .5f;
        Effects = Option("Particles", 1, 2) * 64;
        Opacity = (1 + Option("Effect opacity", 2, 3)) * .25f;
        CameraScale = .75f + Option("Camera zoom", 1, 5) * .25f;
        Engine.MaxFps = new[] { 0, 60, 90, 120, 144 }[Option("FPS limit", 1, 4)];
        Sound.SetVolumes(Option("Master", 4, 5), Option("Music", 2, 5), Option("Effects", 4, 5),
            Option("Ambient", 2, 5), Option("UI", 3, 5));
        if (display && DisplayServer.GetName() != "headless")
        {
            var window = GetWindow();
            window.Mode = Option("Fullscreen", 0, 1) == 1 ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
            if (window.Mode == Window.ModeEnum.Windowed && _preferences.HasSectionKey("options", "Resolution"))
                window.Size = Sizes[Option("Resolution", 2, 3)];
        }
        InputMap.LoadFromProjectSettings();
        foreach (string action in Actions)
        {
            var code = (Key)(long)_preferences.GetValue("keys", action, 0L);
            // Older profiles could use slash for combat before the debug action existed.
            if (action == "debug_hud" && code == Key.None && Occupied(Key.Slash, action))
                code = WindowKeys.First(k => !Occupied(k, action));
            if (code == Key.None) continue;
            InputMap.ActionEraseEvents(action);
            InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = code });
        }
    }

    public static string Binding(string action)
    {
        var first = InputMap.ActionGetEvents(action)[0];
        return first is InputEventKey key ? OS.GetKeycodeString(key.PhysicalKeycode) : "LMB";
    }

    private void Capture(InputEventKey key)
    {
        GetViewport().SetInputAsHandled();
        var code = key.PhysicalKeycode;
        if (code != Key.Escape)
        {
            // Keep interface and debug shortcuts available.
            if (_windowKeys)
            {
                if (!WindowKeys.Contains(code)) return;
            }
            else if (code is not (Key.W or Key.A or Key.S or Key.D or Key.Z or Key.X or Key.V or Key.B or
                Key.Space or Key.Left or Key.Right or Key.Up or Key.Down or Key.Slash or Key.Period or
                Key.Apostrophe or Key.Minus or Key.Y)) return;
            if (code == Key.B && _capture!.StartsWith("move_", StringComparison.Ordinal)) return;
            if (Occupied(code, _capture)) return;
            _preferences.SetValue("keys", _capture!, (long)code);
            ApplyOptions(false);
            Preferences();
        }
        _capture = null;
        Settings();
    }

    private void Settings()
    {
        Clear();
        Surface(40, 78, 760, 510);
        Surface(830, 78, 400, 510);
        Text(54, 24, "Preferences", 32, "f1cf8f");
        Text(54, 65, "DISPLAY  /  AUDIO  /  GAMEPLAY", 13, "9b9eaa");
        Text(842, 65, "INPUT BINDINGS", 13, "9b9eaa");
        int row = 0;
        void Cycle(string name, int fallback, params string[] values)
        {
            int current = Option(name, fallback, values.Length - 1);
            Button(54 + row / 9 * 394, 92 + row % 9 * 53, 376, $"{name}     {values[current]}", () =>
            {
                _preferences.SetValue("options", name, (current + 1) % values.Length);
                ApplyOptions(name is "Resolution" or "Fullscreen");
                Preferences();
                Settings();
            });
            row++;
        }
        Cycle("Resolution", 2, Sizes.Select(s => $"{s.X} × {s.Y}").ToArray());
        Cycle("Fullscreen", 0, "Off", "On");
        Cycle("FPS limit", 1, "Free", "60", "90", "120", "144");
        foreach (string bus in new[] { "Master", "Music", "Effects", "Ambient", "UI" })
            Cycle(bus, bus is "Master" or "Effects" ? 4 : bus == "UI" ? 3 : 2, "Muted", "20%", "40%", "60%", "80%", "100%");
        bool hints = (bool)_preferences.GetValue("game", "hints", true);
        Button(54, 516, 376, $"Hub hints    {(hints ? "On" : "Off")}", () =>
        {
            _preferences.SetValue("game", "hints", !hints);
            Preferences();
            Settings();
        });
        row++;
        Cycle("Screen shake", 1, "Off", "Low", "Full");
        Cycle("Damage numbers", 1, "Off", "On");
        Cycle("Hit flashes", 1, "Off", "On");
        Cycle("Particles", 1, "Off", "Reduced", "Full");
        Cycle("Effect opacity", 2, "25%", "50%", "75%", "100%");
        Cycle("Camera zoom", 1, "75%", "100%", "125%", "150%", "175%", "200%");
        Cycle("Atmospheric light", 1, "Off", "On");
        Button(448, 516, 376, "Reset controls", () =>
        {
            if (_preferences.HasSection("keys")) _preferences.EraseSection("keys");
            ApplyOptions(false);
            Preferences();
            Settings();
        });
        int index = 0;
        Button(842, 28, 380, _windowKeys ? "Show combat bindings" : "Show window bindings", () =>
        {
            _windowKeys = !_windowKeys;
            Settings();
        });
        foreach (string action in _windowKeys ? Actions.Skip(10) : Actions.Take(10))
            Button(842, 92 + index++ * 48, 380, $"{action.Replace('_', ' ')}     {Binding(action)}", () =>
            {
                _capture = action;
                Clear();
                Text(150, 285, $"Choose a free key for {action}    •    Esc cancels", 26);
                Text(150, 348, _windowKeys ? "I U J C   /   .   '   -   Y   0    •    Occupied keys stay reserved" : "W A S D   Z X V B   Space   arrows   /   .   '   -   Y     •     Occupied keys stay reserved");
            });
        Button(54, 608, 376, "Back", BackFromSettings);
        Text(448, 617, _message.Length == 0 ? "Changes save automatically. Click a binding to change it." : _message);
    }
}
