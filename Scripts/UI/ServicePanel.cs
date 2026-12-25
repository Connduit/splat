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
    private GearAttribute _attribute;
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
            _ranges.Text = $"{item.Name}  ·  {item.Requirements}\n{item.Ranges}";
            _ranges.Visible = _shift || Keybinds.Held(Command.Ranges);
        };
        control.MouseExited += () =>
        {
            _hovered = null;
            _ranges.Hide();
        };
    }

    private SharedChest _vault = null!;
    private bool _shared;
    private readonly InventoryView _bag = new() { Visible = false };
    private Control _footer = new();
    private bool CanDeposit => !_shared || _vault.CanDeposit;
    private int _gemPage;

    public void Bind(Crypt crypt, string vaultPath)
    {
        _crypt = crypt;
        _player = crypt.GetNode<Player>("Player");
        _vault = new SharedChest(crypt, Build, vaultPath);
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
        AddChild(_bag);
        _bag.Bind(_player, Close, null, Deposit);
        _bag.EquipmentChanged = () => Refresh();
        _bag.AddChild(_footer);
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
        _single = false;
        _bag.Visible = role == Service.Chest;
        _frame.Scale = _bag.Visible ? Vector2.One * .85f : Vector2.One;
        _frame.Position = (Size - _frame.Size * _frame.Scale) / 2;
        if (_bag.Visible) _frame.Position = new(15, _frame.Position.Y);
        _role = role;
        _mode = role switch { Service.Merchant => Mode.Buy, Service.Chest => Mode.Gear, _ => Mode.Upgrade };
        Show();
        Refresh();
    }

    private (int Wave, int Left) _callerState;

    public override void _Process(double delta)
    {
        if (Visible && _role == Service.Caller && _callerState != (_crypt.Wave, _crypt.Remaining))
            Refresh();
    }

    private void Refresh(string message = "")
    {
        _hovered = null;
        _ranges.Hide();
        _selected = null;
        _message.Text = message;
        _balance.Text = $"{_role}     ·     {Build.Gold} gold     ·     Pack {Build.UsedSlots}/{CharacterBuild.Capacity}     ·     {Build.Materials}";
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
            _callerState = (_crypt.Wave, left);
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
                    Refresh(_crypt.AutoWaves ? "Auto waves enabled." : "Auto waves disabled.");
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
                        $"{item.Name} · {item.Requirements} · {item.Quality} {item.TypeLabel}";
                    button.Text = $"{description}      /      {Trade.Price(stock)} gold";
                    if (item != null) button.Text += $"\n{item.EffectiveBonus(_player.Stats).Description}";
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
                scroll.Disabled = !Build.CanCarry(Currency.Scroll) || Build.Gold < CharacterBuild.ScrollPrice;
                CurrencyIcon(scroll, Currency.Scroll, 8, 6);
                return;
            }
        }
        else
        {
            Heading("Bram   /   Forge");
            Tabs(Mode.Upgrade, Mode.Recycle, Mode.Craft, Mode.Orbs);
            var identify = ActionButton(_page, "Identify All", 685, 15, 110, () =>
            {
                int count = Build.IdentifyAllAtForge();
                Refresh($"Identified {count} backpack {(count == 1 ? "item" : "items")} for free.");
            });
            identify.AddThemeFontSizeOverride("font_size", 14);
            identify.Disabled = !Build.Items.Any(item => !item.Identified);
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
        _page.AddChild(new Label { Position = new(35,102), Text = "Hover for price and effects. Click to buy. The number shows copies owned." });
        SupportGrid.Populate(_page, new(35,132), 750, 325, _supportQuery, value => _supportQuery = value, (parent, support) =>
        {
            int cost = SkillBook.Price(support);
            var buy = SupportGrid.Icon(parent, "Buy", support, Build.Skills.Copies(support).Count(), () =>
            {
                if (Build.BuySupport(support)) Refresh($"{support} stored. Open Gems to socket it.");
            });
            buy.Disabled = Build.Gold < cost;
        });
    }

    private void SkillShop()
    {
        var book = Build.Skills;
        _page.AddChild(new Label { Position = new(35,105), Text = "Click a gem to buy it. Open Gems to socket it in equipped gear." });
        foreach (var skill in Enum.GetValues<Skill>())
        {
            int x = 35 + (int)skill % 4 * 190;
            int y = 150 + (int)skill / 4 * 155;
            var info = book.Effective(skill);
            var tint = new Color(info.Color);
            bool owned = book.Known(skill);
            bool socketed = book.Source(skill) != null;
            var icon = ActionButton(_page, "Learn" + skill, x + 60, y, 58, () =>
            {
                if (Build.BuySkill(skill)) Refresh($"{info.Name} stored. Open Gems to socket it.");
            });
            icon.Text = "";
            icon.Size = new(58,58);
            icon.Disabled = owned || Build.Gold < info.Price;
            icon.AccessibilityName = info.Name;
            icon.TooltipText = $"{info.Name}   ·   {info.Price} gold   ·   {book.ActiveGem(skill)?.Progress ?? "Lv 1"}\n" +
                $"{info.Description}\n{book.Preview(skill, _player.Stats, Build.Damage)}   ·   {info.Mana} mana   ·   {info.Cooldown:0.##}s";
            icon.Draw += () =>
            {
                icon.DrawSetTransform(new(29,29));
                var edge = tint.Darkened(.25f);
                Vector2[] rim = [new(0,-26),new(19,-16),new(24,5),new(14,21),new(0,26),
                    new(-14,21),new(-24,5),new(-19,-16)];
                for (int j = 0; j < rim.Length; j++)
                {
                    var left = rim[j];
                    var right = rim[(j+1) % rim.Length];
                    icon.DrawColoredPolygon([left,right,right*.78f,left*.78f], j % 2 == 0 ? edge : edge.Darkened(.42f));
                }
                icon.DrawColoredPolygon(rim.Select(v => v*.78f).ToArray(), tint.Darkened(.82f));
                SkillSlot.DrawGlyph(icon, skill, tint);
                icon.DrawSetTransform(Vector2.Zero);
            };
            void Caption(string text, int top, Color color)
            {
                var label = new Label { Text = text, Position = new(x,top), Size = new(178,22),
                    HorizontalAlignment = HorizontalAlignment.Center, Modulate = color };
                label.AddThemeFontSizeOverride("font_size", 15);
                _page.AddChild(label);
            }
            Caption(info.Name, y + 62, tint);
            if (!socketed)
            {
                Caption(owned ? "Stored" : $"{info.Price} gold", y + 88,
                    !owned && icon.Disabled ? new Color("ee9282") : new Color("edc68e"));
                continue;
            }
            for (int i = 0; i < SkillBook.Keys.Length; i++)
            {
                int index = i;
                string key = Keybinds.Label(Command.Skill1 + i);
                var button = ActionButton(_page, skill.ToString() + SkillBook.Keys[i], x + i*45, y + 89, 42, () =>
                {
                    book.Equip(skill, index);
                    Refresh($"{info.Name} assigned to {key}.");
                }, book[index] == skill);
                button.ClipText = true;
                button.Text = button.TooltipText = key;
                if (key.Length > 3) button.AddThemeFontSizeOverride("font_size", 10);
                button.Size = new(42,34);
            }
        }
    }

    private bool _single;
    private void MoveGear(Gear item, bool deposit)
    {
        if (_shared ? _vault.MoveGear(item, deposit) : Build.Transfer(item, deposit)) Refresh($"{item.Name} moved.");
        else _message.Text = _shared && _vault.Error != "" ? _vault.Error : deposit ? "Chest full." : "Backpack full.";
    }

    private void Deposit(int index)
    {
        if (!CanDeposit) return;
        if (Build.StackAt(index) is Currency stack) MoveStack(stack, true);
        else if (Build.Items.ElementAtOrDefault(index) is Gear item) MoveGear(item, true);
    }

    private void MoveStack(Currency currency, bool deposit)
    {
        int amount = _mode == Mode.Currency && _single ? 1 : int.MaxValue;
        if (_shared) _vault.MoveFunds(currency, deposit, amount);
        else Build.MoveCurrency(currency, deposit, amount);
        Refresh();
    }

    private void CurrencyTab()
    {
        var quantity = ActionButton(_page, "TransferQuantity", 35, 106, 160, () =>
        {
            _single = !_single;
            Refresh();
        });
        quantity.Text = _single ? "Move one" : "Move full stack";
        quantity.AddThemeFontSizeOverride("font_size", 14);
        quantity.Size = new(160,32);
        _page.AddChild(new Label { Position = new(215,110), Text = "Click a stored stack to withdraw" });
        foreach (var currency in Enum.GetValues<Currency>())
        {
            int x = 35 + (int)currency % 3 * 254;
            int y = 154 + (int)currency / 3 * 88;
            CurrencyIcon(_page, currency, x, y + 10);
            _page.AddChild(new Label { Text = currency == Currency.Scroll ? "Identification scroll" : currency.ToString(),
                Position = new(x+54,y), Modulate = new Color("efc587") });
            int count = _shared ? _vault.Count(currency) : Build.Amount(currency, true);
            var button = ActionButton(_page, "Withdraw" + currency, x + 54, y + 26, 86, () => MoveStack(currency, false));
            button.Text = count.ToString();
            button.TooltipText = $"Withdraw {currency} ×{count}";
            button.ClipText = true;
            button.AddThemeFontSizeOverride("font_size", 12);
            button.Size = new(86,32);
            button.Disabled = count == 0 || !Build.CanCarry(currency);
        }
        foreach (var currency in new[] { Currency.Gold, Currency.Iron, Currency.Dust })
        {
            int count = Build.Amount(currency);
            var deposit = ActionButton(_footer, "Deposit" + currency, 24 + (int)currency * 166, 604, 156,
                () => MoveStack(currency, true));
            deposit.Text = $"{currency} ×{count}";
            deposit.Disabled = !CanDeposit || count == 0;
        }
    }

    private void GemStorage()
    {
        var book = Build.Skills;
        var loose = book.Owned.Where(g => !book.Socketed(g)).ToArray();
        int pages = Math.Max(1, Math.Max((_vault.Gems.Count + 11) / 12, (loose.Length + 3) / 4));
        _gemPage = Math.Min(_gemPage, pages - 1);
        var page = ActionButton(_page, "VaultPage", 598, 110, 185, () =>
        {
            _gemPage = (_gemPage + 1) % pages;
            Refresh();
        });
        page.Text = $"Page {_gemPage + 1} / {pages}";
        page.Disabled = pages == 1;
        _page.AddChild(new Label { Position = new(35,124), Text = "Stored gems   ·   Click to withdraw" });
        foreach (bool deposit in new[] { false, true })
        {
            int limit = deposit ? 4 : 12;
            int i = 0;
            var gems = deposit ? loose : _vault.Gems.ToArray();
            foreach (var gem in gems.Skip(_gemPage * limit).Take(limit))
            {
                var move = ActionButton(deposit ? _footer : _page, (deposit ? "DepositGem" : "VaultGem") + i,
                    deposit ? 22 + i%2 * 248 : 35 + i%3 * 252, deposit ? 588 + i/2 * 44 : 182 + i/3 * 68, 244, () =>
                {
                    if (_vault.MoveGem(gem, deposit)) Refresh($"{gem.Name} transferred.");
                });
                move.Text = $"{gem.Name}\n{gem.Progress}";
                move.AddThemeFontSizeOverride("font_size", 14);
                if (deposit) move.Size = new(244,42);
                move.Disabled = deposit ? !CanDeposit : gem.Active is Skill skill && book.Known(skill);
                i++;
            }
        }
    }

    private void Chest()
    {
        _bag.Refresh(CanDeposit);
        _bag.RemoveChild(_footer);
        _footer.QueueFree();
        _footer = new Control();
        _bag.AddChild(_footer);
        _footer.AddChild(new Label { Position = new(22,560), Text = !CanDeposit ? "Shared deposits locked until a boss wave is cleared."
            : _mode == Mode.Gems ? "Loose gems   ·   Click to deposit" : "Click a backpack item or stack to deposit" });
        _balance.Text = _mode == Mode.Currency ? "Stored currency" : "Shared gems";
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
        var items = _shared ? _vault.Items : Build.Stash;
        _balance.Text = $"Stored gear   {items.Count}/{CharacterBuild.StashCapacity}     ·     Click to withdraw";
        for (int i = 0; i < CharacterBuild.StashCapacity; i++)
        {
            var item = items.ElementAtOrDefault(i);
            var button = new ItemSocket
            {
                Name = "Withdraw" + i, Flat = true,
                Position = new(100 + i % 8 * 78,110 + i / 8 * 70), Size = new(66,66),
                TooltipText = item?.Details ?? ""
            };
            _page.AddChild(button);
            button.Display(item, false);
            if (item == null) continue;
            TrackGear(button, item);
            button.Pressed += () => MoveGear(item, false);
        }
        if (_shared) return;
        ActionButton(_page, "Withdraw supplies", 100, 402, 280, () => { Build.TransferSupplies(false); Refresh(); });
        ActionButton(_footer, "Deposit supplies", 22, 604, 250, () => { Build.TransferSupplies(true); Refresh(); });
        if (_message.Text == "") _message.Text = "Supplies include materials, scrolls and orbs. Gold moves separately.";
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
        string effect = Crafting.OrbEffect(_orb);
        var cost = Crafting.Price(_orb);
        var make = ActionButton(_page, "MakeOrb", 35, 175, 325, () =>
        {
            if (Build.MakeOrb(_orb)) Refresh($"Made one {_orb} orb.");
        });
        make.Text = $"Make {_orb}   ·   {cost}";
        make.AddThemeFontSizeOverride("font_size", 14);
        make.Disabled = !Build.CanCarry(_orb) || !Build.Materials.Covers(cost);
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

    private int _weaponIndex;
    private void Recipes()
    {
        foreach (var quality in Enum.GetValues<Quality>())
        {
            var tab = ActionButton(_page, quality.ToString(), 35 + (int)quality * 154, 119, 146,
                () => { _quality = quality; Refresh(); }, _quality == quality);
            tab.AddThemeColorOverride("font_color", LootDrop.Tint(quality));
        }
        foreach (var stat in Enum.GetValues<GearAttribute>())
        {
            var select = ActionButton(_page, "Base" + stat, 520 + (int)stat * 90, 119, 84,
                () => { _attribute = stat; Refresh(); }, _attribute == stat);
            select.Text = stat.ToString().ToUpperInvariant();
            select.TooltipText = stat switch
            {
                GearAttribute.Str => "STR gear grants armor.",
                GearAttribute.Dex => "DEX gear grants evasion.",
                _ => "INT gear grants energy shield."
            };
        }
        var cost = Crafting.Cost(_quality);
        var effect = _quality switch
        {
            Quality.Common => "Random base stat",
            Quality.Magic => "Random base stat and one bonus",
            _ => "Random base stat and two bonuses"
        };
        _page.AddChild(new Label { Position = new(100,187), Text = $"Lv {Build.Level}   ·   {effect}     /     Cost: {cost}" });
        var selector = new OptionButton { Name = "WeaponType", Position = new(35,218), Size = new(240,52) };
        foreach (var type in Weapons.OneHand) selector.AddItem($"1H   ·   {type}");
        foreach (var type in Weapons.TwoHands) selector.AddItem($"2H   ·   {type}");
        selector.Select(_weaponIndex);
        selector.ItemSelected += index => { _weaponIndex = (int)index; Refresh(); };
        _page.AddChild(selector);
        bool heavy = _weaponIndex >= Weapons.OneHand.Length;
        var weapon = Weapons.For(heavy)[heavy ? _weaponIndex - Weapons.OneHand.Length : _weaponIndex];
        foreach (var slot in Crafting.Bases) Recipe(slot, (int)slot + 1);
        var scroll = ActionButton(_page, "CraftScroll", 545, 398, 240, () =>
        {
            if (Build.MakeScroll()) Refresh($"Identification scrolls   ×{Build.Scrolls}");
        });
        scroll.Text = $"Identification scroll\n2 iron   ·   ×{Build.Scrolls}";
        scroll.AddThemeFontSizeOverride("font_size", 14);
        scroll.Disabled = !Build.CanCarry(Currency.Scroll) || !Build.Materials.Covers(CharacterBuild.ScrollCost);
        CurrencyIcon(scroll, Currency.Scroll, 6, 6);

        void Recipe(GearSlot slot, int index)
        {
            bool twoHanded = slot == GearSlot.Weapon && heavy;
            var button = ActionButton(_page, "Craft" + slot,
                35 + index % 3 * 255, 218 + index / 3 * 60, 240, () =>
            {
                var item = Build.Craft(slot, _quality, twoHanded, _attribute, weapon);
                if (item != null) Refresh($"{item.Name}   ·   {item.EffectiveBonus(_player.Stats).Description}");
            });
            var preview = slot is GearSlot.Weapon or GearSlot.Offhand
                ? new Gear(Crafting.Name(slot), slot, new Bonus(), _quality, Build.Level, twoHanded, _attribute, weapon) : null;
            AddIcon(button, slot, preview);
            button.Text = preview != null ? $"{preview.TypeLabel}\n{preview.Requirements}" :
                $"{Crafting.Name(slot)}\n{Crafting.Label(slot)}";
            if (preview == null && Gear.Scales(slot)) button.Text += $" · {_attribute.ToString().ToUpperInvariant()}";
            button.AddThemeFontSizeOverride("font_size", 14);
            button.Disabled = !Build.Materials.Covers(cost) || Build.BagFull;
        }
        if (Build.BagFull) _message.Text = "Backpack full. New items need a free slot.";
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
                    _ => $"Upgrade to {Trade.Improve(item).Quality}   ·   {Trade.Improve(item).EffectiveBonus(_player.Stats).Description}   /   {Trade.ForgeCost(item)} gold"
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
