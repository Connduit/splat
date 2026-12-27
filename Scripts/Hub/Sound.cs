using Godot;
using System;

public enum Cue { Attack, Hit, Warning, Death, Cast, Hurt, Pickup, Level, Click }

public partial class Sound : Node
{
    private static Sound? _active;
    private readonly AudioStreamPlayer[] _voices = new AudioStreamPlayer[12];
    private readonly AudioStreamWav[] _clips = new AudioStreamWav[9];
    private readonly ulong[] _next = new ulong[9];
    private readonly AudioStreamPlayer _music = new(), _air = new();
    private float _effects, _ui;

    public override void _Ready()
    {
        AddChild(_music);
        AddChild(_air);
        if (DisplayServer.GetName() == "headless") return;
        GetTree().AutoAcceptQuit = false;
        _active = this;
        for (int i = 0; i < _voices.Length; i++) AddChild(_voices[i] = new());
        double[] frequencies = [310, 155, 490, 105, 660, 80, 890, 525, 380];
        for (int i = 0; i < frequencies.Length; i++)
        {
            double f = frequencies[i];
            bool rise = (Cue)i is Cue.Level or Cue.Pickup or Cue.Cast;
            _clips[i] = Render(rise ? .36 : .16, t => Math.Sin(Math.Tau * f * t * (1 + (rise ? .8 : -2) * t))
                * Math.Exp(-t * (rise ? 12 : 32)), false);
        }
        var rng = new Random(9);
        double wind = 0;
        _air.Stream = Render(6, t => (wind = .975 * wind + .12 * (rng.NextDouble() - .5)) * (.6 + .3 * Math.Sin(t * 3)), true);
        // Original slow bell pattern over a sustained open fifth.
        double[] bells = [220, 330, 294, 165, 247, 196, 330, 147];
        _music.Stream = Render(16, t => .12 * Math.Sin(Math.Tau * 110 * t) + .08 * Math.Sin(Math.Tau * 165 * t)
            + .42 * Math.Sin(Math.Tau * bells[(int)t / 2] * t) * Math.Exp(-2 * (t % 2)), true);
        _music.Play();
        _air.Play();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) Close();
    }

    public void Close()
    {
        if (_active != this) { GetTree().Quit(); return; }
        StopPlayback();
        // Let the mixer retire the looping voices before engine teardown.
        GetTree().CreateTimer(.2).Timeout += () => GetTree().Quit();
    }

    private void StopPlayback()
    {
        _music.Stop();
        _air.Stop();
        foreach (var voice in _voices) voice.Stop();
        _active = null;
    }

    public override void _ExitTree()
    {
        GetTree().AutoAcceptQuit = true;
        if (_active == this) StopPlayback();
    }

    private static AudioStreamWav Render(double seconds, Func<double, double> sample, bool loop)
    {
        const int rate = 22050;
        int count = (int)(seconds * rate);
        byte[] data = new byte[count * 2];
        for (int i = 0; i < count; i++)
        {
            double fade = Math.Min(1, Math.Min(i, count - i) / 120.0);
            short value = (short)(sample((double)i / rate) * fade * 12000);
            data[2 * i] = (byte)value;
            data[2 * i + 1] = (byte)(value >> 8);
        }
        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            Data = data,
            MixRate = rate,
            LoopEnd = count,
            LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled
        };
    }

    public static void SetVolumes(int master, int music, int effects, int ambient, int ui)
    {
        if (_active is not { } sound) return;
        float Db(int category) => Mathf.LinearToDb(Mathf.Max(.00001f, master * category / 25f));
        sound._music.VolumeDb = Db(music);
        sound._air.VolumeDb = Db(ambient);
        sound._effects = Db(effects);
        sound._ui = Db(ui);
    }

    public static void Play(Cue cue)
    {
        if (_active is not { } s) return;
        int i = (int)cue;
        ulong now = Time.GetTicksMsec();
        if (now < s._next[i]) return;
        s._next[i] = now + 100;
        foreach (var voice in s._voices)
        {
            if (voice.Playing) continue;
            voice.Stream = s._clips[i];
            voice.VolumeDb = cue == Cue.Click ? s._ui : s._effects;
            voice.Play();
            break;
        }
    }
}
