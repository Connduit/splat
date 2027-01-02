using Godot;
using System;
using System.Linq;

public partial class GameShell
{
    private static readonly string[] Actions = ["move_up","move_left","move_down","move_right","interact",
        "skill_1","skill_2","skill_3","skill_4","attack","inventory","character","skills","passives","debug_hud","dungeon_map","pause_game"];
    private static readonly Key[] WindowKeys = [Key.I, Key.K, Key.N, Key.U, Key.J, Key.C, Key.Slash, Key.Period, Key.Apostrophe, Key.Minus, Key.Y, Key.Key0, Key.L, Key.Key9, Key.Key8];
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

    private static readonly Vector2I[] Sizes = [new(960, 540), new(1280, 720), new(1600, 900), new(1920, 1080), new(2560,1440), new(3840,2160)];
    private string? _capture;
    private const string EffectsKey = "Active effects";
    internal static bool ShowEffects = true;
    private static readonly ItemCategory[] PickupKinds = [ItemCategory.Equipment,ItemCategory.Weapon,
        ItemCategory.Armor,ItemCategory.Accessory,ItemCategory.Shield|ItemCategory.Offhand];
    public static bool Lighting = true;
    public static bool Numbers = true, Flashes = true;
    internal static float ImpactHold=.04f;
    public static float Shake = 1, Opacity = 1, CameraScale = 1;
    public static int Effects = 64;
    internal static int Veil;

    private int VolumeDefault(string bus) => bus switch {
        "Music"=>2, "Ambience"=>Option("Ambient",2,5), "Interface"=>Option("UI",3,5),
        "Master"=>4, _=>Option("Effects",4,5)
    };

    private int Option(string name, int fallback, int max) =>
        Math.Clamp((int)_preferences.GetValue("options", name, fallback), 0, max);

    private void ApplyOptions(bool display)
    {
        Veil=Option("Mist and vignette",0,2);
        ShowEffects = Option(EffectsKey,1,1)==1;
        WorldLoot.Options = new(
            Option("Gold",1,1)==1,Option("Materials",1,1)==1,Option("Skill tomes",1,1)==1,
            Option("Equipment",0,1)==1,(Quality)Option("Minimum rarity",0,5),
            PickupKinds[Option("Collect type",0,4)],Option("Fill empty slots",0,1)==1,
            .5f*(1+Option("Pickup radius",1,3)),
            Option("Match highlights only",0,1)==1);
        Ui.Scale = .9f+.1f*Option("Interface scale",1,2);
        Ui.Atmosphere = Option("Environment glow",2,2)*.5f;
        Ui.Reduced = Option("Reduced motion",0,1) == 1;
        Lighting = Option("Atmospheric light", 1, 1) > 0;
        Numbers = Option("Damage numbers", 1, 1) > 0;
        Flashes = Option("Hit flashes", 1, 1) > 0;
        ImpactHold=Option("Critical hit pause",1,2)*.04f;
        Shake = Option("Screen shake", 1, 2) * .5f;
        Effects = Option("Particles", 1, 2) * 64;
        Opacity = (1 + Option("Effect opacity", 2, 3)) * .25f;
        CameraScale = .75f + Option("Camera zoom", 1, 5) * .25f;
        Engine.MaxFps = new[] { 0, 60, 90, 120, 144 }[Option("FPS limit", 1, 4)];
        Sound.SetVolumes(Sound.Channels.Select(bus=>Option(bus,VolumeDefault(bus),5)).ToArray(),
            Option("Simultaneous cues",1,1)==1 ? 8 : 5);
        if (display && DisplayServer.GetName() != "headless")
        {
            var window = GetWindow();
            window.Mode = Option("Fullscreen", 0, 1) == 1 ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
            if (window.Mode == Window.ModeEnum.Windowed && _preferences.HasSectionKey("options", "Resolution"))
                window.Size = Sizes[Option("Resolution", 2, Sizes.Length-1)];
        }
        InputMap.LoadFromProjectSettings();
        foreach (string action in Actions)
        {
            var code = (Key)(long)_preferences.GetValue("keys", action, 0L);
            if (action=="interact" && code==Key.None &&
                Actions.Any(a => (Key)(long)_preferences.GetValue("keys",a,0L)==Key.Space))
                code = Key.F;
            // Keep explicit legacy bindings when a new default would collide.
            if (action == "character" && code == Key.None &&
                Actions.Any(a => (long)_preferences.GetValue("keys",a,0L) == (long)Key.C))
                code = WindowKeys.First(k => k != Key.N && !Occupied(k,action) &&
                    !Actions.Any(a => (long)_preferences.GetValue("keys",a,0L) == (long)k));
            // Older profiles could use slash for combat before the debug action existed.
            if (action == "debug_hud" && code == Key.None && Occupied(Key.Slash, action))
                code = WindowKeys.First(k => k != Key.N && !Occupied(k, action));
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
                if (!WindowKeys.Contains(code) || code == Key.L && _capture != "dungeon_map" ||
                    code == Key.N && _capture != "passives") return;
            }
            else if (code is not (Key.W or Key.A or Key.S or Key.D or Key.Z or Key.X or Key.V or Key.B or
                Key.Space or Key.F or Key.Left or Key.Right or Key.Up or Key.Down or Key.Slash or Key.Period or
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

    private int _category;
    internal void ToggleEffectBars()
    {
        ShowEffects = !ShowEffects;
        _preferences.SetValue("options",EffectsKey,ShowEffects ? 1 : 0);
        Preferences();
    }

    private void BuffBarToggle(int x, int y, int width)
    {
        string Label() => $"Buff & Debuff Bars    ‹   {(ShowEffects ? "On" : "Off")}   ›";
        var control = Button(x,y,width,Label(),()=>{});
        control.Pressed += () =>
        {
            ToggleEffectBars();
            control.Text = Label();
        };
    }

    private void Settings()
    {
        Clear();
        _back = _mode == null && _haven == null ? MainMenu : Pause;
        Text(54, 24, "Settings", 32, Ui.Brass);
        Ui.Surface(_panel,364,86,856,512);
        string[] categories = ["Gameplay","Graphics","Audio","Controls","Interface","Accessibility","Auto-Loot"];
        for (int i=0;i<categories.Length;i++)
        {
            int tab = i;
            Button(54,98+i*60,280,categories[i],()=>{ _category=tab; Settings(); },selected:i==_category);
        }
        int row = 0;
        void Cycle(string key, int fallback, params string[] values)
        {
            int current = Option(key,fallback,values.Length-1);
            var control = Button(397,114 + row++ * 62,786,$"{key}     ‹   {values[current]}   ›",()=>{});
            control.Pressed += () =>
            {
                current = (current+1)%values.Length;
                _preferences.SetValue("options",key,current);
                ApplyOptions(key is "Resolution" or "Fullscreen");
                Preferences();
                control.Text = $"{key}     ‹   {values[current]}   ›";
            };
        }
        switch (_category)
        {
            case 0:
                Cycle("Camera zoom",1,"75%","100%","125%","150%","175%","200%");
                bool hints = (bool)_preferences.GetValue("game","hints",true);
                Button(397,176,786,$"Hub hints    {(hints ? "On" : "Off")}",()=>{
                    _preferences.SetValue("game","hints",!hints); Preferences(); Settings();
                });
                row=2;
                Cycle("Fill empty slots",0,"Off","Equip on pickup");
                break;
            case 6:
                Cycle("Gold",1,"Off","On");
                Cycle("Materials",1,"Off","On");
                Cycle("Skill tomes",1,"Off","On");
                Cycle("Equipment",0,"Off","On");
                Cycle("Minimum rarity",0,Enum.GetNames<Quality>());
                Cycle("Collect type",0,"All equipment","Weapons","Armor","Accessories","Shields and offhands");
                Cycle("Pickup radius",1,"50%","100%","150%","200%");
                Cycle("Match highlights only",0,"All visible gear","Require filter match");
                break;
            case 1:
                Cycle("Resolution",2,Sizes.Select(s=>$"{s.X} × {s.Y}").ToArray());
                Cycle("Fullscreen",0,"Off","On");
                Cycle("FPS limit",1,"Free","60","90","120","144");
                Cycle("Atmospheric light",1,"Off","On");
                Cycle("Environment glow",2,"Off","Low","Full");
                Cycle("Particles",1,"Off","Reduced","Full");
                Cycle("Effect opacity",2,"25%","50%","75%","100%");
                Cycle("Mist and vignette",0,"Off","Low","Full");
                break;
            case 2:
                foreach (string bus in Sound.Channels)
                    Cycle(bus,VolumeDefault(bus),"Muted","20%","40%","60%","80%","100%");
                Cycle("Simultaneous cues",1,"Reduced","Full");
                break;
            case 3: Controls(); break;
            case 4:
                BuffBarToggle(397,114,786);
                row=1;
                Cycle("Damage numbers",1,"Off","On");
                Cycle("Interface scale",1,"90%","100%","110%");
                break;
            case 5:
                Cycle("Screen shake",1,"Off","Low","Full");
                Cycle("Critical hit pause",1,"Off","40 ms","80 ms");
                Cycle("Hit flashes",1,"Off","On");
                Cycle("Reduced motion",0,"Off","On");
                break;
        }
        Button(54,610,280,"Esc    Back",_back);
        Text(397,624,"Changes save automatically.",16,Ui.Muted);
    }

    private void Controls()
    {
        Button(397, 515, 376, "Reset Controls", () =>
        {
            if (_preferences.HasSection("keys")) _preferences.EraseSection("keys");
            ApplyOptions(false);
            Preferences();
            Settings();
        });
        int index = 0;
        Button(795, 515, 380, _windowKeys ? "Show combat bindings" : "Show window bindings", () =>
        {
            _windowKeys = !_windowKeys;
            Settings();
        });
        foreach (string action in _windowKeys ? Actions.Skip(10) : Actions.Take(10))
            Button(397 + index/5*398, 118 + index++ % 5 * 67, 380, $"{action.Replace('_', ' ')}     {Binding(action)}", () =>
            {
                _capture = action;
                Clear();
                Text(150, 285, $"Choose a free key for {action}    •    Esc cancels", 26);
                Text(150, 348, _windowKeys ? "I C K N U J   /   .   '   -   Y   0 8 9    •    Occupied keys stay reserved" : "W A S D   Z X V B   Space F   arrows   /   .   '   -   Y     •     Occupied keys stay reserved");
            });
    }
}
