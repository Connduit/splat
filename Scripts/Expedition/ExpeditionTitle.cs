using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Expedition;

public partial class ExpeditionTitle : Node
{
    internal string DirectoryPath = ProjectSettings.GlobalizePath("user://expeditions");
    internal string LegacyPath = ProjectSettings.GlobalizePath("user://expedition-v1.json");
    internal string Bindings = "user://expedition-keys.cfg";
    private readonly CharacterMenu _menu = new();
    private readonly CanvasLayer _layer = new();
    private Refuge? _session;

    public override void _Ready()
    {
        AddChild(_layer);
        var settings = new PauseMenu { ExpeditionMode = true, TitleOnly = true, BindingPath = Bindings };
        _menu.Profiles = Profiles;
        _menu.Settings = settings.OpenSettings;
        _menu.Play += Create;
        _menu.Continue += Enter;
        _layer.AddChild(_menu);
        _menu.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _layer.AddChild(settings);
    }

    private IEnumerable<(string Path, string Label)> Profiles()
    {
        var paths = Directory.Exists(DirectoryPath) ? Directory.GetFiles(DirectoryPath, "*.json") : [];
        if (File.Exists(LegacyPath)) paths = [.. paths, LegacyPath];
        foreach (var path in paths.OrderByDescending(File.GetLastWriteTimeUtc))
        {
            Profile hero;
            try { hero = Profile.Load(path); }
            catch (Exception ex)
            {
                GD.PushWarning(ex.Message);
                _menu.ShowError("A character could not be loaded.");
                continue;
            }
            yield return (path, $"{hero.Name}  ·  {hero.Origin ?? Archetype.Mage}  ·  Lv {hero.Level}  ·  {hero.Difficulty}");
        }
    }

    private void Create(Hero hero)
    {
        var path = Path.Combine(DirectoryPath, Guid.NewGuid() + ".json");
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            new Profile { Name = hero.Name, Origin = hero.Class, Difficulty = hero.Difficulty }.Save(path);
        }
        catch (Exception ex)
        {
            GD.PushWarning(ex.Message);
            _menu.ShowTitle();
            _menu.ShowError("Could not save the new character.");
            return;
        }
        Enter(path);
    }

    private void Enter(string path)
    {
        if (_session != null) return;
        if (!File.Exists(path))
        {
            _menu.ShowTitle();
            _menu.ShowError("The selected save is unavailable.");
            return;
        }
        _menu.Hide();
        _session = new Refuge { SavePath = path, Bindings = Bindings };
        _session.Leave += () =>
        {
            _session.QueueFree();
            _session = null;
            _menu.ShowTitle();
        };
        AddChild(_session);
    }
}
