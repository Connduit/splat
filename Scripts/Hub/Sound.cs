using Godot;
using System;
using System.Collections.Generic;

public enum Cue { Attack, Hit, Warning, Death, Cast, Hurt, Pickup, Level, Click,
    Heavy, Dagger, Bow, Staff, Critical, Heal, Ward, Summon, Fire, Ice, Bolt, Shadow, Boss, Experience,
    Axe, Dodge, Poison, Holy, Arcane, Blast, Open, Equip, Forge, Trade, Allocate, Rare, Portal, Victory,
    Footfall, Growl, EnemyCast, Shatter }
public enum Score { Menu, Haven, Vault, Horde, Pressure, King, Pinnacle, Escape, Defeat }

public partial class Sound : Node
{
    private static Sound? _active;
    internal static readonly string[] Channels=["Master","Music","Ambience","Combat","Player","Enemies","Interface"];
    private readonly AudioStreamPlayer[] _voices=new AudioStreamPlayer[8];
    private readonly AudioStreamPlayer2D[] _near=new AudioStreamPlayer2D[2];
    private readonly Dictionary<Cue,AudioStreamWav> _clips=new();
    private readonly ulong[] _next=new ulong[Enum.GetValues<Cue>().Length];
    private readonly Random _random=new(113);
    private readonly Bed _music=new("Music"), _air=new("Ambience");
    private string _zone="crypt";
    private Score _score;
    private int _limit=8;
    private double _quiet;

    // Two decks per bus. A third request during a fade replaces only the pending target.
    private sealed class Bed(string bus)
    {
        private readonly AudioStreamPlayer[] _decks=[new(),new()];
        private int _current;
        private float _mix=1;
        private string _playing="", _wanted="";
        public void Attach(Node parent)
        {
            foreach (var deck in _decks)
            {
                parent.AddChild(deck);
                deck.Bus=bus;
                deck.VolumeDb=-80;
            }
        }
        public void Request(string name) => _wanted=name;
        public void Tick(float dt)
        {
            if (_mix>=1 && _wanted!=_playing)
            {
                _playing=_wanted;
                string path=$"res://Audio/{bus}/{_wanted}.ogg";
                // Import metadata can outlive the local cache after a branch switch.
                // Exports normally contain only the remapped Godot resource.
                var stream=FileAccess.FileExists(path)
                    ? AudioStreamOggVorbis.LoadFromFile(path)
                    : ResourceLoader.Exists(path) ? GD.Load<AudioStreamOggVorbis>(path) : null;
                if (stream==null)
                {
                    GD.PushWarning("Unable to play loop "+path);
                    return;
                }
                stream.Loop=true;
                _current=1-_current;
                var next=_decks[_current];
                next.Stream=stream;
                next.VolumeDb=-80;
                next.Play();
                _mix=0;
            }
            if (_mix>=1) return;
            _mix=Mathf.Min(1,_mix+dt*.72f);
            float gain=Mathf.SmoothStep(0,1,_mix);
            _decks[_current].VolumeDb=Mathf.LinearToDb(Mathf.Max(.0001f,gain));
            var old=_decks[1-_current];
            old.VolumeDb=Mathf.LinearToDb(Mathf.Max(.0001f,1-gain));
            if (_mix>=1) { old.Stop(); old.Stream=null; }
        }
        public void Stop() { foreach (var deck in _decks) deck.Stop(); }
    }

    public static void Climate(Province region)
    {
        if (_active is not {} sound) return;
        sound._zone=region.Id;
        sound._air.Request(region.Id);
        if (sound._score==Score.Vault) sound._music.Request(region.Id);
    }

    public static void Scene(Score score)
    {
        if (_active is not {} s) return;
        if (score!=s._score && score==Score.Escape) Play(Cue.Portal);
        s._score=score;
        if (score is Score.Menu or Score.Haven) s._air.Request("haven");
        s._music.Request(score switch {
            Score.Menu=>"menu",Score.Haven=>"haven",Score.Vault=>s._zone,Score.Horde=>"combat",
            Score.Pressure=>"pressure",Score.King=>"boss",Score.Pinnacle=>"pinnacle",
            Score.Defeat=>"defeat",_=>"escape"
        });
    }

    public override void _Process(double delta)
    {
        if (_active!=this) return;
        _music.Tick((float)delta);
        _air.Tick((float)delta);
    }

    public override void _Ready()
    {
        if (DisplayServer.GetName()=="headless" && !OS.GetCmdlineUserArgs().AsSpan().Contains("--audio-check")) return;
        GetTree().AutoAcceptQuit=false;
        ProcessMode=ProcessModeEnum.Always;
        foreach (var channel in Channels)
        {
            if (AudioServer.GetBusIndex(channel)>=0) continue;
            AudioServer.AddBus();
            int index=AudioServer.BusCount-1;
            AudioServer.SetBusName(index,channel);
            AudioServer.SetBusSend(index,"Master");
        }
        _active=this;
        _music.Attach(this);
        _air.Attach(this);
        for (int i=0;i<_voices.Length;i++) AddChild(_voices[i]=new());
        for (int i=0;i<_near.Length;i++) AddChild(_near[i]=new() { Bus="Enemies",MaxDistance=950 });
        foreach (var cue in Enum.GetValues<Cue>()) _clips[cue]=Synthesize(cue);
        Scene(Score.Menu);
    }

    private static AudioStreamWav Synthesize(Cue cue)
    {
        double f=cue switch {
            Cue.Attack=>310,Cue.Hit=>146,Cue.Warning=>493,Cue.Death=>104,Cue.Cast=>659,Cue.Hurt=>81,
            Cue.Pickup=>890,Cue.Level=>525,Cue.Click=>380,Cue.Heavy=>87,Cue.Dagger=>640,Cue.Bow=>244,
            Cue.Staff=>412,Cue.Critical=>980,Cue.Heal=>550,Cue.Ward=>739,Cue.Summon=>186,Cue.Fire=>133,
            Cue.Ice=>1080,Cue.Bolt=>760,Cue.Shadow=>95,Cue.Boss=>68,Cue.Experience=>1240,Cue.Axe=>123,
            Cue.Dodge=>220,Cue.Poison=>330,Cue.Holy=>587,Cue.Arcane=>450,Cue.Blast=>58,Cue.Open=>260,
            Cue.Equip=>392,Cue.Forge=>167,Cue.Trade=>988,Cue.Allocate=>494,Cue.Rare=>784,Cue.Portal=>294,
            Cue.Victory=>440,Cue.Footfall=>79,Cue.Growl=>64,Cue.EnemyCast=>196,_=>1160
        };
        bool ring=cue is Cue.Level or Cue.Ward or Cue.Rare or Cue.Trade or Cue.Ice or Cue.Forge or Cue.Holy
            or Cue.Equip or Cue.Portal or Cue.Victory or Cue.Allocate or Cue.Shatter;
        bool rising=cue is Cue.Cast or Cue.Staff or Cue.Summon or Cue.Dodge or Cue.Heal or Cue.Warning or Cue.Arcane;
        bool weight=cue is Cue.Blast or Cue.Axe or Cue.Heavy or Cue.Hurt or Cue.Footfall or Cue.Boss or Cue.Death;
        double length=cue switch { Cue.Click=>.07,Cue.Level or Cue.Victory or Cue.Boss=>.74,
            Cue.Dagger or Cue.Hit or Cue.Experience=>.12,_=>ring || rising || weight ? .36 : .21 };
        const int rate=44100;
        int count=(int)(rate*length);
        var data=new byte[count*2];
        for (int i=0;i<count;i++)
        {
            double t=i/(double)rate, u=t/length;
            double phase=Math.Tau*f*t;
            double tone=ring ? Math.Sin(phase)+.42*Math.Sin(phase*2.69)*Math.Exp(-11*t) :
                weight ? Math.Sin(phase+9*(1-Math.Exp(-54*t)))+.37*Math.Sin(phase*1.53) :
                Math.Sin(phase*(1+(rising ? .31 : -.27)*u)+.63*Math.Sin(phase*.49));
            if (cue is Cue.Growl or Cue.EnemyCast or Cue.Shadow)
                tone=Math.Sin(phase+2.4*Math.Sin(phase*.31))*(.75+.25*Math.Cos(118*t));
            if (cue is Cue.Bow or Cue.Dagger or Cue.Attack or Cue.Axe)
                tone+=.36*Math.Sin(phase*3.13)*Math.Exp(-23*t);
            if (cue is Cue.Victory or Cue.Level or Cue.Rare)
                tone+=.6*Math.Sin(phase*1.5)*Math.Sin(Math.PI*u);
            double edge=Math.Min(1,Math.Min(i,count-1-i)/220.0);
            double env=edge*edge*Math.Exp(-(rising ? 2.6 : 4.8)*u);
            short pcm=(short)(Math.Tanh(tone)*env*2260);
            data[2*i]=(byte)pcm;
            data[2*i+1]=(byte)(pcm>>8);
        }
        return new() { Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=rate,Data=data };
    }

    public static void SetVolumes(int[] levels,int limit)
    {
        if (_active is not {} s) return;
        s._limit=Math.Clamp(limit,5,s._voices.Length);
        for (int i=0;i<Channels.Length;i++)
        {
            int index=AudioServer.GetBusIndex(Channels[i]);
            AudioServer.SetBusMute(index,levels[i]==0);
            AudioServer.SetBusVolumeDb(index,Mathf.LinearToDb(Mathf.Max(.001f,levels[i]/5f)));
        }
    }

    private static string Route(Cue cue) => cue switch {
        Cue.Warning or Cue.Boss or Cue.Death or Cue.Hit or Cue.EnemyCast or Cue.Growl or Cue.Footfall=>"Enemies",
        Cue.Click or Cue.Open or Cue.Equip or Cue.Trade or Cue.Forge or Cue.Allocate or Cue.Victory=>"Interface",
        Cue.Hurt or Cue.Ward or Cue.Dodge or Cue.Level or Cue.Heal or Cue.Experience or Cue.Pickup or Cue.Rare=>"Player",
        _=>"Combat"
    };

    public static void Play(Cue cue)
    {
        if (_active is not {} s) return;
        ulong now=Time.GetTicksMsec();
        if (now<s._next[(int)cue]) return;
        s._next[(int)cue]=now+(cue is Cue.Hit or Cue.Death or Cue.Critical or Cue.Experience ? 175UL : 95UL);
        int first=cue switch {
            Cue.Warning=>0,Cue.Boss or Cue.Hurt or Cue.Ward=>1,
            Cue.Level or Cue.Rare or Cue.Portal or Cue.Victory=>2,_=>3
        };
        for (int i=first;i<s._limit;i++)
        {
            var voice=s._voices[i];
            if (voice.Playing) continue;
            voice.Bus=Route(cue);
            voice.Stream=s._clips[cue];
            voice.PitchScale=cue==Cue.Warning ? 1 : .95f+s._random.NextSingle()*.1f;
            voice.VolumeDb=cue switch { Cue.Experience or Cue.Click=>-9,Cue.Death or Cue.Hit=>-5,_=>0 };
            voice.Play();
            break;
        }
    }

    public static void Nearby(in Enemy enemy,Vector2 listener)
    {
        if (_active is not {} s || enemy.Position.DistanceSquaredTo(listener)>420*420) return;
        double now=Time.GetTicksMsec();
        if (now<s._quiet) return;
        foreach (var voice in s._near)
        {
            if (voice.Playing) continue;
            s._quiet=now+1100+s._random.Next(900);
            var cue=enemy.Windup>0 ? Cue.EnemyCast : enemy.Type.Role==Role.Heavy ||
                enemy.Type.Tactic==Tactic.Rage ? Cue.Growl : Cue.Footfall;
            voice.Stream=s._clips[cue];
            voice.GlobalPosition=enemy.Position;
            voice.VolumeDb=-9;
            voice.PitchScale=.78f+(enemy.Type.Faction?.Index ?? 0)*.085f;
            voice.Play();
            break;
        }
    }

    public override void _Notification(int what)
    {
        if (what==NotificationWMCloseRequest) Close();
    }

    public void Close()
    {
        if (_active!=this) { GetTree().Quit(); return; }
        StopPlayback();
        GetTree().CreateTimer(.2).Timeout+=()=>GetTree().Quit();
    }

    private void StopPlayback()
    {
        _music.Stop();
        _air.Stop();
        foreach (var voice in _voices) voice.Stop();
        foreach (var voice in _near) voice.Stop();
        _active=null;
    }

    public override void _ExitTree()
    {
        GetTree().AutoAcceptQuit=true;
        if (_active==this) StopPlayback();
    }
}
