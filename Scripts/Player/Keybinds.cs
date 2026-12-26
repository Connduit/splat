using Godot;
using System;
using System.Linq;

public enum Command
{
    Up, Down, Left, Right, Move, Attack, Interact,
    Skill1, Skill2, Skill3, Skill4, Wave, Loot, Filter,
    Flask1, Flask2, Flask3, Flask4, Flask5, Ranges, Pause,
    Inventory, Passives, Stats, Gems, AltUp, AltDown, AltLeft, AltRight, AltWave, Trinket1, Trinket2,
    None
}

// Positive codes are physical keys, negative codes are mouse buttons.
public static class Keybinds
{
    private static readonly long[] Defaults =
    [
        (long)Key.W, (long)Key.S, (long)Key.A, (long)Key.D, -(long)MouseButton.Left, -(long)MouseButton.Right, (long)Key.Space,
        (long)Key.Q, (long)Key.E, (long)Key.R, (long)Key.F, (long)Key.Enter, (long)Key.Z, (long)Key.L,
        (long)Key.Key1, (long)Key.Key2, (long)Key.Key3, (long)Key.Key4, (long)Key.Key5, (long)Key.Shift, (long)Key.Pause,
        (long)Key.I, (long)Key.P, (long)Key.C, (long)Key.G, (long)Key.Up, (long)Key.Down, (long)Key.Left, (long)Key.Right, (long)Key.KpEnter, (long)Key.Key6, (long)Key.Key7
    ];
    private static long[] _codes = Defaults;
    public static long Code(InputEvent input) => input switch
    {
        InputEventKey k => (long)(k.PhysicalKeycode == Key.None ? k.Keycode : k.PhysicalKeycode),
        InputEventMouseButton m when m.ButtonIndex is MouseButton.Left or MouseButton.Right or MouseButton.Middle
            or MouseButton.Xbutton1 or MouseButton.Xbutton2 => -(long)m.ButtonIndex,
        _ => 0
    };

    public static Command Resolve(InputEvent input)
    {
        int index = Array.IndexOf(_codes, Code(input));
        return index < 0 ? Command.None : (Command)index;
    }

    public static Key Page(Command action) => action switch
    {
        Command.Inventory => Key.I, Command.Passives => Key.P, Command.Stats => Key.C, Command.Gems => Key.G, _ => Key.None
    };

    public static bool Held(Command action)
    {
        long code = _codes[(int)action];
        return code < 0 ? Input.IsMouseButtonPressed((MouseButton)(-code)) : Input.IsPhysicalKeyPressed((Key)code);
    }

    public static string Label(Command action) => _codes[(int)action] switch
    {
        -1 => "LMB", -2 => "RMB", -3 => "MMB", -8 => "M4", -9 => "M5",
        var code => OS.GetKeycodeString((Key)code)
    };

    public static void Load(string path)
    {
        using var file = new ConfigFile();
        var codes = Defaults.ToArray();
        if (file.Load(path) == Error.Ok)
        {
            for (int i = 0; i < codes.Length; i++)
                codes[i] = file.GetValue("keys", ((Command)i).ToString(), Defaults[i]).AsInt64();
            if (codes.Distinct().Count() != codes.Length || codes.Any(c => c == (long)Key.Escape ||
                (c <= 0 && c is not (-1 or -2 or -3 or -8 or -9)))) codes = Defaults.ToArray();
        }
        Apply(codes);
    }

    public static bool Save(string path, Command action = Command.None, long code = 0)
    {
        var codes = Defaults.ToArray();
        if (action != Command.None)
        {
            codes = _codes.ToArray();
            int other = Array.IndexOf(codes, code);
            if (other >= 0) codes[other] = codes[(int)action];
            codes[(int)action] = code;
        }
        using var file = new ConfigFile();
        for (int i = 0; i < codes.Length; i++) file.SetValue("keys", ((Command)i).ToString(), codes[i]);
        Apply(codes);
        return file.Save(path) == Error.Ok;
    }

    private static void Apply(long[] codes)
    {
        _codes = codes;
        for (int i = 0; i < 4; i++)
        {
            string name = "move_" + ((Command)i).ToString().ToLowerInvariant();
            Input.ActionRelease(name);
            InputMap.ActionEraseEvents(name);
            foreach (int index in new[] { i, (int)Command.AltUp + i })
            {
                long code = codes[index];
                using InputEvent ev = code < 0 ? new InputEventMouseButton { ButtonIndex = (MouseButton)(-code) }
                    : (Key)code is Key.Up or Key.Down or Key.Left or Key.Right ? new InputEventKey { Keycode = (Key)code }
                    : new InputEventKey { PhysicalKeycode = (Key)code };
                InputMap.ActionAddEvent(name, ev);
            }
        }
    }
}
