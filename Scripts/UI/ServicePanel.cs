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
    private enum Mode { Buy, Sell, Skills, Supports, Upgrade, Recycle, Craft, Orbs, Gear, Currency, Gems }
    private Mode _mode;
    private bool _quick;
    private string _supportQuery = "";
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
            _ranges.Visible = _shift || Keybinds.Held(Command.Ranges);
        };
        control.MouseExited += () =>
        {
            _hovered = null;
            _ranges.Hide();
        };
    }

    private SharedChest _vault = null!;
    private bool _shared, _withdrawGems;
    private int _gemPage;

    public void Bind(Crypt crypt, string vaultPath)
    {
        _crypt = crypt;
        _player = crypt.GetNode<Player>("Player");
        _vault = new SharedChest(crypt, Build, vaultPath);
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
        _quick = false;
        _supportQuery = "";
        _shared = _crypt.BossCleared;
        _gemPage = 0;
        _withdrawGems = !_shared;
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
        _balance.Text = $"{_role}     ·     {Build.Gold} gold     ·     Pack {Build.Items.Count}/{CharacterBuild.Capacity}     ·     {Build.Materials}";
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
            if (_crypt.BossCleared)
            {
                ActionButton(_page, "Shared chest", 240, 288, 340, () => Open(Service.Chest), true);
                if (_crypt.Wave == Crypt.FinalWave)
                    ActionButton(_page, "Claim victory", 240, 365, 340, () => { _crypt.FinishRun(); Close(); });
            }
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
            Tabs(Mode.Buy, Mode.Sell, Mode.Skills, Mode.Supports);
            if (_mode == Mode.Supports)
            {
                SupportShop();
                return;
            }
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
                    var button = ActionButton(_page, "Buy" + stock, 35, 106 + 56 * (int)stock, 750, () =>
                    {
                        if (Build.Buy(stock)) Refresh("Purchase complete.");
                        else _message.Text = Build.Gold < Trade.Price(stock) ? "Not enough gold." : "Backpack full.";
                    });
                    if (item != null)
                    {
                        TrackGear(button, item);
                        AddIcon(button, item.Slot, item);
                        button.AddThemeColorOverride("font_color", LootDrop.Tint(item.Quality));
                    }
                    if (item == null) button.Disabled = !Build.CanRefill;
                    var description = item == null ? "Refill all equipped flasks" :
                        $"{item.Name} · Lv {item.RequiredLevel} · {item.Quality} {item.TypeLabel}";
                    button.Text = $"{description}      /      {Trade.Price(stock)} gold";
                    if (item != null) button.Text += $"\n{item.Bonus.Description}";
                    button.AddThemeFontSizeOverride("font_size", 15);
                }
                var refresh = ActionButton(_page, "RefreshStock", 35, 392, 320, () =>
                {
                    if (Build.RefreshStock()) Refresh("New gear available.");
                });
                refresh.Text = $"Refresh gear   ·   {CharacterBuild.RefreshPrice} gold";
                refresh.Disabled = Build.Gold < CharacterBuild.RefreshPrice;
                var scroll = ActionButton(_page, "BuyScroll", 370, 392, 415, () =>
                {
                    if (Build.BuyScroll()) Refresh($"Identification scrolls   ×{Build.Scrolls}");
                });
                scroll.Text = $"Identification scroll   ·   {CharacterBuild.ScrollPrice} gold   ·   ×{Build.Scrolls}";
                scroll.Disabled = Build.Gold < CharacterBuild.ScrollPrice;
                CurrencyIcon(scroll, Currency.Scroll, 8, 6);
                return;
            }
        }
        else
        {
            Heading("Bram   /   Forge");
            Tabs(Mode.Upgrade, Mode.Recycle, Mode.Craft, Mode.Orbs);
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
            ActionButton(_page, mode.ToString(), 225 + i * 115, 15, 110,
                () => { _quick = false; _mode = mode; Refresh(); }, _mode == mode);
        }
    }

    private void SupportShop()
    {
        _page.AddChild(new Label { Position = new(35,102), Text = "Socket a support beside an active gem in Gems. Each copy levels separately." });
        SupportList(_page, new(35,132), 750, 325, _supportQuery, value => _supportQuery = value, (parent, support) =>
        {
            int cost = SkillBook.Price(support);
            var row = new Label
            {
                Position = new(0,8), Modulate = new Color("9ae5c9"),
                Text = $"{support}  ×{Build.Skills.Copies(support).Count()}     ·     {SkillBook.Description(support)}"
            };
            row.AddThemeFontSizeOverride("font_size", 15);
            parent.AddChild(row);
            var buy = ActionButton(parent, "Buy" + support, 530,0,200, () =>
            {
                if (Build.BuySupport(support)) Refresh($"{support} stored. Open Gems to socket it.");
            });
            buy.Size = new(200,40);
            buy.Text = $"Buy   ·   {cost} gold";
            buy.Disabled = Build.Gold < cost;
        });
    }

    private void SkillShop()
    {
        var book = Build.Skills;
        _page.AddChild(new Label { Position = new(35,105), Text = "Buy a gem, then open Gems and socket it in equipped gear." });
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
                        Refresh($"{info.Name} stored. Open Gems to socket it.");
                });
                buy.Text = $"Buy   ·   {info.Price} gold";
                buy.Disabled = Build.Gold < info.Price;
                continue;
            }
            if (book.Source(skill) == null)
            {
                _page.AddChild(new Label { Position = new(550,y+14), Text = "Stored   ·   Open Gems" });
                continue;
            }
            for (int i = 0; i < SkillBook.Keys.Length; i++)
            {
                int index = i;
                string key = Keybinds.Label(Command.Skill1 + i);
                var button = ActionButton(_page, skill.ToString() + SkillBook.Keys[i], 550 + i*59, y, 54, () =>
                {
                    book.Equip(skill, index);
                    Refresh($"{info.Name} assigned to {key}.");
                }, book[index] == skill);
                button.ClipText = true;
                button.Text = button.TooltipText = key;
                if (key.Length > 3) button.AddThemeFontSizeOverride("font_size", 10);
                button.Size = new(54,52);
            }
        }
    }

    private bool _single;
    private static void CurrencyIcon(Control parent, Currency kind, int x, int y)
    {
        var icon = new Control
        {
            Name = kind + "Icon", Position = new(x,y), Size = new(40,40),
            MouseFilter = MouseFilterEnum.Ignore
        };
        parent.AddChild(icon);
        icon.Draw += () =>
        {
            Color dark = new("241728"), shine = new("fff2c4");
            switch (kind)
            {
                case Currency.Gold:
                    for (int row = 0; row < 3; row++)
                    {
                        Vector2 center = new(17 + row * 3, 25 - row * 5);
                        icon.DrawCircle(center, 13, new Color("95451c"));
                        icon.DrawCircle(center, 11, new Color("f5b837"));
                        icon.DrawCircle(center, 8, shine, false, 1.5f, true);
                    }
                    icon.DrawColoredPolygon([new(23,9),new(27,15),new(23,21),new(19,15)], new Color("ad5c19"));
                    return;
                case Currency.Iron:
                    icon.DrawColoredPolygon([new(2,22),new(8,13),new(28,7),new(38,16),new(37,24),new(13,33),new(2,29)], new Color("607188"));
                    icon.DrawColoredPolygon([new(8,13),new(28,7),new(34,12),new(13,19)], new Color("e1eff7"));
                    icon.DrawColoredPolygon([new(13,19),new(34,12),new(38,20),new(14,28)], new Color("93a8b8"));
                    return;
                case Currency.Dust:
                    icon.DrawColoredPolygon([new(2,32),new(10,20),new(22,14),new(37,31),new(21,35)], new Color("945ec9"));
                    for (int i = 0; i < 17; i++) icon.DrawCircle(new(7 + i*11%27, 22 + i*7%11), 1.5f, new Color("e1b3fb"));
                    foreach (Vector2 p in new Vector2[] { new(10,12), new(21,6), new(31,15) })
                    {
                        icon.DrawLine(p-Vector2.Up*4, p+Vector2.Up*4, shine, 2);
                        icon.DrawLine(p-Vector2.Right*3, p+Vector2.Right*3, shine, 2);
                    }
                    return;
                case Currency.Scroll:
                    icon.DrawRect(new(9,6,22,27), new Color("e7c48c"));
                    foreach (int h in new[] { 6, 33 }) icon.DrawLine(new(6,h), new(34,h), new Color("b67f49"), 5);
                    for (int h = 12; h < 22; h+=4) icon.DrawLine(new(13,h), new(25,h), dark);
                    icon.DrawCircle(new(25,25), 6, new Color("a42836"));
                    icon.DrawCircle(new(25,25), 3, shine, false, 1);
                    return;
            }
            Color tint = new(kind switch
            {
                Currency.Transmutation => "6dbce5", Currency.Alteration => "63e9b6",
                Currency.Alchemy => "ffbe50", Currency.Regal => "c994fa", _ => "ff655f"
            });
            Vector2 middle = new(20,20);
            icon.DrawCircle(middle, 18, dark);
            icon.DrawCircle(middle, 16, tint, false, 2, true);
            icon.DrawCircle(middle, 13, new Color(tint, .3f));
            int sides = 3 + (int)kind - (int)Currency.Transmutation;
            for (int i = 0; i < sides; i++)
            {
                Vector2 point = middle + Vector2.Up.Rotated(Mathf.Tau*i/sides)*10;
                icon.DrawLine(middle, point, tint, 2, true);
                icon.DrawCircle(point, 2, shine);
            }
            icon.DrawCircle(middle, 4, shine);
        };
    }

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
            CurrencyIcon(_page, currency, x, y + 20);
            var title = new Label
            {
                Text = currency == Currency.Scroll ? "Identification scroll" : currency.ToString(),
                HorizontalAlignment = HorizontalAlignment.Center, Position = new(x+44,y), Size = new(196,26),
                Modulate = new Color("efc587")
            };
            _page.AddChild(title);
            void Stack(bool deposit)
            {
                int count = _shared && !deposit ? _vault.Count(currency) : Build.Amount(currency, !deposit);
                var button = ActionButton(_page, (deposit ? "Deposit" : "Withdraw") + currency,
                    x + (deposit ? 44 : 144), y + 28, 96, () =>
                    {
                        int amount = _single ? 1 : int.MaxValue;
                        if (_shared) _vault.MoveFunds(currency, deposit, amount);
                        else Build.MoveCurrency(currency, deposit, amount);
                        Refresh();
                    });
                button.Text = $"{(deposit ? "Pack" : "Chest")}\n{count}";
                button.AddThemeFontSizeOverride("font_size", 14);
                button.Disabled = count == 0 || (_shared && deposit && !_vault.CanDeposit);
            }
            Stack(true);
            Stack(false);
        }
        if (!_shared) _message.Text = "Withdraw stored currency before spending it.";
    }

    private void GemStorage()
    {
        var book = Build.Skills;
        var gems = (_withdrawGems ? _vault.Gems : book.Owned.Where(g => !book.Socketed(g))).ToArray();
        int pages = Math.Max(1, (gems.Length + 11) / 12);
        _gemPage = Math.Min(_gemPage, pages - 1);
        var toggle = ActionButton(_page, "GemTransfer", 35, 110, 290, () =>
        {
            _withdrawGems = !_withdrawGems;
            _gemPage = 0;
            Refresh();
        });
        toggle.Text = _withdrawGems ? "Show stored gems in bag" : "Show shared gems";
        var page = ActionButton(_page, "VaultPage", 598, 110, 185, () =>
        {
            _gemPage = (_gemPage + 1) % pages;
            Refresh();
        });
        page.Text = $"Page {_gemPage + 1} / {pages}";
        page.Disabled = pages == 1;
        _page.AddChild(new Label { Position = new(335,124), Text = _withdrawGems ? "Tap to withdraw" : "Tap to deposit" });
        int i = 0;
        foreach (var gem in gems.Skip(_gemPage * 12).Take(12))
        {
            var move = ActionButton(_page, "VaultGem" + i, 35 + i%3 * 252, 182 + i/3 * 68, 244, () =>
            {
                if (_vault.MoveGem(gem, !_withdrawGems)) Refresh($"{gem.Name} transferred.");
            });
            move.Text = $"{gem.Name}\n{gem.Progress}";
            move.AddThemeFontSizeOverride("font_size", 14);
            move.Disabled = _withdrawGems ? gem.Active is Skill skill && book.Known(skill) : !_vault.CanDeposit;
            i++;
        }
        if (gems.Length == 0) _page.AddChild(new Label { Position = new(120,255),
            Text = _withdrawGems ? "No shared gems." : "Remove gems from equipped gear before depositing them." });
    }

    private void Chest()
    {
        Heading(_shared ? "Shared chest" : "Run chest");
        var swap = ActionButton(_page, "ChestScope", 595, 15, 190, () =>
        {
            _shared = !_shared;
            _mode = Mode.Gear;
            Refresh();
        });
        swap.Text = _shared ? "View run chest" : "View shared chest";
        if (_shared)
        {
            Tabs(Mode.Gear, Mode.Currency, Mode.Gems);
            if (_vault.Error != "") _message.Text = _vault.Error;
            else if (_message.Text == "") _message.Text = _vault.CanDeposit
                ? "Saved on this device. Withdrawals remove items from shared storage."
                : "Withdraw anytime. Deposit after clearing waves 5, 10 or 15.";
            if (!_vault.Available) return;
            if (_mode == Mode.Gems) { GemStorage(); return; }
        }
        else Tabs(Mode.Gear, Mode.Currency);
        if (_mode == Mode.Currency)
        {
            CurrencyTab();
            return;
        }
        void Grid(bool deposit, int x)
        {
            var items = deposit ? Build.Items : _shared ? _vault.Items : Build.Stash;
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
                if (_shared && deposit && !_vault.CanDeposit) button.Disabled = true;
                if (item != null) button.Pressed += () =>
                {
                    if (_shared ? _vault.MoveGear(item, deposit) : Build.Transfer(item, deposit)) Refresh($"{item.Name} moved.");
                    else _message.Text = _shared && _vault.Error != "" ? _vault.Error : deposit ? "Chest full." : "Backpack full.";
                };
            }
            if (_shared) return;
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
        foreach (var slot in Crafting.Bases) Recipe(slot, (int)slot);
        Recipe(GearSlot.Weapon, Crafting.Bases.Length, true);
        var scroll = ActionButton(_page, "CraftScroll", 545, 398, 240, () =>
        {
            if (Build.MakeScroll()) Refresh($"Identification scrolls   ×{Build.Scrolls}");
        });
        scroll.Text = $"Identification scroll\n2 iron   ·   ×{Build.Scrolls}";
        scroll.AddThemeFontSizeOverride("font_size", 14);
        scroll.Disabled = !Build.Materials.Covers(CharacterBuild.ScrollCost);
        CurrencyIcon(scroll, Currency.Scroll, 6, 6);

        void Recipe(GearSlot slot, int index, bool twoHanded = false)
        {
            var button = ActionButton(_page, twoHanded ? "CraftGreatsword" : "Craft" + slot,
                35 + index % 3 * 255, 218 + index / 3 * 60, 240, () =>
            {
                var item = Build.Craft(slot, _quality, twoHanded);
                if (item != null) Refresh($"{item.Name}   ·   {item.Bonus.Description}");
            });
            AddIcon(button, slot, null);
            button.Text = twoHanded ? "Ember greatsword\n2H weapon" : slot == GearSlot.Weapon ? "Ember blade\n1H weapon" :
                $"{Crafting.Name(slot)}\n{Crafting.Label(slot)}";
            button.AddThemeFontSizeOverride("font_size", 14);
            button.Disabled = !Build.Materials.Covers(cost) || Build.Items.Count >= CharacterBuild.Capacity;
        }
        if (Build.Items.Count >= CharacterBuild.Capacity) _message.Text = "Backpack full. Free a slot to craft.";
        else if (!Build.Materials.Covers(cost) && _message.Text == "") _message.Text = "Recycle spare gear to obtain more iron and dust.";
    }

    private static void AddIcon(Button button, GearSlot slot, Gear? item)
    {
        int size = button.Size.X < 150 ? 32 : 44;
        var icon = new ItemSocket
        {
            Name = "Icon", Position = new(4,(52-size)/2), Size = new(size,size), Flat = true,
            Placeholder = slot, Preview = true, MouseFilter = MouseFilterEnum.Ignore, FocusMode = FocusModeEnum.None
        };
        icon.Display(item, false);
        button.AddChild(icon);
        button.ClipText = true;
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed" })
        {
            // ActionButton creates independent frames for each button.
            var style = button.GetThemeStylebox(state);
            style.ContentMarginLeft = size + 8;
            style.ContentMarginRight = 3;
        }
        button.AddThemeStyleboxOverride("disabled", button.GetThemeStylebox("normal"));
    }

    private void ItemGrid()
    {
        bool selling = _mode == Mode.Sell;
        bool recycling = _mode == Mode.Recycle;
        if (selling || recycling)
        {
            var toggle = ActionButton(_page, selling ? "QuickSell" : "QuickRecycle", 35, 336, 220, () =>
            {
                _quick = !_quick;
                Refresh();
            }, _quick);
            toggle.Text = $"Quick {_mode}   ·   {(_quick ? "On" : "Off")}";
            toggle.Size = new(220,44);
        }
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
            Mode.Recycle when _quick => "Quick Recycle   ·   One click dismantles immediately",
            Mode.Sell when _quick => "Quick Sell active   ·   One click sells immediately",
            Mode.Sell => "Choose an unequipped item to sell",
            Mode.Recycle => "Choose an unequipped item to dismantle",
            _ => "Choose a Common or Magic item to upgrade"
        };
        confirm.Disabled = true;
        if (_quick) confirm.AddThemeColorOverride("font_disabled_color", new Color("ffbb79"));
        var items = _mode == Mode.Upgrade ? Build.ForgeItems.ToArray() : Build.Items.ToArray();
        int columns = items.Length > 25 ? 7 : items.Length > 16 ? 5 : 4;
        int stride = 760 / columns;
        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            var button = ActionButton(_page, "Item" + i, 35 + i%columns*stride, 115 + i/columns*54, stride - 10, () =>
            {
                if (recycling && _quick)
                {
                    if (Build.Recycle(item)) Refresh($"Recovered {Crafting.Salvage(item.Quality)}.");
                    return;
                }
                if (selling && _quick)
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
                Mode.Recycle => Crafting.Salvage(item.Quality).ToString(),
                _ => Build.Equipped(item) ? $"Worn · {item.Quality}" : item.Quality.ToString()
            };
            AddIcon(button, item.Slot, item);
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
        if (Keybinds.Resolve(input) == Command.Ranges)
        {
            _shift = input.IsPressed();
            _ranges.Visible = _shift && _hovered != null;
        }
        if (!input.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        Close();
    }
}
