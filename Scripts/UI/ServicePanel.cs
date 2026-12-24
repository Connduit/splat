using Godot;
using System;
using static MenuStyle;

public partial class ServicePanel : ColorRect
{
    private Crypt _crypt = null!;
    private Player _player = null!;
    private CharacterBuild Build => _player.Build;
    private readonly Panel _frame = new() { Size = new(820,550) };
    private readonly Label _balance = new() { Position = new(35,75), Modulate = new Color("edc68e") };
    private readonly Label _message = new() { Position = new(35,488) };
    private Control _page = new();
    private Service _role;
    private bool _selling;
    private Gear? _selected;

    public void Bind(Crypt crypt)
    {
        _crypt = crypt;
        _player = crypt.GetNode<Player>("Player");
        ProcessMode = ProcessModeEnum.WhenPaused;
        Color = new Color("08060bcc");
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Hide();
        _frame.AddThemeStyleboxOverride("panel", Frame("15121c","bd9058"));
        AddChild(_frame);
        _frame.SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        _frame.AddChild(_balance);
        _frame.AddChild(_message);
        _frame.AddChild(_page);
        ActionButton(_frame, "Leave", 650, 470, 135, Close);
        foreach (var role in Enum.GetValues<Service>())
        {
            var position = role == Service.Caller ? new Vector2(-1070, 0)
                : new Vector2(-920, role == Service.Merchant ? -88 : 88);
            crypt.AddChild(new Resident { Name = role.ToString(), Role = role, Position = position, Talk = Open });
        }
    }

    private void Open(Service role)
    {
        _role = role;
        _selling = false;
        GetTree().Paused = true;
        Show();
        Refresh();
    }

    private void Refresh(string message = "")
    {
        _selected = null;
        _message.Text = message;
        _balance.Text = $"{_role}     ·     {Build.Gold} gold     ·     Pack {Build.Items.Count}/{CharacterBuild.Capacity}     ·     {Build.Potions} potions";
        _frame.RemoveChild(_page);
        _page.QueueFree();
        _page = new Control();
        _frame.AddChild(_page);
        if (_role == Service.Caller)
        {
            Heading("Vey   /   Wave Caller");
            int left = _crypt.Remaining;
            _page.AddChild(new Label
            {
                Position = new(0,190), Size = new(820,60),
                HorizontalAlignment = HorizontalAlignment.Center,
                Text = left == 0
                    ? $"Wave {_crypt.Wave} cleared. Shall I wake the next patrol?"
                    : $"Wave {_crypt.Wave}   ·   Hollows remaining: {left}\nClear the crypt before calling another wave."
            });
            var start = ActionButton(_page, "StartWave", 220, 280, 380, () =>
            {
                if (_crypt.StartNextWave()) Close();
            }, true);
            start.Text = $"Start wave {_crypt.Wave + 1}";
            start.Disabled = left != 0;
            return;
        }
        if (_role == Service.Merchant)
        {
            Heading("Mara   /   Trade");
            ActionButton(_page, "Buy", 485, 15, 140, () => { _selling = false; Refresh(); }, !_selling);
            ActionButton(_page, "Sell", 640, 15, 140, () => { _selling = true; Refresh(); }, _selling);
            if (!_selling)
            {
                foreach (var stock in Enum.GetValues<Stock>())
                {
                    var item = Trade.Create(stock);
                    var button = ActionButton(_page, "Buy" + stock, 90, 135 + 76 * (int)stock, 640, () =>
                    {
                        if (Build.Buy(stock)) Refresh("Purchase complete.");
                        else _message.Text = Build.Gold < Trade.Price(stock) ? "Not enough gold." : "Backpack full.";
                    });
                    var description = item == null ? "Potion   ·   Heal 35" :
                        $"{item.Name}   ·   Magic {item.Slot}   ·   {item.Bonus.Description}";
                    button.Text = $"{description}      /      {Trade.Price(stock)} gold";
                }
                return;
            }
        }
        else Heading("Bram   /   Improve gear");

        var confirm = ActionButton(_page, "ConfirmTrade", 35, 392, 750, Commit, true);
        confirm.Text = _selling ? "Choose an unequipped item to sell" : "Choose a Common or Magic item to upgrade";
        confirm.Disabled = true;
        for (int i = 0; i < Build.Items.Count; i++)
        {
            var item = Build.Items[i];
            var button = ActionButton(_page, "Item" + i, 35 + i%4*190, 115 + i/4*66, 180, () =>
            {
                _selected = item;
                confirm.Disabled = false;
                confirm.Text = _selling ? $"Sell {item.Name} for {Trade.Value(item)} gold" :
                    $"Upgrade {item.Name} to {Trade.Improve(item).Quality}   ·   {Trade.Improve(item).Bonus.Description}   /   {Trade.ForgeCost(item)} gold";
            });
            button.Text = $"{item.Name}\n{item.Bonus.Description}";
            button.TooltipText = $"{item.Quality} {item.Slot}" + (Build.Equipped(item) ? " (equipped)" : "");
            button.AddThemeFontSizeOverride("font_size",14);
            button.AddThemeColorOverride("font_color", LootDrop.Tint(item.Quality));
            button.Disabled = _selling ? Build.Equipped(item) : item.Quality == Quality.Rare;
        }
    }

    private void Heading(string text)
    {
        var label = new Label { Text = text, Position = new(35,23) };
        label.AddThemeFontSizeOverride("font_size",24);
        _page.AddChild(label);
    }

    private void Commit()
    {
        if (_selected == null) return;
        if (_selling && Build.Sell(_selected)) Refresh("Item sold.");
        else if (!_selling && Build.Forge(_selected)) Refresh("Gear improved.");
        else _message.Text = "Trade unavailable. Check your gold.";
    }

    private void Close()
    {
        Hide();
        GetTree().Paused = false;
    }

    public override void _Input(InputEvent input)
    {
        if (!Visible || !input.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        Close();
    }
}
