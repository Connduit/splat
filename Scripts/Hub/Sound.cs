using Godot;
using System;

public enum Cue { Attack, Hit, Warning, Death, Cast, Hurt, Pickup, Level, Click,
    Heavy, Dagger, Bow, Staff, Critical, Heal, Ward, Summon, Fire, Ice, Bolt, Shadow, Boss, Experience, Ember }
public enum Score { Haven, Vault, Horde, King, Escape }

public partial class Sound : Node
{
    private static Sound? _active;
    private readonly AudioStreamPlayer[] _voices = new AudioStreamPlayer[8];
    private readonly AudioStreamWav[] _clips = new AudioStreamWav[Enum.GetValues<Cue>().Length];
    private readonly ulong[] _next = new ulong[Enum.GetValues<Cue>().Length];
    private readonly AudioStreamPlayer _music = new(), _air = new(), _pulse = new();
    private readonly AudioStreamWav[] _scores = new AudioStreamWav[Enum.GetValues<Score>().Length];
    private readonly Random _random = new(113);
    private Score _score;
    private float _effects, _ui, _environment, _musicDb, _beat, _ember;
    public static void Climate(Province region)
    {
        if (_active is {} sound)
            sound._air.PitchScale=region==Province.Depths ? .64f : region==Province.Woods ? 1.35f : 1;
    }
    public static void Scene(Score score)
    {
        if (_active is not {} sound || sound._score==score) return;
        if (score==Score.Haven) Climate(Province.Crypt);
        sound._score=score;
        sound._pulse.Stream=sound._scores[(int)score];
        sound._beat=0;
        sound._pulse.VolumeDb=-80;
        sound._pulse.Play();
    }

    public override void _Process(double delta)
    {
        if (_active!=this) return;
        _beat=Mathf.Min(1,_beat+(float)delta*1.5f);
        _pulse.VolumeDb=_musicDb+Mathf.LinearToDb(Mathf.Max(.001f,_beat));
        _music.VolumeDb=_musicDb-(_score==Score.Haven ? 0 : 12)*_beat;
        if ((_ember-=(float)delta)<=0)
        {
            _ember=2+_random.NextSingle()*4;
            Play(Cue.Ember);
        }
    }

    // A short ostinato over the continuous bell bed. All frequencies in Hz.
    private static AudioStreamWav Movement(Score score)
    {
        double[] notes = score switch
        {
            Score.Haven => [196,247,330,294,220,165,196,147],
            Score.Vault => [110,82,116,73,110,98,123,82],
            Score.Horde => [110,165,130,165,98,147,130,123],
            Score.King => [55,110,82,116,87,65,110,73],
            _ => [165,196,220,247,196,220,247,294]
        };
        double step = score switch { Score.Haven or Score.Vault=>1, Score.Horde=>.5, _=>.25 };
        return Render(8,t=>
        {
            double u=t%step, f=notes[(int)(t/step)%8];
            double attack=Math.Min(1,u*70)*Math.Min(1,(step-u)*45);
            double tone=Math.Sin(Math.Tau*f*u)+.28*Math.Sin(Math.Tau*f*2.01*u);
            double drum=step>=1 ? 0 : Math.Sin(Math.Tau*(92-89*u)*u)*Math.Exp(-15*u);
            return attack*(.34*tone*Math.Exp(-3*u)+.63*drum);
        },true);
    }

    public override void _Ready()
    {
        AddChild(_music);
        AddChild(_air);
        AddChild(_pulse);
        if (DisplayServer.GetName() == "headless") return;
        GetTree().AutoAcceptQuit = false;
        _active = this;
        for (int i = 0; i < _voices.Length; i++) AddChild(_voices[i] = new());
        double[] frequencies = [310, 155, 490, 105, 660, 80, 890, 525, 380,
            91, 640, 244, 412, 980, 550, 740, 186, 133, 1080, 760, 95, 68, 1240, 215];
        for (int i = 0; i < frequencies.Length; i++)
        {
            double f = frequencies[i];
            Cue cue=(Cue)i;
            bool rise = cue is Cue.Level or Cue.Pickup or Cue.Cast or Cue.Heal or Cue.Summon or Cue.Ward;
            double filtered=0;
            double grain=cue switch
            {
                Cue.Ember or Cue.Fire or Cue.Bolt=>.28,
                Cue.Attack or Cue.Dagger or Cue.Hit or Cue.Bow or Cue.Heavy=>.14,
                _=>0
            };
            _clips[i] = Render(rise || cue==Cue.Boss ? .48 : .18, t => (grain*(filtered=.86*filtered+.14*(_random.NextDouble()*2-1))+Math.Sin(Math.Tau * f * t * (1 + (rise ? .8 : -2) * t)))
                * Math.Exp(-t * (cue==Cue.Boss ? 6 : rise ? 10 : 27)), false);
        }
        var rng = new Random(9);
        double wind = 0;
        _air.Stream = Render(6, t => (wind = .975 * wind + .12 * (rng.NextDouble() - .5)) * (.6 + .3 * Math.Sin(t * 3)), true);
        // Original slow bell pattern over a sustained open fifth.
        double[] bells = [220, 330, 294, 165, 247, 196, 330, 147];
        _music.Stream = Render(16, t => .12 * Math.Sin(Math.Tau * 110 * t) + .08 * Math.Sin(Math.Tau * 165 * t)
            + .42 * Math.Sin(Math.Tau * bells[(int)t / 2] * t) * Math.Exp(-2 * (t % 2)), true);
        foreach (var scene in Enum.GetValues<Score>()) _scores[(int)scene]=Movement(scene);
        _pulse.Stream=_scores[0];
        _pulse.Play();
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
        _pulse.Stop();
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
            double fade = Math.Min(1, Math.Min(i, count - 1 - i) / 120.0);
            short value = (short)(sample((double)i / rate) * fade * (loop ? 8500 : 6400));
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

    public static void SetVolumes(int master, int music, int effects, int ambient, int ui,int environment)
    {
        if (_active is not { } sound) return;
        float Db(int category) => Mathf.LinearToDb(Mathf.Max(.00001f, master * category / 25f));
        sound._pulse.VolumeDb = sound._music.VolumeDb = sound._musicDb = Db(music);
        sound._environment=Db(environment);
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
        s._next[i] = now + (cue is Cue.Hit or Cue.Death or Cue.Critical ? 170UL : 100UL);
        bool priority=cue is Cue.Hurt or Cue.Warning or Cue.Boss or Cue.Level;
        for (int slot=priority ? 0 : 3;slot<s._voices.Length;slot++)
        {
            var voice=s._voices[slot];
            if (voice.Playing) continue;
            voice.Stream = s._clips[i];
            voice.PitchScale=.94f+s._random.NextSingle()*.12f;
            voice.VolumeDb = cue switch { Cue.Click=>s._ui, Cue.Ember=>s._environment-12,
                Cue.Experience=>s._effects-10, _=>s._effects };
            voice.Play();
            break;
        }
    }
}
