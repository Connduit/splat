using Godot;
using System;
using System.Linq;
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
    private enum Mode { Buy, Sell, Skills, Upgrade, Recycle, QuickRecycle, Craft, Orbs, Gear, Currency }
    private Mode _mode;
    private bool _quickSell;
    private Quality _quality;
    private Orb _orb;
    private Gear? _selected;
    private Gear? _hovered;
    private readonly Label _ranges = new() { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
    private bool _shift;

    private void TrackGear(Control control, Gear item)
    {
        control.MouseEntered += () =>
        {
            _hovered = item;
            _ranges.Text = $"{item.Name}  ·  Lv {item.RequiredLevel}\n{item.Ranges}";
            _ranges.Visible = _shift || Input.IsKeyPressed(Key.Shift);
        };
        control.MouseExited += () =>
        {
            _hovered = null;
            _ranges.Hide();
        };
    }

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
        _ranges.AddThemeStyleboxOverride("normal", Frame("100f16", "bd9058"));
        _ranges.Position = new(6,234);
        _ranges.AddThemeFontSizeOverride("font_size", 12);
        AddChild(_ranges);
        _frame.AddChild(_balance);
        _frame.AddChild(_message);
        _frame.AddChild(_page);
        ActionButton(_frame, "Leave", 650, 470, 135, Close);
        foreach (var role in Enum.GetValues<Service>())
        {
            var position = role == Service.Chest ? new Vector2(-870, 0)
                : role == Service.Caller ? new Vector2(-1070, 0)
                : new Vector2(-920, role == Service.Merchant ? -88 : 88);
            crypt.AddChild(new Resident { Name = role.ToString(), Role = role, Position = position, Talk = Open });
        }
    }

    public void Open(Service role)
    {
        _quickSell = false;
        _role = role;
        _mode = role switch { Service.Merchant => Mode.Buy, Service.Chest => Mode.Gear, _ => Mode.Upgrade };
        GetTree().Paused = true;
        Show();
        Refresh();
    }

    private void Refresh(string message = "")
    {
        _hovered = null;
        _ranges.Hide();
        _selected = null;
        _message.Text = message;
        _balance.Text = $"{_role}     ·     {Build.Gold} gold     ·     Pack {Build.Items.Count}/{CharacterBuild.Capacity}     ·     {Build.Potions} potions     ·     {Build.Materials}";
        _frame.RemoveChild(_page);
        _page.QueueFree();
        _page = new Control();
        _frame.AddChild(_page);
        if (_role == Service.Chest)
        {
            Chest();
            return;
        }
        if (_role == Service.Caller)
        {
            Heading("Vey   /   Wave Caller");
            int left = _crypt.Remaining;
            var guardian = Crypt.GuardianName(_crypt.Wave + 1);
            string goal = left == 0 ? "Wave cleared. Prepare your gear." : $"Hollows remaining   ·   {left}";
            _page.AddChild(new Label
            {
                Position = new(0,144), Size = new(820,120),
                HorizontalAlignment = HorizontalAlignment.Center,
                Text = $"{_crypt.Location}\n\n{goal}\n\n" +
                    (guardian == null ? "Guardians arrive on waves 5, 10 and 15." : $"Next guardian   ·   {guardian}")
            });
            if (_crypt.Wave < Crypt.FinalWave)
            {
                var start = ActionButton(_page, "StartWave", 100, 365, 335, () =>
                {
                    if (_crypt.StartNextWave()) Close();
                });
                start.Text = $"Start wave {_crypt.Wave + 1}   ·   {_crypt.NextWaveSize} Hollows";
                start.Disabled = left != 0;
                var auto = ActionButton(_page, "AutoWaves", 450, 365, 270, () =>
                {
                    _crypt.SetAutoWaves(!_crypt.AutoWaves);
                    Refresh(_crypt.AutoWaves ? "Auto waves enabled. Leave to resume." : "Auto waves disabled.");
                }, _crypt.AutoWaves);
                auto.Text = $"Auto waves   ·   {(_crypt.AutoWaves ? "On" : "Off")}   ·   {Crypt.WaveDelay}s";
            }
            return;
        }
        if (_role == Service.Merchant)
        {
            Heading("Mara   /   Trade");
            Tabs(Mode.Buy, Mode.Sell, Mode.Skills);
            if (_mode == Mode.Skills)
            {
                SkillShop();
                return;
            }
            if (_mode == Mode.Buy)
            {
                foreach (var stock in Enum.GetValues<Stock>())
                {
                    var item = Build.Offer(stock);
                    var button = ActionButton(_page, "Buy" + stock, 35, 112 + 66 * (int)stock, 750, () =>
                    {
                        if (Build.Buy(stock)) Refresh("Purchase complete.");
                        else _message.Text = Build.Gold < Trade.Price(stock) ? "Not enough gold." : "Backpack full.";
                    });
                    if (item != null)
                    {
                        TrackGear(button, item);
                        var icon = new ItemSocket
                        {
                            Name = "Icon", Position = new(8,4), Size = new(44,44), Flat = true,
                            MouseFilter = MouseFilterEnum.Ignore, FocusMode = FocusModeEnum.None
                        };
                        icon.Display(item, false);
                        button.AddChild(icon);
                        button.AddThemeColorOverride("font_color", LootDrop.Tint(item.Quality));
                    }
                    var description = item == null ? "Potion   ·   Heal 35" :
                        $"{item.Name} · Lv {item.RequiredLevel} · {item.Quality} {Crafting.Label(item.Slot)}";
                    button.Text = $"{description}      /      {Trade.Price(stock)} gold";
                    if (item != null) button.Text += $"\n{item.Bonus.Description}";
                    button.AddThemeFontSizeOverride("font_size", 15);
                }
                var refresh = ActionButton(_page, "RefreshStock", 245, 392, 330, () =>
                {
                    if (Build.RefreshStock()) Refresh("New gear available.");
                });
                refresh.Text = $"Refresh gear   ·   {CharacterBuild.RefreshPrice} gold";
                refresh.Disabled = Build.Gold < CharacterBuild.RefreshPrice;
                return;
            }
        }
        else
        {
            Heading("Bram   /   Forge");
            Tabs(Mode.Upgrade, Mode.Recycle, Mode.QuickRecycle, Mode.Craft, Mode.Orbs);
            if (_mode == Mode.Orbs)
            {
                Orbs();
                return;
            }
            if (_mode == Mode.Craft)
            {
                Recipes();
                return;
            }
        }
        ItemGrid();
    }

    private void Tabs(params Mode[] modes)
    {
        for (int i = 0; i < modes.Length; i++)
        {
            var mode = modes[i];
            var tab = ActionButton(_page, mode.ToString(), 225 + i * 115, 15, 110,
                () => { _quickSell = false; _mode = mode; Refresh(); }, _mode == mode);
            if (mode == Mode.QuickRecycle) { tab.Text = "Quick Recycle"; tab.AddThemeFontSizeOverride("font_size", 14); }
        }
    }

    private void SkillShop()
    {
        var book = Build.Skills;
        _page.AddChild(new Label { Position = new(35,105), Text = "Equip gear first. Press G in play to manage linked sockets and keys." });
        foreach (var skill in Enum.GetValues<Skill>())
        {
            int y = 143 + (int)skill * 64;
            var info = book.Effective(skill);
            var text = new Label
            {
                Position = new(35,y+3), Modulate = new Color(info.Color),
                Text = $"{info.Name}     ·     {info.Mana} mana     ·     {info.Cooldown:0.##}s\n{book.Preview(skill, _player.Stats, Build.Damage)}   ·   {info.Description}"
            };
            text.AddThemeFontSizeOverride("font_size", 14);
            _page.AddChild(text);
            if (!book.Known(skill))
            {
                var buy = ActionButton(_page, "Learn" + skill, 550, y, 232, () =>
                {
                    if (Build.BuySkill(skill))
                        Refresh(book.Source(skill) == null ? "Gem stored. Equip gear and press G." : book.SlotOf(skill) < 0 ? "Learned. Choose a key to replace a skill." : $"Learned {info.Name}.");
                });
                buy.Text = $"Learn   ·   {info.Price} gold";
                buy.Disabled = Build.Gold < info.Price;
                continue;
            }
            if (book.Source(skill) == null)
            {
                _page.AddChild(new Label { Position = new(550,y+14), Text = "Stored   ·   Socket with G" });
                continue;
            }
            for (int i = 0; i < SkillBook.Keys.Length; i++)
            {
                int index = i;
                string key = SkillBook.Keys[i].ToString();
                var button = ActionButton(_page, skill + key, 550 + i*59, y, 54, () =>
                {
                    book.Equip(skill, index);
                    Refresh($"{info.Name} assigned to {key}.");
                }, book[index] == skill);
                button.Text = key;
                button.Size = new(54,52);
            }
        }
    }

    private bool _single;
    private void CurrencyTab()
    {
        var quantity = ActionButton(_page, "TransferQuantity", 35, 106, 230, () =>
        {
            _single = !_single;
            Refresh();
        });
        quantity.Text = _single ? "Move one" : "Move full stack";
        quantity.Size = new(230,40);
        _page.AddChild(new Label { Position = new(292,114), Text = "Tap Pack to deposit   ·   Tap Chest to withdraw" });
        foreach (var currency in Enum.GetValues<Currency>())
        {
            int x = 35 + (int)currency % 3 * 254;
            int y = 156 + (int)currency / 3 * 102;
            var title = new Label
            {
                Text = currency == Currency.Scroll ? "Identification scroll" : currency.ToString(),
                HorizontalAlignment = HorizontalAlignment.Center, Position = new(x,y), Size = new(240,26),
                Modulate = new Color("efc587")
            };
            _page.AddChild(title);
            void Stack(bool deposit)
            {
                int count = Build.Amount(currency, !deposit);
                var button = ActionButton(_page, (deposit ? "Deposit" : "Withdraw") + currency,
                    x + (deposit ? 0 : 122), y + 28, 118, () =>
                    {
                        Build.MoveCurrency(currency, deposit, _single ? 1 : int.MaxValue);
                        Refresh();
                    });
                button.Text = $"{(deposit ? "Pack" : "Chest")}  {count}";
                button.Disabled = count == 0;
            }
            Stack(true);
            Stack(false);
        }
        _message.Text = "Withdraw stored currency before spending it.";
    }

    private void Chest()
    {
        Heading("Run chest");
        Tabs(Mode.Gear, Mode.Currency);
        if (_mode == Mode.Currency)
        {
            CurrencyTab();
            return;
        }
        void Grid(bool deposit, int x)
        {
            var items = deposit ? Build.Items : Build.Stash;
            int capacity = deposit ? CharacterBuild.Capacity : CharacterBuild.StashCapacity;
            string title = deposit ? "Backpack   →   Deposit" : "Chest   →   Withdraw";
            _page.AddChild(new Label { Position = new(x,112), Text = $"{title}     {items.Count}/{capacity}" });
            for (int i = 0; i < capacity; i++)
            {
                var item = items.ElementAtOrDefault(i);
                var button = new ItemSocket
                {
                    Name = (deposit ? "Deposit" : "Withdraw") + i, Flat = true,
                    Position = new(x + i % 8 * 46,148 + i / 8 * 46), Size = new(43,43),
                    TooltipText = item?.Details ?? ""
                };
                _page.AddChild(button);
                button.Display(item, false);
                if (item != null) TrackGear(button, item);
                if (item != null) button.Pressed += () =>
                {
                    if (Build.Transfer(item, deposit)) Refresh($"{item.Name} moved.");
                    else _message.Text = deposit ? "Chest full." : "Backpack full.";
                };
            }
            var summary = new Label { Position = new(x,345),
                Text = $"{Build.Amount(Currency.Iron,!deposit)} iron   ·   {Build.Amount(Currency.Dust,!deposit)} dust   ·   {Build.Amount(Currency.Scroll,!deposit)} scrolls" };
            _page.AddChild(summary);
            ActionButton(_page, deposit ? "Deposit supplies" : "Withdraw supplies",
                x, 402, 365, () => { Build.TransferSupplies(deposit); Refresh(); });
        }
        if (_message.Text == "") _message.Text = "Supplies include materials, scrolls and orbs. Gold moves separately.";
        Grid(true, 35);
        Grid(false, 420);
    }

    private void Orbs()
    {
        foreach (var orb in Enum.GetValues<Orb>())
        {
            var button = ActionButton(_page, "Select" + orb, 35 + (int)orb * 152, 108, 144,
                () => { _orb = orb; Refresh(); }, _orb == orb);
            button.Text = $"{orb}\n×{Build.Count(orb)}";
            button.AddThemeFontSizeOverride("font_size", 14);
        }
        string effect = _orb switch
        {
            Orb.Transmutation => "Common → Magic",
            Orb.Alchemy => "Common → Rare",
            Orb.Regal => "Magic → Rare · adds resistance",
            _ => $"Reroll {Crafting.Requires(_orb)} modifiers"
        };
        var cost = Crafting.Price(_orb);
        var make = ActionButton(_page, "MakeOrb", 35, 175, 325, () =>
        {
            if (Build.MakeOrb(_orb)) Refresh($"Made one {_orb} orb.");
        });
        make.Text = $"Make {_orb}   ·   {cost}";
        make.AddThemeFontSizeOverride("font_size", 14);
        make.Disabled = !Build.Materials.Covers(cost);
        var apply = ActionButton(_page, "ApplyOrb", 375,175,410, () =>
        {
            if (_selected == null) return;
            int index = Build.ForgeItems.ToList().IndexOf(_selected);
            if (Build.ApplyOrb(_orb, _selected))
                Refresh(Build.ForgeItems.ElementAt(index).Details);
        }, true);
        apply.Text = effect + "   ·   Select gear";
        apply.AddThemeFontSizeOverride("font_size", 14);
        apply.Disabled = true;
        int i = 0;
        foreach (var item in Build.ForgeItems)
        {
            var button = new ItemSocket
            {
                Name = "OrbItem" + i, Flat = true, TooltipText = item.Details,
                Position = new(35 + i % 11 * 69, 246 + i / 11 * 69), Size = new(61,61)
            };
            _page.AddChild(button);
            button.Display(item, Build.Equipped(item));
            TrackGear(button, item);
            if (!item.Identified || item.Quality != Crafting.Requires(_orb)) button.Modulate = new Color("777777");
            button.Pressed += () =>
            {
                _selected = item;
                apply.Disabled = !item.Identified || item.Quality != Crafting.Requires(_orb) || Build.Count(_orb) == 0;
                apply.Text = $"Apply · {effect}";
                _message.Text = item.Details;
            };
            i++;
        }
        if (_message.Text == "") _message.Text = "Select an orb, then gear. Linked gems stay socketed.";
    }

    private void Recipes()
    {
        foreach (var quality in Enum.GetValues<Quality>())
        {
            var tab = ActionButton(_page, quality.ToString(), 100 + (int)quality * 210, 119, 200,
                () => { _quality = quality; Refresh(); }, _quality == quality);
            tab.AddThemeColorOverride("font_color", LootDrop.Tint(quality));
        }
        var cost = Crafting.Cost(_quality);
        var effect = _quality switch
        {
            Quality.Common => "Random base stat",
            Quality.Magic => "Random base stat and one bonus",
            _ => "Random base stat and two bonuses"
        };
        _page.AddChild(new Label { Position = new(100,187), Text = $"Lv {Build.Level}   ·   {effect}     /     Cost: {cost}" });
        foreach (var slot in Crafting.Bases)
        {
            var button = ActionButton(_page, "Craft" + slot, 35 + (int)slot % 3 * 255, 218 + (int)slot / 3 * 60, 240, () =>
            {
                var item = Build.Craft(slot, _quality);
                if (item != null) Refresh($"{item.Name}   ·   {item.Bonus.Description}");
            });
            button.Text = $"{Crafting.Name(slot)}   ·   {Crafting.Label(slot)}";
            button.AddThemeFontSizeOverride("font_size", 14);
            button.Disabled = !Build.Materials.Covers(cost) || Build.Items.Count >= CharacterBuild.Capacity;
        }
        if (Build.Items.Count >= CharacterBuild.Capacity) _message.Text = "Backpack full. Free a slot to craft.";
        else if (!Build.Materials.Covers(cost) && _message.Text == "") _message.Text = "Recycle spare gear to obtain more iron and dust.";
    }

    private void ItemGrid()
    {
        bool selling = _mode == Mode.Sell;
        if (selling)
        {
            var toggle = ActionButton(_page, "QuickSell", 35, 336, 220, () =>
            {
                _quickSell = !_quickSell;
                Refresh();
            }, _quickSell);
            toggle.Text = _quickSell ? "Quick Sell   ·   On" : "Quick Sell   ·   Off";
            toggle.Size = new(220,44);
        }
        bool recycling = _mode is Mode.Recycle or Mode.QuickRecycle;
        bool bulk = false;
        var confirm = ActionButton(_page, "ConfirmTrade", 35, 392, selling || recycling ? 550 : 750, () =>
        {
            if (bulk && recycling) Refresh($"Recovered {Build.RecycleAll()}.");
            else if (bulk) Refresh($"Sold spare gear for {Build.SellAll()} gold.");
            else Commit();
        }, true);
        if (selling || recycling)
        {
            var sale = Build.SalePreview();
            var all = ActionButton(_page, selling ? "SellAll" : "RecycleAll", 600, 392, 185, () =>
            {
                bulk = true;
                _selected = null;
                confirm.Disabled = false;
                confirm.Text = recycling ? $"Recycle {sale.Count} items for {Build.RecyclePreview()}?" : $"Confirm sale of {sale.Count} items for {sale.Gold} gold";
                _message.Text = "Includes unidentified items. Equipped gear stays.";
            });
            all.Text = recycling ? "Recycle All" : "Sell All";
            all.Disabled = sale.Count == 0;
        }
        confirm.Text = _mode switch
        {
            Mode.QuickRecycle => "Quick Recycle   ·   One click dismantles immediately",
            Mode.Sell when _quickSell => "Quick Sell active   ·   One click sells immediately",
            Mode.Sell => "Choose an unequipped item to sell",
            Mode.Recycle => "Choose an unequipped item to dismantle",
            _ => "Choose a Common or Magic item to upgrade"
        };
        confirm.Disabled = true;
        if ((selling && _quickSell) || _mode == Mode.QuickRecycle) confirm.AddThemeColorOverride("font_disabled_color", new Color("ffbb79"));
        var items = _mode == Mode.Upgrade ? Build.ForgeItems.ToArray() : Build.Items.ToArray();
        int columns = items.Length > 25 ? 7 : items.Length > 16 ? 5 : 4;
        int stride = 760 / columns;
        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            var button = ActionButton(_page, "Item" + i, 35 + i%columns*stride, 115 + i/columns*54, stride - 10, () =>
            {
                if (_mode == Mode.QuickRecycle)
                {
                    if (Build.Recycle(item)) Refresh($"Recovered {Crafting.Salvage(item.Quality)}.");
                    return;
                }
                if (selling && _quickSell)
                {
                    if (Build.Sell(item)) Refresh($"Sold {item.Name} for {Trade.Value(item)} gold.");
                    return;
                }
                bulk = false;
                _message.Text = "";
                _selected = item;
                confirm.Disabled = false;
                confirm.Text = _mode switch
                {
                    Mode.Sell => $"Sell {item.Name} for {Trade.Value(item)} gold",
                    Mode.Recycle => $"Destroy {item.Name} for {Crafting.Salvage(item.Quality)}",
                    _ => $"Upgrade to {Trade.Improve(item).Quality}   ·   {Trade.Improve(item).Bonus.Description}   /   {Trade.ForgeCost(item)} gold"
                };
            });
            string detail = _mode switch
            {
                Mode.Sell => $"{Trade.Value(item)} gold",
                Mode.Recycle or Mode.QuickRecycle => Crafting.Salvage(item.Quality).ToString(),
                _ => Build.Equipped(item) ? $"Worn · {item.Quality}" : item.Quality.ToString()
            };
            button.Text = $"{(item.Identified ? "" : "? ")}{item.Name}\n{detail}";
            TrackGear(button, item);
            button.TooltipText = item.Details + (Build.Equipped(item) ? " (equipped)" : "");
            button.AddThemeFontSizeOverride("font_size",columns > 5 ? 11 : 14);
            button.AddThemeColorOverride("font_color", LootDrop.Tint(item.Quality));
            button.Disabled = _mode == Mode.Upgrade ? !item.Identified || item.Quality == Quality.Rare : Build.Equipped(item);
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
        if (_mode == Mode.Sell && Build.Sell(_selected)) Refresh("Item sold.");
        else if (_mode == Mode.Recycle && Build.Recycle(_selected)) Refresh($"Recovered {Crafting.Salvage(_selected.Quality)}.");
        else if (_mode == Mode.Upgrade && Build.Forge(_selected)) Refresh("Gear improved.");
        else _message.Text = "Trade unavailable. Check your gold.";
    }

    private void Close()
    {
        _shift = false;
        Hide();
        GetTree().Paused = false;
    }

    public override void _Input(InputEvent input)
    {
        if (!Visible) return;
        if (input is InputEventKey key && (key.Keycode == Key.Shift || key.PhysicalKeycode == Key.Shift))
        {
            _shift = key.Pressed;
            _ranges.Visible = _shift && _hovered != null;
        }
        if (!input.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        Close();
    }
}
