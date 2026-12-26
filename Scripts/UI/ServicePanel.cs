using Godot;
using System;
using System.Linq;
using static MenuStyle;

public partial class ServicePanel : ColorRect
{
    private ResidentInteraction _interaction = null!;
    private Crypt _crypt = null!;
    private Player _player = null!;
    private CharacterBuild Build => _player.Build;
    private readonly Panel _frame = new() { Size = new(820,550) };
    private readonly Label _balance = new() { Position = new(35,75), Modulate = new Color("edc68e") };
    private readonly Label _message = new() { Position = new(35,488) };
    private Control _page = new();
    private Service _role;
    private enum Mode { Buy, Sell, Recycle, Craft, Orbs, Gear, Gems, Sets }
    private Mode _mode;
    private TradeGroup _group;
    private int _shopLevel;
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
        Build.Bank = _vault;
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
        _interaction = new ResidentInteraction { Player = _player, Open = Open };
        crypt.AddChild(_interaction);
    }

    private void Open(Service role)
    {
        if (Visible || _crypt.Finished) return;
        _quick = false;
        _supportQuery = "";
        _group = TradeGroup.Weapons;
        _shared = _crypt.BossCleared;
        _gemPage = 0;
        _single = false;
        _staged.Clear();
        _role = role;
        _mode = role switch { Service.Merchant => Mode.Buy, Service.Chest => Mode.Gear, _ => Mode.Orbs };
        Show();
        Refresh();
    }

    private (int Wave, int Left) _callerState;

    public override void _Process(double delta)
    {
        if (Visible && _role == Service.Merchant && _mode == Mode.Buy && _shopLevel != Build.Level) Refresh("Level up! Mara has restocked.");
        if (Visible && _role == Service.Caller && _callerState != (_crypt.Wave, _crypt.Remaining))
            Refresh();
    }

    private void Refresh(string message = "")
    {
        bool trading = _mode is Mode.Sell or Mode.Recycle;
        _bag.Visible = true;
        _frame.Scale = _bag.Visible ? Vector2.One * .85f : Vector2.One;
        _frame.Position = (Size - _frame.Size * _frame.Scale) / 2;
        if (_bag.Visible) _frame.Position = new(15, _frame.Position.Y);
        if (_bag.Visible && _role != Service.Chest)
        {
            _footer.Hide();
            _bag.Refresh();
        }
        _hovered = null;
        _ranges.Hide();
        _selected = null;
        _message.Text = message;
        _balance.Text = $"Available   ·   {Build.Funds} gold     ·     Pack {Build.UsedSlots}/{CharacterBuild.Capacity}     ·     {Build.Supplies}";
        _frame.RemoveChild(_page);
        _page.QueueFree();
        _page = new Control();
        _frame.AddChild(_page);
        if (_role == Service.Chest)
        {
            Chest();
            return;
        }
        if (_role == Service.Portal)
        {
            Heading("World Buff Portal");
            _page.AddChild(new Label { Position = new(0,165), Size = new(820,50),
                HorizontalAlignment = HorizontalAlignment.Center, Text = "Choose your blessings for the endless waves." });
            _page.AddChild(new Label { Position = new(40,263), Text = $"World buffs   ·   {CharacterBuild.BlessingCost} gold each   ·   Last until death" });
            int column = 0;
            foreach (var buff in Enum.GetValues<WorldBuff>())
            {
                bool active = Build.Buffs.HasFlag(buff);
                string effect = buff switch
                {
                    WorldBuff.Might => "+8 physical & spell damage",
                    WorldBuff.Shelter => "+5 armor",
                    _ => "+20% move speed"
                };
                var buy = ActionButton(_page, buff.ToString(), 40 + 248 * column++, 296, 240, () =>
                {
                    if (Build.BuyBuff(buff)) Refresh($"{buff} active until death.");
                }, active);
                buy.Text = $"{buff}{(active ? " · Active" : "")}\n{effect}";
                buy.AddThemeFontSizeOverride("font_size", 14);
                buy.Disabled = active || Build.Funds < CharacterBuild.BlessingCost;
            }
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
                    (guardian == null ? "Every fifth wave brings a guardian and a −20% resistance penalty." : $"Next guardian   ·   {guardian}")
            });
            if (Build.WorldBuffsUnlocked)
            {
                var portal = ActionButton(_page, "OpenPortal", 175, 286, 470, () =>
                {
                    _interaction.Portal.Show();
                    Close();
                });
                portal.Text = _interaction.Portal.Visible ? "World buff portal open · North of Mara" : "Open world buff portal · North of Mara";
                portal.Disabled = _interaction.Portal.Visible;
            }
            else _page.AddChild(new Label { Position = new(198,298),
                Text = $"Clear wave {Crypt.EndlessThreshold} to unlock Vey’s world buff portal." });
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
            return;
        }
        var bank = ActionButton(_page, "UseBank", 612, 67, 175, () =>
        {
            Build.UseBank = !Build.UseBank;
            Refresh();
        }, Build.UseBank);
        bank.Size = new(175,32);
        bank.Text = $"Use bank · {(Build.UseBank ? "On" : "Off")}";
        bank.TooltipText = "Spend from backpack first, then chest, then optionally bank. Applies to purchases, crafting and refunds.";
        bank.Disabled = !_vault.Available;
        if (_role == Service.Merchant)
        {
            Heading("Mara   /   Trade");
            Tabs(Mode.Buy, Mode.Sell, Mode.Gems);
            if (_mode == Mode.Gems)
            {
                SkillShop();
                SupportShop();
                return;
            }
            if (_mode == Mode.Buy)
            {
                GearShop();
                return;
            }
        }
        else
        {
            Heading("Bram   /   Forge");
            Tabs(Mode.Orbs, Mode.Craft, Mode.Recycle, Mode.Sell, Mode.Sets);
            var identify = ActionButton(_page, "Identify All", 685, 15, 110, () =>
            {
                int count = Build.IdentifyAllAtForge();
                Refresh($"Identified {count} backpack {(count == 1 ? "item" : "items")} for free.");
            });
            identify.AddThemeFontSizeOverride("font_size", 14);
            identify.Disabled = !Build.Items.Any(item => !item.Identified);
            if (_mode == Mode.Sets)
            {
                _page.AddChild(new Label { Position = new(35,110),
                    Text = $"Guardians unlock recipes on drop. Each piece costs {CharacterBuild.SetCost}.\n{Gear.SetText}   ·   Equipped {Build.SetCount}/3" });
                int row = 0;
                foreach (var slot in CharacterBuild.SetSlots)
                {
                    int y = 210 + row++ * 75;
                    _page.AddChild(new Label { Position = new(35,y + 12), Text = Crafting.Label(slot) });
                    foreach (var stat in Enum.GetValues<GearAttribute>())
                    {
                        var button = ActionButton(_page, $"Forge{slot}{stat}", 175 + 202 * (int)stat, y, 192, () =>
                        {
                            if (Build.CraftSet(slot, stat)) Refresh("Dawnforged piece crafted.");
                        });
                        button.Text = _vault.Unlocked(slot) ? $"{stat.ToString().ToUpperInvariant()} · {Crafting.Name(slot, stat)}" : "Locked";
                        button.AddThemeFontSizeOverride("font_size", 14);
                        button.Modulate = SupportGrid.Tint(stat);
                        button.Disabled = !_vault.Unlocked(slot) || Build.BagFull || !Build.Supplies.Covers(CharacterBuild.SetCost);
                    }
                }
                return;
            }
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
        if (trading) TradeTray();
    }

    private void GearShop()
    {
        _shopLevel = Build.Level;
        foreach (var group in Enum.GetValues<TradeGroup>())
        {
            var tab = ActionButton(_page, "Shop" + group, 35 + 151 * (int)group, 106, 146,
                () => { _group = group; Refresh(); }, _group == group);
            tab.Text = group == TradeGroup.Accessories ? "Accessories" : group.ToString();
            tab.Size = new(146,34);
            tab.AddThemeFontSizeOverride("font_size", 14);
        }
        var catalog = Trade.Catalog[_group];
        for (int i = 0; i < catalog.Length; i++)
        {
            var stock = catalog[i];
            if (!Build.Available(stock)) continue;
            var item = stock.Preview(_shopLevel);
            var buy = ActionButton(_page, "Buy" + stock.Id, 35 + i % 3 * 252, 146 + i / 3 * 58, 246, () =>
            {
                if (_shopLevel != Build.Level) Refresh("Level up! Mara has restocked.");
                else if (Build.Buy(stock)) Refresh($"Bought {item.Name}.");
                else _message.Text = Build.Funds < stock.Price ? "Not enough gold." : "Backpack full.";
            });
            AddIcon(buy, item.Slot, item);
            string title = item.Slot is GearSlot.Flask or GearSlot.Trinket ? item.Name : item.TypeLabel;
            if (item.Slot == GearSlot.Armor) title += " · " + item.Name.Split(' ')[^1];
            buy.Text = $"{title}\n{item.Requirements} · {stock.Price} gold";
            buy.AddThemeFontSizeOverride("font_size", 13);
            buy.TooltipText = (item.ActiveTrinket ? "Activatable trinket\n" : "") + $"{item.Name} · {item.TypeLabel}\n{item.Requirements} · {stock.Price} gold\nRarity and modifiers revealed on purchase.";
        }
        var refill = ActionButton(_page, "BuyRefill", 35, 390, 220, () =>
        {
            if (Build.Refill()) Refresh("Flasks refilled.");
        });
        refill.Text = $"Refill flasks · {CharacterBuild.RefillPrice} gold";
        refill.Disabled = !Build.CanRefill || Build.Funds < CharacterBuild.RefillPrice;
        var refresh = ActionButton(_page, "RefreshStock", 265, 390, 214, () =>
        {
            if (Build.RefreshStock()) Refresh("All bases restocked.");
        });
        refresh.Text = $"Restock · {CharacterBuild.RefreshPrice} gold";
        refresh.Disabled = Build.Funds < CharacterBuild.RefreshPrice || !Build.HasSoldBases;
        var scroll = ActionButton(_page, "BuyScroll", 489, 390, 296, () =>
        {
            if (Build.BuyScroll()) Refresh($"Identification scrolls   ×{Build.Scrolls}");
        });
        scroll.Text = $"Identify scroll · {CharacterBuild.ScrollPrice} gold · ×{Build.Scrolls}";
        scroll.Disabled = !Build.CanCarry(Currency.Scroll) || Build.Funds < CharacterBuild.ScrollPrice;
        CurrencyIcon(scroll, Currency.Scroll, 8, 6);
        if (_message.Text == "") _message.Text = "Hidden rarity and modifiers. Sold bases return on restock or level up.";
    }

    private void Tabs(params Mode[] modes)
    {
        for (int i = 0; i < modes.Length; i++)
        {
            var mode = modes[i];
            ActionButton(_page, mode.ToString(), 220 + i * 92, 15, 89,
                () => { _staged.Clear(); _quick = false; _mode = mode; Refresh(); }, _mode == mode);
        }
    }

    private void SupportShop()
    {
        _page.AddChild(new Label { Position = new(35,260), Text = "SUPPORTS    ·    Hover for effects and price. Numbers show copies owned." });
        SupportGrid.Populate(_page, new(35,288), 750, 175, _supportQuery, value => _supportQuery = value, (parent, support) =>
        {
            int cost = SkillBook.Price(support);
            var buy = SupportGrid.Icon(parent, "Buy", support, Build.Skills.Copies(support).Count(), () =>
            {
                if (Build.BuySupport(support)) Refresh($"{SkillBook.SupportName(support)} added to backpack. Open Gems to socket it.");
            });
            buy.Disabled = Build.BagFull || Build.Funds < cost;
        });
    }

    private void SkillShop()
    {
        var book = Build.Skills;
        _page.AddChild(new Label { Position = new(35,105), Text = "SKILLS     ·     Hover for details and click to buy." });
        _page.AddChild(new Label { Position = new(575,105), Text = "AURAS" });
        int skillIndex = 0;
        foreach (var skill in SkillBook.SortedSkills.OrderBy(SkillBook.IsAura))
        {
            int x = 35 + skillIndex++ * 74 + (SkillBook.IsAura(skill) ? 16 : 0);
            const int y = 134;
            var info = book.Effective(skill);
            var tint = SupportGrid.Tint(SkillBook.AttributeOf(skill));
            bool owned = book.Known(skill);
            bool socketed = book.Source(skill) != null;
            var icon = ActionButton(_page, "Learn" + skill, x + 7, y, 58, () =>
            {
                if (Build.BuySkill(skill)) Refresh($"{info.Name} added to backpack. Open Gems to socket it.");
            });
            icon.Text = "";
            icon.Size = new(58,58);
            icon.Disabled = owned || Build.BagFull || Build.Funds < info.Price;
            icon.AccessibilityName = info.Name;
            icon.TooltipText = $"{info.Name}   ·   {info.Price} gold   ·   {book.ActiveGem(skill)?.Progress ?? "Lv 1"}\n" +
                $"{info.Description}\n{book.Preview(skill, _player.Stats, Build.DamageFor(skill))}" + (SkillBook.IsAura(skill) ? "" : $"   ·   {info.Mana} mana   ·   {info.Cooldown:0.##}s");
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
                var label = new Label { Text = text, Position = new(x,top), Size = new(72,20),
                    HorizontalAlignment = HorizontalAlignment.Center, Modulate = color };
                label.AddThemeFontSizeOverride("font_size", 12);
                _page.AddChild(label);
            }
            if (socketed && SkillBook.IsAura(skill)) { Caption("Active", y + 63, tint); continue; }
            if (!socketed)
            {
                Caption(owned ? (book.Socketed(book.ActiveGem(skill)!) ? "In gear" : "In bag") : $"{info.Price} gold", y + 63,
                    !owned && icon.Disabled ? new Color("ee9282") : new Color("edc68e"));
                continue;
            }
            for (int i = 0; i < SkillBook.Keys.Length; i++)
            {
                int index = i;
                string key = Keybinds.Label(Command.Skill1 + i);
                var button = ActionButton(_page, skill.ToString() + SkillBook.Keys[i], x + i%2*36, y + 62 + i/2*28, 34, () =>
                {
                    book.Equip(skill, index);
                    Refresh($"{info.Name} assigned to {key}.");
                }, book[index] == skill);
                button.ClipText = true;
                button.Text = button.TooltipText = key;
                button.AddThemeFontSizeOverride("font_size", 11);
                button.Size = new(34,26);
            }
        }
    }

    private bool _single;
    private void MoveGear(Gear item, bool deposit)
    {
        if (_shared && !deposit && item.Sockets.Any(g => g?.Active is Skill skill && Build.Skills.Known(skill)))
        {
            _message.Text = "Store your duplicate active gem before withdrawing this gear.";
            return;
        }
        if (_shared ? _vault.MoveGear(item, deposit) : Build.Transfer(item, deposit)) Refresh($"{item.Name} moved.");
        else _message.Text = _shared && _vault.Error != "" ? _vault.Error : deposit ? "Chest full." : "Backpack full.";
    }

    private void Deposit(int index)
    {
        if (_role != Service.Chest)
        {
            if (Build.Items.ElementAtOrDefault(index) is Gear gear)
            {
                if (_mode is Mode.Sell or Mode.Recycle) Stage(gear);
                else if (_mode == Mode.Orbs)
                {
                    int i = Build.ForgeItems.ToList().IndexOf(gear);
                    var button = _page.GetNodeOrNull<Button>("OrbItem" + i);
                    if (button is { Disabled: false }) button.EmitSignal(Button.SignalName.Pressed);
                }
            }
            return;
        }
        if (!CanDeposit) return;
        if (Build.GemAt(index) is Gem gem) MoveGem(gem, true);
        else if (Build.StackAt(index) is Currency stack) MoveStack(stack, true);
        else if (Build.Items.ElementAtOrDefault(index) is Gear item) MoveGear(item, true);
    }

    private void MoveStack(Currency currency, bool deposit)
    {
        int amount = _single ? 1 : int.MaxValue;
        if (_shared) _vault.MoveFunds(currency, deposit, amount);
        else Build.MoveCurrency(currency, deposit, amount);
        Refresh();
    }

    private void CurrencyStrip()
    {
        var quantity = ActionButton(_page, "TransferQuantity", 35, 410, 180, () =>
        {
            _single = !_single;
            Refresh();
        });
        quantity.Text = _single ? "Move one" : "Move full stack";
        quantity.Size = new(180,42);
        foreach (var currency in Enum.GetValues<Currency>())
        {
            int x = 35 + (int)currency * 84;
            int count = _shared ? _vault.Count(currency) : Build.Amount(currency, true);
            var button = ActionButton(_page, "Withdraw" + currency, x, 363, 78, () => MoveStack(currency, false));
            button.Text = count.ToString();
            button.Alignment = HorizontalAlignment.Right;
            button.TooltipText = $"Withdraw {currency} ×{count}";
            button.ClipText = true;
            button.AddThemeFontSizeOverride("font_size", 12);
            button.Size = new(78,32);
            button.Disabled = count == 0 || !Build.CanCarry(currency);
            CurrencyIcon(button, currency, 2, 3).Scale = Vector2.One * .65f;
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
        var gems = _shared ? _vault.Gems : Build.StoredGems;
        int pages = Math.Max(1, (gems.Count + 11) / 12);
        _gemPage = Math.Min(_gemPage, pages - 1);
        var page = ActionButton(_page, "VaultPage", 598, 110, 185, () =>
        {
            _gemPage = (_gemPage + 1) % pages;
            Refresh();
        });
        page.Text = $"Page {_gemPage + 1} / {pages}";
        page.Disabled = pages == 1;
        int i = 0;
        foreach (var gem in gems.OrderBy(g => g.Attribute).Skip(_gemPage * 12).Take(12))
        {
            var move = ActionButton(_page, "VaultGem" + i, 35 + i%3 * 252, 182 + i/3 * 68, 244,
                () => MoveGem(gem, false));
            move.Modulate = SupportGrid.Tint(gem.Attribute);
            move.Text = $"{gem.Name}\\n{gem.Progress}";
            move.AddThemeFontSizeOverride("font_size", 14);
            move.Disabled = Build.BagFull || gem.Active is Skill skill && Build.Skills.Known(skill);
            i++;
        }
    }

    private void MoveGem(Gem gem, bool deposit)
    {
        if (_shared ? _vault.MoveGem(gem, deposit) : Build.MoveGem(gem, deposit))
            Refresh($"{gem.Name} transferred.");
    }

    private void Chest()
    {
        _bag.Refresh(CanDeposit);
        _bag.RemoveChild(_footer);
        _footer.QueueFree();
        _footer = new Control();
        _bag.AddChild(_footer);
        _footer.AddChild(new Label { Position = new(22,560), Text = !CanDeposit ? "Bank deposits locked until a boss wave is cleared."
            : _mode == Mode.Gems ? "Loose gems   ·   Click to deposit" : "Click to deposit" });
        _balance.Text = "Stored gems · Click to withdraw";
        Heading(_shared ? "Bank" : "Chest");
        var swap = ActionButton(_page, "ChestScope", 595, 15, 190, () =>
        {
            _shared = !_shared;
            _mode = Mode.Gear;
            Refresh();
        });
        swap.Text = _shared ? "View chest" : "View bank";
        if (_shared)
        {
            if (_vault.Error != "") _message.Text = _vault.Error;
            else if (_message.Text == "") _message.Text = _vault.CanDeposit
                ? "Saved on this device. Withdrawals remove items from the bank."
                : "Withdraw anytime. Deposit after clearing every fifth wave.";
            if (!_vault.Available) return;
        }
        Tabs(Mode.Gear, Mode.Gems);
        var bankChest = ActionButton(_page, "BankChest", 412, 15, 174, () =>
        {
            if (_vault.BankChest())
                Refresh(Build.Stash.Count == 0 ? "Chest contents moved to bank." :
                    $"Bank full. {Build.Stash.Count} gear items left in chest.");
            else Refresh(_vault.Error);
        });
        bankChest.Text = "Chest → Bank";
        bankChest.Disabled = !_vault.CanBankChest;
        bankChest.TooltipText = !_vault.CanDeposit ? "Unlock after clearing a boss wave." :
            "Move all chest currency, materials, gems and as much gear as fits directly to the bank.";
        if (_mode == Mode.Gems) { GemStorage(); return; }
        CurrencyStrip();
        var items = _shared ? _vault.Items : Build.Stash;
        _balance.Text = $"Stored gear   {items.Count}/{CharacterBuild.StashCapacity}     ·     Click to withdraw";
        for (int i = 0; i < CharacterBuild.StashCapacity; i++)
        {
            var item = items.ElementAtOrDefault(i);
            var button = new ItemSocket
            {
                Name = "Withdraw" + i, Flat = true,
                Position = new(100 + i % 8 * 78,106 + i / 8 * 62), Size = new(58,58),
                TooltipText = item?.Details ?? ""
            };
            _page.AddChild(button);
            button.Display(item, false);
            if (item == null) continue;
            TrackGear(button, item);
            button.Pressed += () => MoveGear(item, false);
        }
        if (_shared) return;
        ActionButton(_page, "Withdraw supplies", 230, 405, 250, () => { Build.TransferSupplies(false); Refresh(); });
        ActionButton(_footer, "Deposit supplies", 270, 552, 240, () => { Build.TransferSupplies(true); Refresh(); });
        if (_message.Text == "") _message.Text = "Supplies include materials, scrolls and orbs. Gold moves separately.";
    }

    private void Orbs()
    {
        foreach (var orb in Enum.GetValues<Orb>())
        {
            var button = ActionButton(_page, "Select" + orb, 35 + (int)orb * 152, 108, 144,
                () => { _orb = orb; Refresh(); }, _orb == orb);
            button.Text = $"×{Build.AvailableOrbs(orb)}";
            button.Alignment = HorizontalAlignment.Right;
            button.AddThemeConstantOverride("h_separation", 8);
            button.AccessibilityName = $"{orb} orb ×{Build.AvailableOrbs(orb)}";
            button.TooltipText = $"{orb} orb   ·   {Crafting.Price(orb)}\n{Crafting.OrbEffect(orb)}";
            CurrencyIcon(button, Enum.Parse<Currency>(orb.ToString()), 15, 6);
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
        make.Disabled = !Build.CanCarry(_orb) || !Build.Supplies.Covers(cost);
        var apply = ActionButton(_page, "ApplyOrb", 375,175,410, () =>
        {
            if (_selected == null) return;
            int index = Build.ForgeItems.ToList().IndexOf(_selected);
            if (Build.ApplyOrb(_orb, _selected, atForge: true))
                Refresh(Build.ForgeItems.ElementAt(index).Summary);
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
            if (!Crafting.CanApply(item, _orb)) button.Modulate = new Color("777777");
            button.Pressed += () =>
            {
                _selected = item;
                apply.Disabled = !Crafting.CanApply(item, _orb) || Build.AvailableOrbs(_orb) == 0;
                apply.Text = $"Apply · {effect}";
                _message.Text = item.Summary;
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
        for (int i = 0; i < Crafting.Bases.Length; i++) Recipe(Crafting.Bases[i], i + 1);
        var scroll = ActionButton(_page, "CraftScroll", 35, 454, 330, () =>
        {
            if (Build.MakeScroll()) Refresh($"Identification scrolls   ×{Build.Scrolls}");
        });
        scroll.Size = new(330,32);
        scroll.Text = $"Identification scroll · 2 iron · ×{Build.Scrolls}";
        scroll.AddThemeFontSizeOverride("font_size", 14);
        scroll.Disabled = !Build.CanCarry(Currency.Scroll) || !Build.Supplies.Covers(CharacterBuild.ScrollCost);
        CurrencyIcon(scroll, Currency.Scroll, 6, 2).Scale = Vector2.One * .65f;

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
                ? new Gear(Crafting.Name(slot, _attribute), slot, new Bonus(), _quality, Build.Level, twoHanded, _attribute, weapon) : null;
            AddIcon(button, slot, preview ?? new Stock(slot, _attribute).Preview(Build.Level));
            button.Text = preview != null ? $"{preview.TypeLabel}\n{preview.Requirements}" :
                $"{Crafting.Name(slot, _attribute)}\n{Crafting.Label(slot)}";
            if (preview == null && Gear.Scales(slot)) button.Text += $" · {_attribute.ToString().ToUpperInvariant()}";
            button.AddThemeFontSizeOverride("font_size", 14);
            button.Disabled = !Build.Supplies.Covers(cost) || Build.BagFull;
        }
        if (Build.BagFull) _message.Text = "Backpack full. New items need a free slot.";
        else if (!Build.Supplies.Covers(cost) && _message.Text == "") _message.Text = "Recycle spare gear to obtain more iron and dust.";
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
        // The parent button already announces the offer. Decorative icons must not reveal rolls.
        icon.AccessibilityName = item?.Name ?? Crafting.Label(slot);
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

    private readonly System.Collections.Generic.List<Gear> _staged = new();

    private void Stage(Gear item)
    {
        if (!Build.Items.Contains(item)) return;
        if (item.HasGems)
        {
            _message.Text = "Remove socketed gems before selling or recycling.";
            return;
        }
        if (_quick)
        {
            if (_mode == Mode.Sell) Build.Sell(item);
            else Build.Recycle(item);
        }
        else if (!_staged.Remove(item)) _staged.Add(item);
        Refresh();
    }

    private void TradeTray()
    {
        _staged.RemoveAll(item => !Build.Items.Contains(item));
        _bag.MarkOffered(_staged);
        bool selling = _mode == Mode.Sell;
        _page.AddChild(new Label { Position = new(35,114), Text = _quick
            ? $"Quick {_mode} is active. One click commits immediately."
            : "Click or drag backpack gear here. Click an offered item to take it back." });
        for (int i = 0; i < CharacterBuild.Capacity; i++)
        {
            var item = _staged.ElementAtOrDefault(i);
            var socket = new ItemSocket { Name = "Offer" + i, Position = new(40 + i%8*94, 160 + i/8*82),
                Size = new(76,76), Flat = true, Stage = Stage, TooltipText = item?.Details ?? "" };
            _page.AddChild(socket);
            socket.Display(item, false);
            if (item != null) socket.Pressed += () => { _staged.Remove(item); Refresh(); };
        }
        var toggle = ActionButton(_page, "Quick" + _mode, 35, 336, 220, () =>
        {
            _staged.Clear();
            _quick = !_quick;
            Refresh();
        }, _quick);
        toggle.Text = $"Quick {_mode}   ·   {(_quick ? "On" : "Off")}";
        var all = ActionButton(_page, _mode + "All", 600, 392, 185, () =>
        {
            _staged.Clear();
            _staged.AddRange(Build.Items.Where(item => !item.HasGems));
            Refresh();
        });
        all.Text = $"{_mode} All";
        all.Disabled = !Build.Items.Any(item => !item.HasGems);
        var confirm = ActionButton(_page, "ConfirmTrade", 35, 392, 550, () =>
        {
            foreach (var item in _staged)
                if (selling) Build.Sell(item);
                else Build.Recycle(item);
            _staged.Clear();
            Refresh();
        }, true);
        confirm.Disabled = _staged.Count == 0;
        string payout = selling ? $"{_staged.Sum(Trade.Value)} gold" :
            _staged.Aggregate(default(Materials), (sum, item) => sum + Crafting.Salvage(item.Quality)).ToString();
        confirm.Text = confirm.Disabled ? "Choose backpack gear" : $"{_mode} {_staged.Count} for {payout}";
    }

    private void Heading(string text)
    {
        var label = new Label { Text = text, Position = new(35,23) };
        label.AddThemeFontSizeOverride("font_size",24);
        _page.AddChild(label);
    }

    private void Close()
    {
        _shift = false;
        Hide();
    }

    public override void _Input(InputEvent input)
    {
        if (!Visible) return;
        if (_bag.HandleTargeting(input))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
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
