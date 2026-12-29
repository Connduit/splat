using Godot;
using System;
using System.IO;
using System.Linq;

public partial class GameShell : Node
{
    public Profile Account { get; private set; } = null!;
    private ProfileStore _store = null!;
    private string _directory = "";
    private readonly Sound _sound = new();
    private readonly ConfigFile _preferences = new();
    private readonly CanvasLayer _ui = new() { Layer = 15 };
    private readonly ColorRect _panel = new() { Size = new(1280,720), Color = new Color("101728fa") };
    private readonly Control _hint = new() { Position = new(22,20), MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly StyleBoxFlat _havenFrame = Art.Frame("101722f2");
    private string _station="", _saveWarning="";
    private Haven? _haven;
    private SurvivalMode? _mode;
    private string _message = "";
    private bool _unsaved;
    private int _slot;
    private bool _hard;
    private Service _page;
    private Action? _back;
    private bool _main;

    public override void _Ready()
    {
        _directory = ProjectSettings.GlobalizePath("user://");
        if (OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--playtest"))
            _directory = Path.Combine(_directory, "playtest");
        Directory.CreateDirectory(_directory);
        _preferences.Load(Path.Combine(_directory, "preferences.cfg"));
        _slot = Math.Clamp((int)_preferences.GetValue("game","slot", 1), 1, 3);
        AddChild(_sound);
        ApplyOptions(true);
        AddChild(_ui);
        _ui.AddChild(_hint);
        _panel.Theme = Ui.Theme;
        _panel.Color = new(Ui.Ink);
        _ui.AddChild(_panel);
        _hint.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        _hint.Draw += DrawHavenCard;
        MainMenu();
    }

    private void Preferences()
    {
        _preferences.SetValue("game", "slot", _slot);
        if (_preferences.Save(Path.Combine(_directory, "preferences.cfg")) != Error.Ok)
            _message = "Could not save settings";
    }

    private void Clear(bool framed=true,bool pause=true)
    {
        foreach (var child in _panel.GetChildren())
        {
            _panel.RemoveChild(child);
            child.QueueFree();
        }
        _panel.TextureFilter = CanvasItem.TextureFilterEnum.ParentNode;
        _panel.Position = Vector2.Zero;
        _panel.Scale = Vector2.One;
        _panel.Size = new(1280,720);
        _panel.Color = new(Ui.Ink);
        if (_haven != null || _mode != null)
        {
            _hint.Hide();
            if (framed) Ui.Window(_panel);
            else _panel.Color=Colors.Transparent;
        }
        _ui.Layer = 15;
        _pickerBounds = null;
        _mapOpen = false;
        _main = false;
        _back = null;
        if (!_panel.Visible) Ui.Reveal(_panel);
        _panel.Show();
        GetTree().Paused = pause;
    }

    private void Text(int x, int y, string value, int size = 17, string tint = Ui.Paper)
    {
        var label = new Label { Position = new(x,y), Text = value, Modulate = new Color(tint) };
        label.AddThemeFontSizeOverride("font_size", size);
        _panel.AddChild(label);
    }

    private ItemSlot Button(int x, int y, int width, string name, Action action, bool enabled = true,
        Item? item = null, bool selected = false, int glyph = -1)
    {
        var b = new ItemSlot { Item = item, Gear = item!=null ? _haven?.Actor.Gear : null, Text = name, Position = new(x,y), Size = new(width,42), Disabled = !enabled,
            FocusMode = Control.FocusModeEnum.All, ClipText = true,
            TooltipText = item == null ? "" : "Equipment" };
        b.AddThemeFontSizeOverride("font_size", 16);
        b.AddThemeColorOverride("font_color", item == null ? Colors.AliceBlue : LootView.Tint(item));
        if (item != null) Ui.Slot(b,item,selected);
        else Art.Dress(b,selected,glyph >= 0 ? Art.Icon(glyph) : null);
        b.Pressed += () => Sound.Play(Cue.Click);
        b.Pressed += () =>
        {
            var click = b.ClickAction(action);
            Callable.From(() => { if (IsInstanceValid(b) && b.IsInsideTree()) click(); }).CallDeferred();
        };
        _panel.AddChild(b);
        return b;
    }

    private void MainMenu()
    {
        Clear();
        _hint.Hide();
        _store = new ProfileStore(Path.Combine(_directory, $"slot-{_slot}"));
        _main = true;
        var mural = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Size = new(1280,720) };
        mural.Draw += () =>
        {
            var center = new Vector2(843,323);
            mural.DrawRect(new(0,0,1280,720),new Color("090f17"));
            mural.DrawTextureRect(Art.Halo,new(281,-226,1124,1124),false,new Color("467080cc"));
            for (int j = 0; j < 4; j++)
            {
                float r = 244 + j*34;
                mural.DrawArc(center,r,Mathf.Pi,Mathf.Tau,64,new Color("101925"),27);
                mural.DrawArc(center,r+14,Mathf.Pi,Mathf.Tau,64,new Color("49505a"),1);
                for (int i = 0; i <= 20; i++)
                {
                    var dir = Vector2.Left.Rotated(i*Mathf.Pi/20);
                    mural.DrawLine(center+dir*(r-14),center+dir*(r+14),new Color("090e17"),3);
                }
                foreach (int sign in new[]{-1,1})
                {
                    var pillar = center+Vector2.Right*sign*r;
                    mural.DrawLine(pillar,pillar+Vector2.Down*415,new Color("101925"),27);
                    for (int k = 0; k < 3; k++)
                        mural.DrawRect(new(pillar.X-17,324+k*125,34,12),new Color("25303b"));
                }
            }
            for (int step = 0; step < 8; step++)
            {
                float w = 190+30*step;
                mural.DrawRect(new(center.X-w,498+step*31,2*w,31),new Color("111b26"));
                mural.DrawLine(new(center.X-w,498+step*31),new(center.X+w,498+step*31),new Color("394553"),3);
            }
            mural.DrawTextureRect(Art.Halo,new(570,40,546,546),false,new Color("f3ae563d"));
            for (int i = 0; i < 12; i++)
            {
                float angle = i*Mathf.Pi/6;
                mural.DrawArc(center,165,angle+.035f,angle+.49f,20,new Color("c79858"),4);
                mural.DrawCircle(center + Vector2.Up.Rotated(angle)*184,3,new Color(Ui.Brass));
            }
            mural.DrawArc(center,175,0,Mathf.Tau,100,new Color("936f42"),1);
            mural.DrawTextureRectRegion(Art.Heroes,new(715,195,256,320),new(0,0,32,40));
            var rng = new Random(17);
            for (int i = 0; i < 63; i++)
                mural.DrawCircle(new(rng.Next(537,1170),rng.Next(58,590)),rng.Next(1,3),new Color("edbc7777"));
            mural.DrawLine(new(91,196),new(420,196),new Color("987547"),1);
        };
        _panel.AddChild(mural);
        Ui.Reveal(mural);
        Text(88,72,"S P L A T",66,Ui.Brass);
        Text(94,158,"THE WAYFARER’S REST",18,Ui.Muted);
        var saved = _store.Exists ? _store.Read() : null;
        if (saved != null) Account = saved;
        else if (_store.Exists) _message = _store.Error;
        bool playable = saved?.HasCharacters == true;
        Button(92,245,320,"Continue",Load,playable,selected:playable);
        if (playable) Button(92,305,320,"Characters",Roster);
        else Button(92,305,320,"New Character",()=>Creation(saved==null,Calling.All[0],""),
            saved!=null || !_store.Exists);
        Button(92,365,320, "Settings", Settings);
        Button(92,425,320, "Exit", _sound.Close);
        Text(92,666,Short(_message),Ui.Small,"ffb28d");
    }

    private static string Short(string value) => value.Length <= 110 ? value : value[..107] + "...";

    private void Load()
    {
        var profile = _store.Read();
        if (profile == null || !profile.HasCharacters)
        {
            if (_haven != null) { _message = _store.Error; Render(); return; }
            _message = $"Unable to load. {_store.Error}";
            MainMenu();
            return;
        }
        Account = profile;
        _unsaved = false;
        _message = "";
        Return();
    }

    public bool Save(bool create = false)
    {
        var prior=Account.History.Titles.ToHashSet();
        _unsaved = !_store.Save(Account, create);
        if (!_unsaved)
        {
            var earned=Feat.All.Where(f=>!prior.Contains(f.Id) && Account.History.Titles.Contains(f.Id)).ToArray();
            if (earned.Length>0)
            {
                var toast=new Label { Text="◆   Title earned    /    "+string.Join("  ·  ",earned.Select(f=>f.Title)),
                    Position=new(370,80),Size=new(540,40),HorizontalAlignment=HorizontalAlignment.Center,
                    Modulate=new(Ui.Brass),MouseFilter=Control.MouseFilterEnum.Ignore };
                toast.AddThemeStyleboxOverride("normal",Art.Frame("111824ed"));
                _ui.AddChild(toast);
                GetTree().CreateTimer(3).Timeout+=toast.QueueFree;
            }
        }
        if (_unsaved) _message = "Save failed. " + _store.Error;
        return !_unsaved;
    }

    private void LeaveHub()
    {
        if (_haven != null) { RemoveChild(_haven); _haven.QueueFree(); _haven = null; }
        _hint.Hide();
    }

    public void Return()
    {
        Sound.Scene(Score.Haven);
        if (_mode != null)
        {
            if (_unsaved) Save();
            RemoveChild(_mode);
            _mode.QueueFree();
            _mode = null;
        }
        LeaveHub();
        _haven = GD.Load<PackedScene>("res://Scenes/Haven.tscn").Instantiate<Haven>();
        _haven.ProcessMode = ProcessModeEnum.Pausable;
        _haven.Actor.Gear = Account.Pack;
        AddChild(_haven);
        _haven.AddChild(new InventoryView { Player = _haven.Actor, Hub = this });
        Resume();
    }

    private void Resume()
    {
        _panel.Hide();
        _hint.Show();
        GetTree().Paused = false;
        _page = Service.None;
        RefreshActor();
    }

    private string _pointHint="";
    public void RefreshActor()
    {
        _haven!.RefreshLoadout();
        var h=Account.Hero;
        int available=h.PassivePoints+h.AttributePoints+h.Mastery.Free+SkillPoints(h)+
            (h.Level>=h.Class.PrimaryLevel ? h.Points : 0);
        _pointHint=available>0 ? $"Talent Atlas   ·   {available} unspent" : "";
        _hint.QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (!GetTree().Paused && (_haven!=null && !_haven.Practicing || _mode?.Run?.State==RunState.Active))
            Account.Hero.Records.Seconds+=delta;
        if (_haven == null || _panel.Visible) return;
        _hint.Visible = !GetTree().Paused;
        _hint.Scale=Vector2.One*(.9f*Ui.Scale);
        var key = _haven.Nearest();
        bool hints = (bool)_preferences.GetValue("game","hints",true);
        string station=hints && key!=Service.None ? Haven.Stations.First(s=>s.Page==key).Name : "";
        string warning=_unsaved ? Short(_message) : "";
        if (_station==station && _saveWarning==warning) return;
        _station=station;
        _saveWarning=warning;
        _hint.QueueRedraw();
    }

    private void DrawHavenCard()
    {
        if (_haven==null) return;
        var h=Account.Hero;
        var font=ThemeDB.FallbackFont;
        var gold=new Color(Ui.Brass);
        int width=Math.Max(292,160+Mathf.CeilToInt(font.GetStringSize(h.Name,fontSize:20).X));
        int height=80+(_pointHint=="" ? 0 : 31)+(_station=="" ? 0 : 31);
        _hint.DrawStyleBox(_havenFrame,new(0,0,width,height));
        _hint.DrawLine(new(14,1),new(width-14,1),gold);
        _hint.DrawRect(new(12,12,56,56),new Color("080e17"));
        _hint.DrawRect(new(12,12,56,56),new Color("97784d"),false);
        Adventurer.Paint(_hint,Account.Pack,h.Style,0,0,Vector2.Down,new(40,57),0,Colors.White,.62f);
        _hint.DrawString(font,new(81,32),"HAVEN   /   "+h.Class.Name.ToUpperInvariant(),fontSize:13,modulate:gold);
        _hint.DrawString(font,new(81,58),h.Name,fontSize:20,modulate:new(Ui.Paper));
        _hint.DrawString(font,new(width-77,57),$"Lv. {h.Level}",HorizontalAlignment.Right,62,15,new(Ui.Muted));
        int y=80;
        void Row(string action,string text,Color color)
        {
            if (text=="") return;
            _hint.DrawLine(new(13,y),new(width-13,y),new Color("39434c"));
            _hint.DrawString(font,new(15,y+20),text,fontSize:14,modulate:color);
            _hint.DrawString(font,new(width-98,y+20),Binding(action),HorizontalAlignment.Right,83,14,gold);
            y+=31;
        }
        Row("passives",_pointHint,new(Ui.Paper));
        Row("interact",_station,new(Ui.Jade));
        if (_saveWarning!="")
            _hint.DrawMultilineString(font,new(0,height+22),_saveWarning,width:width,fontSize:15,modulate:Colors.Salmon);
    }

    internal bool IsPanelShortcut(InputEventKey key) =>
        (_haven != null || _mode?.Run.State == RunState.Active) &&
        (Shortcut(key,"skills") || Shortcut(key,"passives") ||
         _haven != null && key.Keycode == Key.G ||
         _mode?.Trip != null && Shortcut(key,"dungeon_map"));

    internal bool LeavePanelForInventory()
    {
        if (!_panel.Visible || _capture != null || (_haven == null && _mode?.Run.State != RunState.Active))
            return false;
        if (_haven != null) Resume();
        else ContinuePlay();
        return true;
    }

    public override void _Input(InputEvent input)
    {
        if (_panel.Visible && _pickerBounds is {} bounds && input is InputEventMouseButton { Pressed:true } click &&
            (click.ButtonIndex==MouseButton.Right || click.ButtonIndex==MouseButton.Left && !bounds.HasPoint(click.Position)))
        {
            ContinuePlay();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_capture != null && input is InputEventKey { Pressed: true, Echo: false } pressed) { Capture(pressed); return; }
        if (input is not InputEventKey { Pressed:true, Echo:false } key) return;
        if (_panel.Visible && GetViewport().GuiGetFocusOwner() is LineEdit && key.Keycode!=Key.Escape) return;
        if (_panel.Visible && !(_mapOpen && Shortcut(key,"dungeon_map")) && IsPanelShortcut(key))
            ContinuePlay();
        if (_panel.Visible)
        {
            if (_main && OS.IsDebugBuild() && key.CtrlPressed && key.Keycode == Key.P)
            {
                GetTree().Paused = false;
                GetTree().ChangeSceneToFile("res://Scenes/Survival.tscn");
            }
            else if (key.Keycode == Key.Escape || _mode != null && (Shortcut(key,"pause_game") ||
                _mapOpen && Shortcut(key,"dungeon_map")))
            {
                if (_back != null) _back();
                else if (_haven != null) Resume();
            }
            else return;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (GetTree().Paused) return;
        if (_mode != null)
        {
            if (_mode.Run.State != RunState.Active) return;
            if (key.Keycode == Key.Escape || Shortcut(key,"pause_game")) Pause();
            else if (Shortcut(key,"passives")) OpenTree("shared");
            else if (Shortcut(key,"skills")) RunSkills(_mode);
            else if (Shortcut(key,"dungeon_map") && _mode.Trip != null) Map(_mode.Trip);
            else return;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_haven == null) return;
        var page = Shortcut(key,"interact") ? _haven.Nearest() :
            Shortcut(key,"skills") ? Service.Skills :
            Shortcut(key,"passives") ? Service.Training :
            key.Keycode == Key.F2 ? Service.Stash :
            key.Keycode == Key.F3 ? Service.Merchant :
            key.Keycode == Key.F4 ? Service.Forge :
            key.Keycode == Key.F5 ? Service.Stylist :
            key.Keycode == Key.F6 ? Service.Archive :
            key.Keycode == Key.F7 ? Service.Range :
            key.Keycode == Key.F8 ? Service.Alchemist :
            key.Keycode == Key.F9 ? Service.Builds :
            key.Keycode == Key.G ? Service.Gate :
            OS.IsDebugBuild() && key.CtrlPressed && key.Keycode == Key.P ? Service.Debug : Service.None;
        if (_haven.Practicing && (key.Keycode==Key.Escape || page!=Service.None))
        {
            RefreshActor();
            if (key.Keycode==Key.Escape) { GetViewport().SetInputAsHandled(); return; }
        }
        if (key.Keycode == Key.Escape || Shortcut(key,"pause_game")) Pause();
        else if (page != Service.None)
        {
            if (page == Service.Training)
            {
                OpenTree("shared");
                GetViewport().SetInputAsHandled();
                return;
            }
            if (page==Service.Stash) { _stashPage=0; _vaultSearch=""; _minimum=Quality.Common; }
            if (page == Service.Merchant)
            {
                _buyback.Clear();
                _stock = null;
                _selling = false;
            }
            if (page == Service.Skills)
            {
                ResetLibrary();
                _preview = SkillCatalog.All.Single(s => s.Id == Account.Hero.Class.ManualSkill);
            }
            if (!_unsaved) _message = "";
            if (page==Service.Forge)
            {
                int count=Account.Pack.RecycleRewards(Account.Hero.Filter);
                if (count>0)
                {
                    Save();
                    _message=$"Recycled {count} extracted items";
                }
            }
            _page = page;
            _selected = -1;
            Render();
        }
        else return;
        GetViewport().SetInputAsHandled();
    }
}
