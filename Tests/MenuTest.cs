using Godot;
using System;
using System.Linq;

public partial class MenuTest : Node
{
    private static void CheckRewards(Crypt crypt, string path)
    {
        var build = new CharacterBuild();
        build.Bank = new SharedChest(crypt, build, path);
        try
        {
            build.CollectGold(1000);
            build.UpdateWaveProgress(14);
            if (build.BuyBuff(WorldBuff.Might) || build.Gold != 1000) throw new Exception("Early world buff");
            build.UpdateWaveProgress(15);
            int damage = build.PhysicalDamage;
            if (!build.BuyBuff(WorldBuff.Might) || build.BuyBuff(WorldBuff.Might) || build.Gold != 500 ||
                build.PhysicalDamage != damage + 8) throw new Exception("World buff price or effect");
            foreach (var stat in new[] { GearAttribute.Str, GearAttribute.Dex })
            {
                var trinket = Crafting.Roll(GearSlot.Trinket, Quality.Common, Random.Shared, attribute: stat);
                if (!build.Store(trinket) || !build.Toggle(trinket)) throw new Exception("Equip trinket");
            }
            if (build.LifeOnKill < 1 || build.ManaOnKill < 1) throw new Exception("Trinket effects");
            for (int i = 0; i < 3; i++)
            {
                var piece = build.GuardianDrop(1);
                if (!build.Store(piece) || !build.Toggle(piece)) throw new Exception("Set piece");
            }
            if (build.SetCount != 3 || build.Armor < 5 || build.PhysicalDamage < damage + 18)
                throw new Exception("Dawnforged bonuses");
            var armor = build.Worn(GearSlot.Armor)!;
            int mana = build.UsableMana;
            int guard = build.Armor;
            if (!build.BuySkill(Skill.IronWard) || !build.Skills.Socket(armor, 0, build.Skills.ActiveGem(Skill.IronWard)!) ||
                build.Skills[0] != null || build.UsableMana != mana || build.Armor != guard ||
                !build.Skills.ToggleAura(Skill.IronWard) || build.UsableMana != mana * 3 / 4 || build.Armor != guard + 3)
                throw new Exception("Aura activation");
            var restored = new CharacterBuild();
            restored.Restore(build.Capture());
            if (restored.Buffs != WorldBuff.Might || restored.SetCount != 3 || restored.UsableMana != build.UsableMana ||
                restored.Armor != build.Armor) throw new Exception("Buff, set or aura restore");
            build.Skills.ToggleAura(Skill.IronWard);
            if (build.UsableMana != mana || build.Armor != guard) throw new Exception("Aura off");
            build.Skills.ToggleAura(Skill.IronWard);
            build.Toggle(armor);
            if (build.UsableMana != mana || build.SetCount != 2) throw new Exception("Aura deactivation");
            var fresh = new CharacterBuild();
            fresh.Bank = new SharedChest(crypt, fresh, path);
            fresh.ChangeCurrency(Currency.Iron, 20);
            fresh.ChangeCurrency(Currency.Dust, 10);
            if (fresh.Buffs != 0 || !fresh.CraftSet(GearSlot.Boots, GearAttribute.Dex) ||
                !fresh.Items.Last().Dawnforged) throw new Exception("Cross-run unlocks");
        }
        finally { System.IO.File.Delete(path); }
    }

    private Button Find(string name) => (Button)FindChild(name, true, false);

    private void SendInput(InputEvent input, bool local)
    {
        using (input) GetViewport().PushInput(input, local);
    }

    private void Click(string name, MouseButton mouse = MouseButton.Left)
    {
        var button = Find(name);
        if (!button.IsVisibleInTree()) throw new Exception(name + " hidden");
        var point = button.GetGlobalRect().GetCenter();
        foreach (bool pressed in new[] { true, false })
            SendInput(new InputEventMouseButton
                { Position = point, ButtonIndex = mouse, Pressed = pressed }, true);
    }

    private void CheckTouch(Main main, Player player)
    {
        var controls = (TouchControls)main.FindChild("TouchControls", true, false);
        var movement = player.GetNode<MovementInput>("MovementInput");
        Vector2 Center(string name) => ((Control)main.FindChild(name, true, false)).GetGlobalRect().GetCenter();
        void Finger(int finger, Vector2 pos, bool down) => SendInput(
            new InputEventScreenTouch { Index = finger, Position = pos, Pressed = down }, true);
        var stick = Center("Stick") + Vector2.Right * 68;
        var attack = controls.GetNode<Control>("Attack").GetGlobalRect().GetCenter();
        Finger(0, stick, true);
        Finger(1, attack, true);
        Finger(2, Center("SlotQ"), true);
        if (movement.Stick.X < .99f || !movement.ConsumeAttack() || !movement.ConsumeSkill(0))
            throw new Exception("Multi-touch failed");
        SendInput(new InputEventScreenDrag { Index = 1, Position = attack + new Vector2(0,-50) }, true);
        if (movement.AimFor(-1) != player.GlobalPosition + new Vector2(0,-200))
            throw new Exception("Manual aim failed");
        Finger(1, attack, false);
        if (movement.ConsumeAttack() || !movement.ConsumeSkill(0)) throw new Exception("Finger release failed");
        main._Notification((int)NotificationApplicationPaused);
        if (!GetTree().Paused || movement.Stick != Vector2.Zero || movement.ConsumeSkill(0))
            throw new Exception("Background pause failed");
        main._Notification((int)NotificationWMGoBackRequest);
        if (GetTree().Paused) throw new Exception("Android Back failed");
        Click("TouchBag");
        if (GetTree().Paused || !Find("CloseBag").IsVisibleInTree()) throw new Exception("Touch inventory failed");
        Click("CloseBag");
    }

    public override void _EnterTree()
    {
        var main = GetNode<Main>("Main");
        main.BindingPath = $"user://keys-test-{Guid.NewGuid()}.cfg";
        main.RunDirectory = ProjectSettings.GlobalizePath($"user://runs-test-{Guid.NewGuid()}");
    }

    private static void CheckSpecialists(Crypt crypt, Player player)
    {
        var pack = crypt.GetChildren().OfType<Hollow>().ToArray();
        foreach (var enemy in pack) enemy.Position = new(-600, 100);
        var caster = pack.First(m => m.Rank == MonsterRank.Common);
        var ally = pack.First(m => m.Rank == MonsterRank.Rare);
        caster.Position = new(-120, 96);
        caster.Damage = 12;
        player.Shield.SetCurrent(0);
        var target = new Vector2(0, 96);
        void Begin(EnemyAbility attack)
        {
            caster.Special = attack;
            caster.Restore(caster.Capture() with { Warnings = [], SpecialCooldown = 0, PulsesLeft = 0 });
            player.Position = target;
            player.Health.SetCurrent(player.Health.Maximum);
            caster._PhysicsProcess(.01);
            if (caster.Warnings.Length == 0 || player.Health.Current != player.Health.Maximum)
                throw new Exception($"Missing warning for {attack}");
        }
        foreach (var (ability, type) in new[]
        {
            (EnemyAbility.Mortar, IncomingDamage.Fire), (EnemyAbility.Bolt, IncomingDamage.Lightning),
            (EnemyAbility.IceRing, IncomingDamage.Cold), (EnemyAbility.Miasma, IncomingDamage.Chaos)
        })
        {
            if (!pack.Any(m => m != caster && m.Special == ability)) throw new Exception($"Missing {ability} in wave 16");
            Begin(ability);
            player.Position = ability == EnemyAbility.IceRing ? caster.Position + new Vector2(50,0) : new(0,190);
            caster._PhysicsProcess(1.01);
            if (player.Health.Current != player.Health.Maximum) throw new Exception($"Dodge failed for {ability}");
            Begin(ability);
            caster._PhysicsProcess(1.01);
            int damage = player.Build.Mitigate(ability == EnemyAbility.Miasma ? 4 : 12, type);
            if (caster.SpecialType != type || player.Health.Current != player.Health.Maximum - damage)
                throw new Exception($"Incorrect damage for {ability}");
        }
        var pulse = caster.Capture();
        caster._PhysicsProcess(.61);
        int after = player.Health.Current;
        if (!caster.Pulsing || after != player.Health.Maximum - 2 * player.Build.Mitigate(4, IncomingDamage.Chaos))
            throw new Exception("Chaos pulse");
        caster.Restore(pulse);
        player.Position = new(0,190);
        for (int i = 0; i < 3; i++) caster._PhysicsProcess(.61);
        if (caster.Pulsing || caster.Warnings.Length != 0 || player.Health.Current != after)
            throw new Exception("Miasma moved or failed to expire");

        ally.Position = new(-60,96);
        ally.Health.SetCurrent(ally.MaxHealth / 2);
        if (!ally.Enraged) throw new Exception("Rare did not enrage");
        Begin(EnemyAbility.MendPack);
        caster.TakeHit(1);
        if (caster.Warnings.Length != 0) throw new Exception("Heal interrupt failed");
        Begin(EnemyAbility.MendPack);
        caster._PhysicsProcess(1.41);
        if (ally.Enraged || ally.Health.Current != ally.MaxHealth / 2 + ally.MaxHealth / 5)
            throw new Exception("Pack healing failed");
    }

    private static void CheckSpending(Crypt crypt, string path)
    {
        var build = new CharacterBuild();
        var bank = build.Bank = new SharedChest(crypt, build, path);
        try
        {
            build.CollectGold(22);
            build.ChangeCurrency(Currency.Iron, 6);
            build.ChangeCurrency(Currency.Dust, 3);
            foreach (var kind in new[] { Currency.Gold, Currency.Iron, Currency.Dust })
                if (!bank.MoveFunds(kind, true, int.MaxValue)) throw new Exception("Bank setup");
            build.CollectGold(12);
            build.MoveCurrency(Currency.Gold, true, 9);
            if (!build.Buy(Stock.Charm) || build.Gold != 0 || build.Amount(Currency.Gold, true) != 2 ||
                build.Buy(Stock.Blade) || bank.Count(Currency.Gold) != 22)
                throw new Exception("Gold order or bank opt-in");
            build.RecycleAll();
            // Keep the bank deficit deterministic even when Mara rolls a rare charm.
            build.ChangeCurrency(Currency.Dust, 1 - build.Materials.Dust);
            build.TransferSupplies(true);
            build.ChangeCurrency(Currency.Iron, 1);
            if (build.Craft(GearSlot.Armor, Quality.Rare) != null || build.Materials.Iron != 1)
                throw new Exception("Partial debit on failed craft");
            build.UseBank = true;
            int iron = build.Amount(Currency.Iron, true);
            if (!build.Buy(Stock.Blade) || bank.Count(Currency.Gold) != 9 ||
                build.Craft(GearSlot.Armor, Quality.Rare) == null || build.Materials != default ||
                build.Amount(Currency.Iron, true) != iron - 4 || bank.Count(Currency.Iron) != 6 ||
                new SharedChest(crypt, build, path).Count(Currency.Dust) != 1)
                throw new Exception("Mixed payment did not persist the exact deficit");
            var armor = build.Items.Single(g => g.Slot == GearSlot.Armor);
            build.CollectGold(20);
            if (!build.Toggle(armor) || !build.BuySkill(Skill.Frost) ||
                !build.Skills.Socket(armor, 3, build.Skills.ActiveGem(Skill.Frost)!) ||
                !build.Toggle(armor) || !build.Transfer(armor, true) || !build.BuySupport(Support.Thrift) ||
                !build.MoveGem(build.Skills.Stored(Support.Thrift)!, true) || !bank.BankChest() ||
                build.Skills.Known(Skill.Frost) || build.Stash.Count != 0 || build.StoredGems.Count != 0 ||
                build.Amount(Currency.Iron, true) != 0 || bank.BankChest())
                throw new Exception("Socketed bank deposit");
            var reopened = new SharedChest(crypt, build, path);
            if (reopened.Count(Currency.Iron) != 6 + iron - 4 || reopened.Gems.Single().Modifier != Support.Thrift)
                throw new Exception("Bank chest lost supplies or gems");
            var returned = reopened.Items.Single();
            if (!reopened.MoveGear(returned, false) || returned.Sockets[3]?.Active != Skill.Frost ||
                !build.Toggle(returned) || build.Skills.Source(Skill.Frost) != returned)
                throw new Exception("Socketed bank withdrawal");
        }
        finally { System.IO.File.Delete(path); }
    }

    public override async void _Ready()
    {
        try
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click("NewCharacter");
            Click("Back");
            Click("NewCharacter");
            var field = (LineEdit)FindChildren("*", "LineEdit", true, false).Single();
            field.Text = "   ";
            field.EmitSignal(LineEdit.SignalName.TextChanged, field.Text);
            if (!Find("EnterCrypt").Disabled) throw new Exception("Blank name accepted");
            field.Text = " Ash ";
            field.EmitSignal(LineEdit.SignalName.TextChanged, field.Text);
            Click("Mage");
            Click("Difficulty");
            var main = GetNode<Main>("Main");
            main.VaultPath = ProjectSettings.GlobalizePath($"user://vault-test-{Guid.NewGuid()}.json");
            Click("EnterCrypt");
            var avatar = main.GetNode<Adventurer>("Crypt/Player/Adventurer");
            if (avatar.Appearance != new Hero("Ash", Archetype.Mage, Hero.Default.Mantle, Difficulty.Hard))
                throw new Exception("Appearance mismatch");
            void Escape() => SendInput(new InputEventKey
                { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = true }, true);
            var player = avatar.GetParent<Player>();
            if (TouchControls.Enabled) CheckTouch(main, player);
            if (player.Attack != BasicAttack.Bolt) throw new Exception("Mage default attack missing");
            if (main.GetNode<Hollow>("Crypt/North").MaxHealth != 66 ||
                main.GetNode<Hollow>("Crypt/East").Damage != 14)
                throw new Exception("Difficulty or rank scaling failed");
            var drop = new LootDrop { Position = player.Position,
                Contents = new Loot(9, new Gear("Test wand", GearSlot.Weapon, new(SpellDamage: 8), Quality.Rare, weapon: WeaponType.Wand)) };
            Press(Key.Z);
            main.GetNode("Crypt").AddChild(drop);
            if (drop.Visible) throw new Exception("New drop ignored hide toggle");
            Press(Key.Z);
            if (!drop.Visible) throw new Exception("Existing drop stayed hidden");
            Press(Key.L);
            if (GetTree().Paused) throw new Exception("Loot editor paused combat");
            Click("RareWeapon");
            if (!drop.Visible) throw new Exception("Filtering gear hid its gold");
            Click("GoldLabels");
            if (drop.Visible) throw new Exception("Filtered loot still visible");
            Click("GoldLabels");
            Click("FilterPickup");
            Press(Key.L);
            for (int frame = 0; frame < 26; frame++)
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (!IsInstanceValid(drop) || drop.Visible || player.Build.Gold != 9 || player.Build.Items.Count != 6)
                throw new Exception("Filtered pickup lost gear or gold");
            Press(Key.Z);
            Press(Key.Z);
            if (drop.Visible) throw new Exception("Visibility toggle lost filter");
            Press(Key.L);
            Click("ResetFilter");
            Click("Done");
            if (!drop.Visible) throw new Exception("Reset did not show filtered gear");
            Press(Key.Z);
            for (int frame = 0; frame < 26; frame++)
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (player.Build.Gold != 9 || player.Build.Items.Count != 7 || IsInstanceValid(drop))
                throw new Exception("Pickup failed");
            Press(Key.Z);
            var hud = (GameHud)main.FindChild("GameHud", true, false);
            var bar = hud.GetNode<Control>("Bar");
            var health = bar.GetNode("Health").GetChild<Label>(1);
            var mana = bar.GetNode("Mana").GetChild<Label>(1);
            if (health.Text != "82 / 82" || mana.Text != "47 / 47")
                throw new Exception("Wrong starting resources");
            var shield = bar.GetNode<Label>("Mana/EnergyShield");
            if (shield.Text != "ES 20.2/20.2") throw new Exception("Missing shield overlay");
            player.Shield.SetCurrent(101);
            if (shield.Text != "ES 10.1/20.2" || mana.Text != "47 / 47")
                throw new Exception("Shield changed mana");
            player.Health.SetCurrent(47);
            player.Mana.SetCurrent(-2);
            if (health.Text != "47 / 82" || mana.Text != "0 / 47")
                throw new Exception("Resource display did not update");
            if (shield.Text != "ES 10.1/20.2") throw new Exception("Mana changed shield");
            player.Shield.SetCurrent(0);
            if (shield.Text != "ES 0/20.2") throw new Exception("Empty shield display");
            player.Shield.SetCurrent(player.Shield.Maximum);
            var start = player.Position;
            foreach (char key in "QERF")
            {
                var slot = bar.GetNode<Control>("Slot" + key);
                var point = slot.GetGlobalRect().GetCenter();
                if (!GetViewport().GetVisibleRect().HasPoint(point)) throw new Exception("Slot off screen");
                foreach (bool pressed in new[] { true, false })
                    SendInput(new InputEventMouseButton
                        { Position = point, ButtonIndex = MouseButton.Left, Pressed = pressed }, true);
            }
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (player.Position != start) throw new Exception("HUD click moved player");
            void Press(Key key) => SendInput(new InputEventKey
                { PhysicalKeycode = key, Keycode = key, Pressed = true }, true);
            Press(Key.C);
            var sheet = (StatsView)main.FindChild("CharacterStats", true, false);
            if (GetTree().Paused || !sheet.IsVisibleInTree() || player.Character.Stats != new Attributes(5, 5, 15))
                throw new Exception("Mage stats failed");
            Escape();
            if (GetTree().Paused || sheet.IsVisibleInTree()) throw new Exception("Sheet did not close");
            Press(Key.P);
            Press(Key.C);
            if (!sheet.IsVisibleInTree()) throw new Exception("Cannot switch to stats");
            Press(Key.I);
            if (GetTree().Paused) throw new Exception("Inventory paused combat");
            var wand = player.Build.Items[6];
            void Drag(string from, string to, Vector2? target = null)
            {
                var origin = Find(from).GetGlobalRect().GetCenter();
                var end = target ?? Find(to).GetGlobalRect().GetCenter();
                SendInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = origin }, true);
                SendInput(new InputEventMouseMotion { Position = end, Relative = end - origin, ButtonMask = MouseButtonMask.Left }, true);
                SendInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = end }, true);
            }
            Drag("Gear6", "WornHelmet");
            if (player.Build.Equipped(wand)) throw new Exception("Invalid drop equipped weapon");
            Drag("Gear6", "WornOffhand");
            if (player.Build.Worn(GearSlot.Offhand) != wand) throw new Exception("Explicit offhand drop failed");
            Drag("WornOffhand", "Gear15");
            if (player.Build.Equipped(wand)) throw new Exception("Drop into bag failed");
            Click("Gear6");
            if (player.Build.Damage != 18) throw new Exception("Loot equip failed");
            if (((ItemSocket)Find("WornWeapon")).Item != wand || player.Build.Items.Count != 6 || player.Build.Items.Contains(wand) || !Find("Gear15").Disabled)
                throw new Exception("Inventory rack or empty slot failed");
            int primaryBonus = player.Build.Items[0].Bonus.SpellDamage;
            int swiftBonus = player.Build.Items[1].Bonus.SpellDamage;
            Find("Gear0").GrabFocus();
            var details = (Label)FindChild("ItemDetails", true, false);
            if (!details.IsVisibleInTree() || details.Text.Contains("Common") || !details.Text.Contains("Explicit") || details.Text.Contains("Implicit") || !details.Text.Contains($"+{primaryBonus} spell damage") || !details.Text.Contains("3 linked sockets") ||
                !details.Text.Contains("10 INT") || details.Text.Contains("Click") || details.Text.Contains("Replacing") ||
                details.Text.Contains("empty slot") || details.Text.Contains("gold") || details.Text.Contains(wand.Name))
                throw new Exception("Unexpected inventory details " + details.Text);
            string storedDetails = details.Text;
            Click("WornWeapon");
            if (player.Build.Damage != 10 || !Find("WornWeapon").Disabled)
                throw new Exception("Equipment removal failed");
            Click("CloseBag");
            if (player.Build.ForgeItems.Any(item => Crafting.Base(item.Slot) == GearSlot.Flask) ||
                Enumerable.Range(1, 5).Any(i => !Find("Flask" + i).Disabled) || player.Build.CanRefill ||
                player.Build.UseFlask(0, player.Health, player.Mana)) throw new Exception("Expected empty starting flask belt");
            foreach (var kind in new[] { FlaskKind.Life, FlaskKind.Mana })
            {
                var flask = new Gear(kind + " flask", GearSlot.Flask, new()) { Flask = kind };
                if (!player.Build.Store(flask) || !player.Build.Toggle(flask)) throw new Exception("Flask equip failed");
            }
            Press(Key.Key1);
            Press(Key.Key1);
            Click("Flask2");
            if (player.Mana.Current != 25) throw new Exception("Mana flask failed");
            player.Mana.SetCurrent(0);
            Press(Key.I);
            Click("Gear0");
            if (player.Health.Current != 82 || player.Build.Worn(GearSlot.Flask)!.Charges != 6 || player.Build.Damage != 10 + primaryBonus)
                throw new Exception("Flask or weapon failed");
            Find("WornWeapon").GrabFocus();
            if (details.Text != storedDetails) throw new Exception("Item tooltip changed when equipped");
            if (!Find("Flask1").Text.Contains("6/9")) throw new Exception("Flask HUD stale");
            var flaskBar = Find("Flask1").GetParent<Control>();
            var skillsTop = flaskBar.GetNode<Control>("SlotQ").Position.Y;
            float edge = flaskBar.GetNode<Control>("Health").Size.X;
            for (int i = 1; i <= 5; i++)
            {
                var rect = Find("Flask" + i).GetRect();
                if (rect.Position.X < edge || rect.End.X > flaskBar.GetNode<Control>("Mana").Position.X ||
                    rect.Position.Y < 0 || rect.End.Y > skillsTop) throw new Exception("Flask overlap");
                edge = rect.End.X;
            }
            Click("Gear0");
            if (player.Build.Damage != 10 + primaryBonus + swiftBonus || Find("WornOffhand").Disabled) throw new Exception("Dual wield failed");
            Click("WornOffhand");
            Click("WornWeapon");
            Click("Gear5");
            if (player.Build.Damage != 10 + swiftBonus || player.MovementSpeed < 259)
                throw new Exception("Weapon swap failed");
            Press(Key.P);
            if (Find("ClassTree").Text != "Class Tree") throw new Exception("Missing Class Tree label");
            Click("ClassTree");
            if (Find("ClassTree").Text != "Skill Tree") throw new Exception("Missing Skill Tree label");
            var mageRoot = Find("Passive" + ClassPassives.Start);
            if (!mageRoot.IsVisibleInTree() || !mageRoot.Disabled || !mageRoot.Text.Contains("Arcanist") ||
                Find("Passive9").IsVisibleInTree()) throw new Exception("Missing Mage paths");
            Click("ClassTree");
            if (!Find("Passive17").Disabled) throw new Exception("Capstone unlocked early");
            if (!Find("Passive0").Disabled) throw new Exception("Mage started in Warrior branch");
            var search = (LineEdit)main.FindChild("PassiveSearch", true, false);
            var nodes = Enumerable.Range(0, CharacterBuild.Tree.Count)
                .Select(i => Find("Passive" + i).GetGlobalRect()).ToArray();
            for (int i = 0; i < nodes.Length; i++)
                for (int j = i + 1; j < nodes.Length; j++)
                    if (nodes[i].Intersects(nodes[j])) throw new Exception($"Overlapping nodes {i}, {j}");
            Click("ZoomIn");
            if (Find("FitTree").Text != "125%") throw new Exception("Zoom button failed");
            search.GrabFocus();
            Press(Key.I);
            if (!search.IsVisibleInTree()) throw new Exception("Search opened inventory");
            void Query(string text)
            {
                search.Text = text;
                search.EmitSignal(LineEdit.SignalName.TextChanged, text);
            }
            Query("cast speed");
            if (Find("NextPassive").Text != "1 match") throw new Exception("Missing cast speed stat search");
            Query("oVeR");
            if (Find("NextPassive").Disabled) throw new Exception("Partial name search failed");
            Click("NextPassive");
            if (!Find("NextPassive").Text.StartsWith("2 /")) throw new Exception("Match navigation failed");
            Query("missing passive");
            if (Find("NextPassive").Text != "No matches") throw new Exception("No-match feedback missing");
            Query("Bastion");
            var treeView = (Control)main.FindChild("TreeViewport", true, false);
            if (!treeView.GetGlobalRect().HasPoint(Find("Passive8").GetGlobalRect().GetCenter()) ||
                !Find("Passive8").Disabled || Find("NextPassive").Text != "1 match")
                throw new Exception("Search missed locked keystone");
            var anchor = Enumerable.Range(1, 24)
                .Select(i => treeView.GetGlobalRect().Position + new Vector2(i * 45, 15))
                .First(point => !Enumerable.Range(0, nodes.Length)
                    .Any(i => Find("Passive" + i).GetGlobalRect().Grow(12).HasPoint(point)));
            var oldPosition = Find("Passive8").GlobalPosition;
            SendInput(new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left,
                Position = anchor }, true);
            SendInput(new InputEventMouseMotion { ButtonMask = MouseButtonMask.Left,
                Position = anchor - new Vector2(10,0), Relative = new(-10,0) }, true);
            SendInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left,
                Position = anchor - new Vector2(10,0) }, true);
            if (Find("Passive8").GlobalPosition.X >= oldPosition.X) throw new Exception("Pan failed");
            Query("");
            SendInput(new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.WheelDown,
                Position = treeView.GetGlobalRect().GetCenter() }, true);
            if (Find("FitTree").Text != "100%") throw new Exception("Wheel zoom failed");
            Click("ZoomOut");
            if (Find("FitTree").Text != "75%") throw new Exception("Zoom out failed");
            Click("Overview");
            for (int i = 0; i < nodes.Length; i++)
                if (!treeView.GetGlobalRect().Encloses(Find("Passive" + i).GetGlobalRect()))
                    throw new Exception($"Missing {i} from overview");
            Query("Red Pact");
            if (!treeView.GetGlobalRect().Encloses(Find("Passive44").GetGlobalRect()))
                throw new Exception("Outer search did not center cluster");
            Query("");
            Click("FitTree");
            player.Build.CollectGold(4);
            Click("Passive9");
            Click("Passive10");
            Click("Passive11");
            if (player.Build.Points != 0 || player.Build.Damage != 10 + swiftBonus || player.Build.Effects.SkillPower != 110)
                throw new Exception("Passive chain failed");
            Click("RefundAll");
            if (player.Build.Points != 3 || player.Build.Damage != 10 + swiftBonus)
                throw new Exception("Refund failed");
            Click("Passive9");
            if (player.Stats.Intelligence != 18 || player.Mana.Maximum != 49)
                throw new Exception("Intelligence did not update mana");
            Click("Passive9");
            if (player.Mana.Maximum != 47 || player.Mana.Current != 0 || player.Build.Points != 3)
                throw new Exception("Passive refund changed current mana or lost points");
            Escape();
            if (GetTree().Paused) throw new Exception("Panel stuck open");
            start = player.Position = new Vector2(-900, 0);
            player.GetNode<Camera2D>("Camera2D").ForceUpdateScroll();
            void Talk(string name)
            {
                var npc = main.GetNode<Resident>("Crypt/" + name);
                var path = NavigationServer2D.MapGetPath(player.GetWorld2D().NavigationMap,
                    new Vector2(0,96), npc.GlobalPosition, true);
                if (path.Length == 0 || path[^1].DistanceTo(npc.GlobalPosition) > 1 || npc.Position.X > -850)
                    throw new Exception($"{name} unreachable or outside west corner, path ends at {path.LastOrDefault()}");
                var point = npc.GetGlobalTransformWithCanvas() * new Vector2(0,-22);
                foreach (bool pressed in new[] { true, false })
                    SendInput(new InputEventMouseButton
                        { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = point }, true);
                if (GetTree().Paused || !Find("Leave").IsVisibleInTree()) throw new Exception("Could not talk to " + name);
            }
            var crypt = main.GetNode<Crypt>("Crypt");
            CheckRewards(crypt, main.VaultPath + ".sets");
            var residents = crypt.GetChildren().OfType<Resident>().ToArray();
            var merchant = crypt.GetNode<Resident>("Merchant");
            var chest = crypt.GetNode<Resident>("Chest");
            player.Position = new(-895,-35);
            player.GetNode<Camera2D>("Camera2D").ForceUpdateScroll();
            void PointAt(Vector2 position) => SendInput(new InputEventMouseMotion { Position = position }, true);
            PointAt(new(20,360));
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (residents.Single(r => r.Selected) != chest) throw new Exception("Nearest target not selected");
            PointAt(merchant.GetGlobalTransformWithCanvas() * new Vector2(0,-69));
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (residents.Single(r => r.Selected) != merchant) throw new Exception("Hovered nameplate not selected");
            Press(Key.Space);
            PointAt(chest.GetGlobalTransformWithCanvas() * new Vector2(0,-20));
            Press(Key.Space);
            if (!Find("BuyBlade").IsVisibleInTree() || residents.Single(r => r.Selected) != merchant)
                throw new Exception("Second interaction replaced active merchant");
            Click("Leave");
            PointAt(new(20,360));
            Press(Key.Space);
            if (!Find("ChestScope").IsVisibleInTree() || residents.Single(r => r.Selected) != chest)
                throw new Exception("Space missed nearest chest");
            Click("Leave");
            player.Position = start;
            player.GetNode<Camera2D>("Camera2D").ForceUpdateScroll();
            Talk("Caller");
            if (crypt.GetNode<Resident>("Portal").Visible || main.FindChild("OpenPortal", true, false) != null) throw new Exception("Early portal");
            if (!Find("StartWave").Disabled || crypt.StartNextWave())
                throw new Exception("Overlapping waves allowed");
            Click("Leave");
            if (crypt.Remaining != 5 || crypt.Incoming != 2) throw new Exception("Opening patrol size");
            for (int wave = 2; wave <= 4; wave++)
            {
                if (wave == 2)
                {
                    foreach (var enemy in crypt.GetChildren().OfType<Hollow>()) enemy.TakeHit(enemy.MaxHealth);
                    for (int frame = 0; frame < 315; frame++)
                        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                    if (crypt.Wave != 1 || crypt.Remaining != 2 || crypt.StartNextWave() ||
                        hud.FindChild("WaveOptions", true, false) != null) throw new Exception("Premature break");
                    foreach (var enemy in crypt.GetChildren().OfType<Hollow>()) enemy.SetPhysicsProcess(false);
                    for (int frame = 0; frame < 110; frame++)
                        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                }
                else crypt._PhysicsProcess(7);
                if (crypt.Incoming != 0) throw new Exception("Reinforcements missing");
                var last = crypt.GetChildren().OfType<Hollow>().First();
                foreach (var mob in crypt.GetChildren().OfType<Hollow>())
                    if (mob != last) mob.TakeHit(mob.MaxHealth);
                last.TakeHit(last.MaxHealth - 1);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                Talk("Caller");
                if (crypt.Remaining != 1 || !Find("StartWave").Disabled || crypt.StartNextWave())
                    throw new Exception("Wave advanced with one surviving Hollow");
                Click("Leave");
                last.TakeHit(1);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                Talk("Caller");
                if (wave == 2)
                {
                    if (!crypt.AutoWaves) throw new Exception("Auto waves should start enabled");
                    Click("Leave");
                    for (int frame = 0; frame < 330; frame++)
                        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                    if (!crypt.AutoWaves) throw new Exception("Auto waves disabled");
                    Talk("Caller");
                    Click("AutoWaves");
                    Click("Leave");
                    if (crypt.AutoWaves) throw new Exception("Auto waves did not stop");
                }
                else if (wave == 3)
                {
                    Click("AutoWaves");
                    Click("Leave");
                    Press(Key.Enter);
                    if (crypt.AutoWaves) throw new Exception("Enter left auto waves on");
                    Press(Key.Enter);
                }
                else Click("StartWave");
                if (GetTree().Paused || crypt.Wave != wave || crypt.Remaining != Math.Min(25, 2 * wave + 1) + 2 + wave / 2 ||
                    crypt.GetNode<Hollow>("North").MaxHealth != 66 + 3 * (wave - 1) ||
                    crypt.GetNode<Hollow>("East").Damage != 14 + (wave - 1) / 2 || player.Build.Gold != 9 ||
                    player.Build.Damage != 10 + swiftBonus || player.Health.Current != 82)
                    throw new Exception($"Wave restart failed {wave} {crypt.Wave} {crypt.Remaining} hp {player.Health.Current} gold {player.Build.Gold}");
            }
            Talk("Merchant");
            Click("Gems");
            if (!Find("LearnFrost").IsVisibleInTree() || !Find("BuyThrift").IsVisibleInTree() ||
                !Find("LearnIronWard").TooltipText.Contains("25%")) throw new Exception("Missing reservation");
            Click("Buy");
            if (player.Build.UseBank) throw new Exception("Bank must start disabled");
            Click("UseBank");
            if (!player.Build.UseBank) throw new Exception("Bank toggle failed");
            Click("UseBank");
            Click("BuyBlade");
            if (player.Build.Gold != 9) throw new Exception("Overspent");
            Click("BuyRefill");
            Click("Sell");
            if (((ItemSocket)Find("Deposit4")).Item != wand) throw new Exception("Sale icon");
            Drag("Deposit4", "Offer0");
            if (((ItemSocket)Find("Offer0")).Item != wand) throw new Exception("Drag to sale tray");
            Click("ConfirmTrade");
            if (player.Build.Gold != 14 || player.Build.Items.Count != 5 || player.Build.CanRefill)
                throw new Exception("Merchant transaction failed");
            Click("Leave");
            Talk("Smith");
            if (main.FindChild("Upgrade", true, false) != null ||
                main.FindChild("Orbs", true, false) != null)
                throw new Exception("Unexpected forge tab");
            if (main.FindChild("MakeOrb", true, false) != null) throw new Exception("Orb crafting still available");
            var smithBag = Find("Deposit0").GetParent<InventoryView>();
            var smithWeapon = player.Build.Worn(GearSlot.Weapon);
            smithBag.GetNode<Button>("WornWeapon").EmitSignal(Button.SignalName.Pressed);
            if (player.Build.Worn(GearSlot.Weapon) != null) throw new Exception("Unequip at Bram failed");
            Click("Deposit" + (player.Build.Items.Count - 1));
            if (player.Build.Worn(GearSlot.Weapon) != smithWeapon)
                throw new Exception("Equip in Craft tab failed");
            player.Build.CollectOrb(Orb.Transmutation);
            player.Build.ApplyOrb(Orb.Transmutation, smithWeapon!);
            if (player.Build.Worn(GearSlot.Weapon)?.Quality != Quality.Magic ||
                player.Build.Count(Orb.Transmutation) != 0 || player.Build.Gold != 14)
                throw new Exception("Orb upgrade failed");
            Escape();
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (player.Position != start) throw new Exception("NPC click moved player");
            foreach (var service in new[] { "Merchant", "Chest" })
            {
                int index = player.Build.Items.Count;
                player.Build.Store(new Gear("Orb test", GearSlot.Belt, new Bonus()));
                player.Build.CollectOrb(Orb.Transmutation);
                Talk(service);
                Click("Deposit" + (index + 1), MouseButton.Right);
                Click("Deposit" + index);
                if (player.Build.Items[index].Quality != Quality.Magic || player.Build.Count(Orb.Transmutation) != 0)
                    throw new Exception("Backpack orb targeting failed at " + service);
                Click("Leave");
                int startingGoldForOrb = player.Build.Gold;
                player.Build.Sell(player.Build.Items[index]);
                player.Build.ChangeCurrency(Currency.Gold, startingGoldForOrb - player.Build.Gold);
            }
            while (!player.Build.BagFull)
                player.Build.Store(new Gear("Spare", GearSlot.Charm, new Bonus(Guard: 1)));
            var weapon = player.Build.Worn(GearSlot.Weapon)!;
            if (player.Build.Toggle(weapon) || !player.Build.Equipped(weapon))
                throw new Exception("Full bag allowed removal");
            var overflow = new LootDrop { Position = player.Position,
                Contents = new Loot(12, new Gear("Overflow", GearSlot.Armor, new Bonus(Guard: 2))) };
            main.GetNode("Crypt").AddChild(overflow);
            var orbDrop = new LootDrop { Position = player.Position, DroppedOrb = Orb.Chaos };
            main.GetNode("Crypt").AddChild(orbDrop);
            for (int frame = 0; frame < 26; frame++)
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (player.Build.Gold != 26 || player.Build.Buy(Stock.Blade))
                throw new Exception("Full backpack trade failed");
            if (!IsInstanceValid(overflow) || !overflow.IsInsideTree() || overflow.Position != start)
                throw new Exception("Full backpack removed or moved ground loot");
            if (!IsInstanceValid(orbDrop) || !orbDrop.Visible || player.Build.Count(Orb.Chaos) != 0)
                throw new Exception("Full bag lost ground orb");
            player.Position = start + new Vector2(100, 0);
            player.Build.Sell(player.Build.Items[0]);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (!IsInstanceValid(overflow) || player.Build.Items.Count != CharacterBuild.Capacity - 1)
                throw new Exception("Ground loot picked up out of range");
            player.Position = start;
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (IsInstanceValid(overflow) || player.Build.Gold != 28 || player.Build.Items[^1].Name != "Overflow")
                throw new Exception("Drop retry lost gear or repeated gold");
            Talk("Merchant");
            Click("Sell");
            if (!Find("QuickSell").Text.EndsWith("Off")) throw new Exception("Quick Sell persisted between visits");
            Click("QuickSell");
            if (player.Build.Sell(weapon)) throw new Exception("Equipped gear sold");
            Click("Deposit15");
            if (player.Build.Gold != 30 || player.Build.Items.Count != 15)
                throw new Exception("Quick Sell failed");
            Click("Leave");
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (IsInstanceValid(orbDrop) || player.Build.Count(Orb.Chaos) != 1 || !player.Build.BagFull)
                throw new Exception("Orb pickup retry failed");
            player.Build.MoveCurrency(Currency.Chaos, true);
            Talk("Smith");
            Click("Recycle");
            if (player.Build.Recycle(weapon))
                throw new Exception("Equipped gear recycled");
            foreach (int index in new[] { 14, 13 })
            {
                Click("Deposit" + index);
                Click("ConfirmTrade");
            }
            if (player.Build.Materials != new Materials(2,0)) throw new Exception("Salvage yield failed");
            Click("Craft");
            Click("Magic");
            if (!Find("CraftArmor").Disabled) throw new Exception("Insufficient dust ignored");
            Click("Common");
            Click("BaseInt");
            var weapons = (OptionButton)Find("WeaponType");
            if (weapons.ItemCount != 12) throw new Exception("Missing weapon recipes");
            weapons.EmitSignal(OptionButton.SignalName.ItemSelected, Array.IndexOf(Weapons.OneHand, WeaponType.Wand));
            if (Find("CraftWeapon").GetNode<ItemSocket>("Icon").Item?.Weapon != WeaponType.Wand)
                throw new Exception("Weapon preview did not change");
            Click("CraftWeapon");
            if (player.Build.Items[^1].Attribute != null || player.Build.Items[^1].Requirement != GearAttribute.Int ||
                player.Build.Items[^1].Weapon != WeaponType.Wand || player.Build.Materials != default ||
                player.Build.Items.Count != 14) throw new Exception("Craft failed");
            Click("Leave");
            foreach (var spare in player.Build.Items.TakeLast(3).ToArray()) player.Build.Transfer(spare, true);
            Talk("Merchant");
            Click("Gems");
            foreach (var skill in Enum.GetValues<Skill>().Where(s => !SkillBook.IsAura(s)))
            {
                var icon = Find("Learn" + skill);
                var info = SkillBook.Info(skill);
                if (!icon.IsVisibleInTree() || icon.Size != new Vector2(58,58) || icon.Text != "" ||
                    !icon.TooltipText.Contains($"{info.Price} gold") || !icon.TooltipText.Contains(info.Description))
                    throw new Exception($"Missing skill gem icon or details for {skill}");
            }
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click("LearnFrost");
            if (player.Build.Skills[0] != null || player.Build.Gold != 25)
                throw new Exception("First skill purchase failed");
            Click("LearnLance");
            if (player.Build.Gold != 19 || player.Build.Skills[1] != null ||
                player.Build.BuySkill(Skill.Lance)) throw new Exception("Skill purchase failed");
            Click("Leave");
            Press(Key.K);
            if (!Find("SupportThrift").Disabled) throw new Exception("Support available for free");
            Press(Key.K);
            Talk("Merchant");
            Click("Gems");
            var supportButton = Find("BuyThrift");
            if (supportButton.Size != new Vector2(58,58) || !supportButton.TooltipText.Contains("4 gold") ||
                !supportButton.TooltipText.Contains(SkillBook.Description(Support.Thrift)))
                throw new Exception("Support icon or price tooltip missing");
            var supportSearch = (LineEdit)Find("BuyThrift").GetNode("../../../..").FindChild("SupportSearch", true, false);
            supportSearch.EmitSignal(LineEdit.SignalName.TextChanged, "greater multiple");
            if (!Find("BuyGreaterMultipleProjectiles").IsVisibleInTree() || Find("BuyFork").IsVisibleInTree())
                throw new Exception("Projectile gem search");
            supportSearch.EmitSignal(LineEdit.SignalName.TextChanged, "sHaT");
            if (Find("BuyThrift").IsVisibleInTree() || !Find("BuyShatter").IsVisibleInTree()) throw new Exception("Support filter");
            supportSearch.EmitSignal(LineEdit.SignalName.TextChanged, "");
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click("BuyThrift");
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click("BuyRime");
            if (player.Build.Gold != 11) throw new Exception("Support cost");
            Click("Leave");
            var chestArmor = new Gear("Test plate", GearSlot.Armor, new());
            if (!player.Build.Store(chestArmor) || !player.Build.Toggle(chestArmor)) throw new Exception("Equip body armor");
            Press(Key.K);
            var rows = SkillBook.SortedSkills.Select(skill => Find("Gem" + skill).GetGlobalRect()).ToArray();
            if (rows.Zip(rows.Skip(1)).Any(pair => pair.First.Intersects(pair.Second)) ||
                rows.Any(row => row.End.X > Find("GemFrost").GlobalPosition.X + 150))
                throw new Exception("Linked gem rows overlap");
            Drag("GemFrost", "SocketArmor0");
            if (chestArmor.Sockets[0]?.Active != Skill.Frost) throw new Exception("Linked gem drag failed");
            Click("GemLance");
            Click("SocketArmor1");
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click("SupportThrift");
            Click("SocketArmor2");
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Drag("SupportRime", "SocketArmor5");
            if (player.Build.Skills.Linked(Skill.Frost) != Support.Thrift ||
                player.Build.Skills.Linked(Skill.Lance) != (Support.Thrift | Support.Rime))
                throw new Exception("Support compatibility failed");
            Click("SocketArmor5", MouseButton.Right);
            if (player.Build.Skills.Stored(Support.Rime) == null) throw new Exception("Right click support removal");
            Press(Key.I);
            var rack = (ItemSocket)Find("WornArmor");
            var pointOnGem = rack.GlobalPosition + rack.GemPosition(0);
            foreach (bool pressed in new[] { true, false })
                SendInput(new InputEventMouseButton { Position = pointOnGem, ButtonIndex = MouseButton.Right, Pressed = pressed }, true);
            if (chestArmor.Sockets[0] != null) throw new Exception("Right click equipped gem removal");
            int loose = Enumerable.Range(0, CharacterBuild.Capacity).Single(i => player.Build.GemAt(i)?.Active == Skill.Frost);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click("WornArmor");
            string packedArmor = "Gear" + (player.Build.Items.Count - 1);
            int packedGem = Enumerable.Range(0, CharacterBuild.Capacity).Single(i => player.Build.GemAt(i)?.Active == Skill.Frost);
            int used = player.Build.UsedSlots;
            Drag("Gear" + packedGem, packedArmor);
            if (chestArmor.Sockets[0]?.Active != Skill.Frost || chestArmor.Sockets[1]?.Active != Skill.Lance ||
                player.Build.Skills.Source(Skill.Frost) != null || player.Build.Skills.SlotOf(Skill.Frost) >= 0 ||
                player.Build.UsedSlots != used - 1) throw new Exception("Backpack auto-socket failed");
            Click(packedArmor);
            if (player.Build.Skills.Source(Skill.Frost) != chestArmor || player.Build.Skills.SlotOf(Skill.Frost) < 0)
                throw new Exception("Equipping pre-socketed gear failed");
            foreach (bool pressed in new[] { true, false })
                SendInput(new InputEventMouseButton { Position = pointOnGem, ButtonIndex = MouseButton.Right, Pressed = pressed }, true);
            Drag("Gear" + loose, "WornArmor");
            if (chestArmor.Sockets[0]?.Active != Skill.Frost) throw new Exception("Backpack gem drag failed");
            player.Build.Skills.Remove(chestArmor, 0);
            Press(Key.K);
            Click("SocketArmor1");
            Click("SocketArmor2");
            Click("GemFrost");
            Click("SocketWeapon0");
            Click("GemLance");
            Click("SocketWeapon1");
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click("SupportThrift");
            Click("SocketWeapon2");
            Press(Key.K);
            if (!player.Build.Toggle(chestArmor)) throw new Exception("Remove body armor");
            var empty = bar.GetNode<SkillSlot>("SlotR");
            empty._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
            var choices = empty.GetChildren().OfType<PopupMenu>().Single();
            if (choices.ItemCount != 2) throw new Exception("HUD must list equipped skills");
            choices.EmitSignal(PopupMenu.SignalName.IdPressed, (long)Skill.Frost);
            choices.Hide();
            if (player.Build.Skills[2] != Skill.Frost) throw new Exception("HUD assignment failed");
            player.Build.Skills.Equip(Skill.Frost, 0);
            Talk("Merchant");
            Click("Gems");
            if (!Find("LearnLance").Disabled || SkillBook.Keys.Any(key => FindChild("Lance" + key, true, false) != null))
                throw new Exception("Mara should only offer gem purchases");
            Click("Leave");
            var firstSlot = bar.GetNode<SkillSlot>("SlotQ");
            firstSlot._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
            var swap = firstSlot.GetChildren().OfType<PopupMenu>().Single();
            swap.EmitSignal(PopupMenu.SignalName.IdPressed, (long)Skill.Lance);
            swap.Hide();
            if (player.Build.Skills.Effective(Skill.Lance).Mana != 5)
                throw new Exception("Support lost during assignment");
            if (player.Build.Skills[0] != Skill.Lance || player.Build.Skills[1] != Skill.Frost)
                throw new Exception("Skill assignment failed");
            foreach (var spare in player.Build.Stash.ToArray()) player.Build.Transfer(spare, false);
            Talk("Merchant");
            Click("Sell");
            if (!Find("QuickSell").Text.EndsWith("Off")) throw new Exception("Quick Sell persisted between visits");
            Click("QuickSell");
            int beforeSale = player.Build.Gold;
            int expected = player.Build.Items.Where(item => !player.Build.Equipped(item)).Sum(Trade.Value);
            Click("SellAll");
            if (expected <= 0 || player.Build.Gold != beforeSale) throw new Exception("Bulk preview failed");
            Click("ConfirmTrade");
            if (player.Build.Gold != beforeSale + expected || !Find("SellAll").Disabled ||
                player.Build.Items.Count != 0 || !player.Build.Equipped(weapon))
                throw new Exception("Bulk sale failed");
            Click("Leave");
            Talk("Merchant");
            foreach (var (group, bases) in Trade.Catalog)
            {
                Click("Shop" + group);
                foreach (var stock in bases)
                {
                    var offer = stock.Preview(player.Build.Level);
                    var buy = Find("Buy" + stock.Id);
                    var icon = buy.GetNode<ItemSocket>("Icon");
                    string offerText = buy.Text + buy.TooltipText + icon.AccessibilityName;
                    if (offerText.Contains('+') || offerText.Contains("Rare") || offerText.Contains("Magic") ||
                        icon.AccessibilityName != offer.Name || !buy.Text.Contains(offer.Requirements) ||
                        !buy.Text.Contains($"{stock.Price} gold")) throw new Exception("Vendor preview leaked modifiers or hid purchase details");
                }
            }
            Click("ShopWeapons");
            int wallet = player.Build.Gold;
            Click("BuyBlade");
            var blade = player.Build.Items.Single();
            if (!blade.Identified || blade.RequiredLevel != player.Build.Level || blade.Weapon != WeaponType.Sword ||
                blade.Quality == Quality.Common || main.FindChild("BuyBlade", true, false) != null ||
                player.Build.Buy(Stock.Blade)) throw new Exception("Wrong stock or duplicate sale");
            Click("RefreshStock");
            if (!Find("BuyBlade").IsVisibleInTree() || player.Build.Gold != wallet - 20)
                throw new Exception("Vendor refresh failed");
            Click("Leave");
            player.Build.Store(new Gear("Spare", GearSlot.Charm, new Bonus(Guard: 1)));
            Talk("Smith");
            Click("Recycle");
            Click("QuickRecycle");
            Click("Deposit1");
            if (player.Build.Materials != new Materials(1,0)) throw new Exception("Quick recycle");
            Click("RecycleAll");
            if (player.Build.Items.Count != 1) throw new Exception("Premature recycling");
            if (!Find("ConfirmTrade").Text.Contains(Crafting.Salvage(blade.Quality).ToString()))
                throw new Exception("Incorrect shard preview");
            Click("ConfirmTrade");
            if (player.Build.Items.Count != 0 || !player.Build.Equipped(weapon) ||
                player.Build.Materials != new Materials(1,0) ||
                player.Build.Amount(Currency.AlterationShard) != Crafting.Salvage(blade.Quality).Alteration ||
                player.Build.Amount(Currency.ChaosShard) != Crafting.Salvage(blade.Quality).Chaos)
                throw new Exception("Bulk recycle");
            Click("Leave");
            var scrap = new Gear("Scrap", GearSlot.Belt, new());
            if (!player.Build.Store(scrap) || !player.Build.Recycle(scrap)) throw new Exception("Scroll supply");
            player.Build.Store(new Gear("Band", GearSlot.Ring, new(Fire: 20)));
            Talk("Chest");
            Click("ChestScope");
            if (!Find("Deposit0").Disabled) throw new Exception("Early shared deposit");
            Click("ChestScope");
            var bag = Find("Deposit0").GetParent<InventoryView>();
            if (!bag.IsVisibleInTree() || Find("Withdraw0").GetGlobalRect().End.X >= bag.GlobalPosition.X ||
                Find("Withdraw0").GetParent() == bag)
                throw new Exception("Chest and inventory must open side by side");
            Click("Deposit0");
            if (((ItemSocket)Find("Withdraw0")).Item == null || ((ItemSocket)Find("Deposit0")).Item != null)
                throw new Exception("Transfer did not refresh both panels");
            Click("Depositsupplies");
            if (!Find("BankChest").Disabled || player.Build.Materials != default || player.Build.Stash.Count != 1)
                throw new Exception("Deposit failed");
            foreach (var currency in Enum.GetValues<Currency>())
                if (FindChild(currency + "Icon", true, false) is not Control icon || !icon.IsVisibleInTree())
                    throw new Exception($"Missing {currency} icon");
            if (Find("WithdrawGold").Size.X > 86 || Find("WithdrawGold").Size.Y > 32)
                throw new Exception("Oversized currency button");
            int goldBefore = player.Build.Gold;
            Click("TransferQuantity");
            Click("DepositGold");
            if (player.Build.Gold != goldBefore - 1 || player.Build.Amount(Currency.Gold, true) != 1)
                throw new Exception("Currency deposit failed");
            Click("WithdrawGold");
            if (player.Build.Gold != goldBefore) throw new Exception("Currency withdrawal failed");
            Click("Gear");
            Click("Withdraw0");
            Click("Withdrawsupplies");
            if (player.Build.Materials == default || player.Build.Items.Count != 1)
                throw new Exception("Withdrawal failed");
            Click("Leave");
            if (bag.IsVisibleInTree()) throw new Exception("Inventory stayed open after leaving chest");
            var hidden = Crafting.Roll(GearSlot.Weapon, Quality.Magic, new Random(18), 5, weapon: WeaponType.Sceptre);
            hidden.Identified = false;
            player.Build.Store(hidden);
            Press(Key.I);
            var unidentified = (ItemSocket)Find("Gear1");
            if (unidentified.Item != hidden || !unidentified.AccessibilityName.Contains("Unidentified") ||
                unidentified.AccessibilityName.Contains(hidden.Bonus.Description))
                throw new Exception("Unidentified slot lost its item or revealed modifiers");
            Click("MakeScroll");
            if (!Find("Gear2").TooltipText.Contains("Identification scroll ×1"))
                throw new Exception("Missing scroll stack");
            Click("Gear1");
            if (!Find("Gear2").TooltipText.Contains("Chaos orb ×1") || !Find("Gear3").TooltipText.Contains("shard") ||
                !Find("Gear4").TooltipText.Contains("Rime") || Find("Gear5").TooltipText != "")
                throw new Exception("Consuming the last scroll did not free its slot");
            if (!hidden.Identified || unidentified.AccessibilityName.Contains("Unidentified") || player.Build.Scrolls != 0 || player.Build.Equipped(hidden))
                throw new Exception("Scroll identification failed");
            void Shift(bool pressed) => SendInput(new InputEventKey
                { Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = pressed }, true);
            Shift(true);
            var roll = hidden.Rolls[0];
            string bounds = $"{roll.Minimum}–{roll.Maximum}";
            if (!details.Text.Contains(bounds) || !details.Text.Contains($"T{roll.Tier}") || !details.Text.Contains("Compared with"))
                throw new Exception("Missing tier ranges " + details.Text);
            Shift(false);
            if (details.Text.Contains(bounds)) throw new Exception("Shift stuck");
            Click("Ranges");
            Click("Gear1");
            if (!details.Text.Contains(bounds)) throw new Exception("Touch ranges failed");
            Click("CloseBag");
            player.Build.CollectGold(2);
            Talk("Merchant");
            int scrollGold = player.Build.Gold;
            Click("BuyScroll");
            if (player.Build.Scrolls != 1 || player.Build.Gold != scrollGold - 2) throw new Exception("Scroll purchase failed");
            Click("Leave");
            var magic = new Gear("Veiled belt", GearSlot.Belt, new(), Quality.Magic) { Identified = false };
            var rare = new Gear("Veiled helm", GearSlot.Helmet, new(), Quality.Rare) { Identified = false };
            player.Build.Store(magic);
            player.Build.Store(rare);
            Talk("Smith");
            int forgeGold = player.Build.Gold;
            Click("IdentifyAll");
            if (!magic.Identified || !rare.Identified || !Find("IdentifyAll").Disabled ||
                player.Build.Scrolls != 1 || player.Build.Gold != forgeGold)
                throw new Exception("Free identification failed");
            player.Build.Store(new Gear("Scrap", GearSlot.Belt, new()));
            player.Build.Recycle(player.Build.Items[^1]);
            player.Build.Store(new Gear("Scrap", GearSlot.Belt, new()));
            player.Build.Recycle(player.Build.Items[^1]);
            Click("Craft");
            var iron = player.Build.Materials.Iron;
            Click("CraftScroll");
            if (player.Build.Scrolls != 2 || player.Build.Materials.Iron != iron - 2) throw new Exception("Forge scroll failed");
            Click("Leave");
            for (int wave = 4; wave <= 15; wave++)
            {
                if (!player.Build.Equipped(weapon) ||
                    crypt.Wave != wave || crypt.Remaining != Math.Min(25, 2 * wave + 1) + 2 + wave / 2 ||
                    player.Build.Skills[0] != Skill.Lance || player.Build.Skills.Linked(Skill.Lance) != Support.Thrift)
                    throw new Exception("Wave size or build persistence failed");
                int expectedMobs = crypt.Remaining;
                int initial = crypt.GetChildren().OfType<Hollow>().Count();
                crypt._PhysicsProcess(3.5);
                if (crypt.Incoming == 0 || crypt.GetChildren().OfType<Hollow>().Count() <= initial)
                    throw new Exception("Timed pack missing with no kills");
                crypt._PhysicsProcess(3.5);
                var mobs = crypt.GetChildren().OfType<Hollow>().ToArray();
                if (player.Build.ClassPoints != (wave - 1) / 5 || mobs.Length != expectedMobs || crypt.Incoming != 0) throw new Exception("Wave spawn total");
                if (mobs.Count(m => m.Guardian != null) != (wave % 5 == 0 ? 1 : 0))
                    throw new Exception("Guardian placement failed");
                foreach (var mob in mobs)
                {
                    var path = NavigationServer2D.MapGetPath(player.GetWorld2D().NavigationMap,
                        new Vector2(0,96), mob.GlobalPosition, true);
                    if (path.Length == 0 || path[^1].DistanceTo(mob.GlobalPosition) > 1)
                        throw new Exception($"Unreachable enemy at {wave} {mob.Position} path {string.Join(", ", path)}");
                    if (mob.Guardian != null)
                    {
                        mob.SetPhysicsProcess(false);
                        player.Health.SetCurrent(player.Health.Maximum);
                        player.Shield.SetCurrent(player.Shield.Maximum);
                        mob.Position = new(0, -96);
                        player.Position = new(0, -176);
                        int before = player.Health.Current * 10 + player.Shield.Current;
                        mob._PhysicsProcess(.01);
                        if (mob.Warnings.Length != (wave == 15 ? 3 : 1) || player.Health.Current * 10 + player.Shield.Current != before)
                            throw new Exception("Missing boss warning");
                        if (wave == 10) player.Position = new(80, -176);
                        mob._PhysicsProcess(1.01);
                        if ((player.Health.Current * 10 + player.Shield.Current == before) != (wave == 10) || mob.Warnings.Length != 0)
                            throw new Exception($"Boss hit or dodge failed in {wave}");
                    }
                    mob.TakeHit(mob.MaxHealth);
                }
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (wave % 5 == 0)
                {
                    crypt.SetAutoWaves(true);
                    crypt._PhysicsProcess(10);
                    if (player.Build.ClassPoints != wave / 5 || player.Build.ResistancePenalty != wave / 5 * 20 || !crypt.BossCleared || crypt.Wave != wave || crypt.Finished)
                        throw new Exception("Skipped boss storage");
                    for (int frame = 0; frame < 16; frame++)
                        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                    if (wave == 5)
                    {
                        Press(Key.P);
                        Click("ClassTree");
                        Click("Passive" + ClassPassives.Start);
                        if (player.Stats.Intelligence != 20 || player.Build.ClassPoints != 0)
                            throw new Exception("Wave 5 path purchase");
                        Click("RefundAll");
                        Escape();
                        CheckSpending(crypt, main.VaultPath + ".payments");
                        player.Build.Skills.Stored(Support.Rime)!.Gain(125);
                        Talk("Chest");
                        Click("ChestScope");
                        Click("Deposit1");
                        Click("DepositGold");
                        Click("BankChest");
                        if (player.Build.Stash.Count != 0 || player.Build.Amount(Currency.Gold, true) != 0 ||
                            !Find("BankChest").Disabled) throw new Exception("Quick bank transfer failed");
                        Click("ChestScope");
                        if (player.Build.Items.Contains(hidden)) throw new Exception("Gear deposit failed");
                        Click("Gems");
                        Click("Deposit" + (player.Build.UsedSlots - 1));
                        Click("Leave");
                    }
                    if (wave == 15)
                    {
                        int baseline = crypt.NextWaveSize;
                        Press(Key.P);
                        Click("AtlasTree");
                        Click("AtlasVanguard");
                        if (player.Build.AtlasPoints != 10) throw new Exception("Atlas cap or prerequisite failed");
                        Click("AtlasSwarm");
                        Click("AtlasVanguard");
                        Click("AtlasCovenant");
                        if (player.Build.AtlasPoints != 7 || crypt.NextWaveSize != baseline + 2 ||
                            player.Build.ActiveAtlas != Atlas.None) throw new Exception("Atlas wave preview");
                        Click("AtlasReach");
                        Click("AtlasToll");
                        Click("AtlasCollector");
                        Click("AtlasCache");
                        Click("AtlasInsight");
                        Click("AtlasRelics");
                        Click("AtlasVault");
                        if (crypt.NextWaveSize != baseline + 6) throw new Exception("Vault wave cost");
                        Click("Backtopassives");
                        Escape();
                        Talk("Caller");
                        Click("OpenPortal");
                        if (!crypt.GetNode<Resident>("Portal").Visible) throw new Exception("Missing portal");
                        player.Build.CollectGold(CharacterBuild.BlessingCost);
                        Talk("Portal");
                        Click("Might");
                        if (!player.Build.Buffs.HasFlag(WorldBuff.Might)) throw new Exception("Portal purchase");
                        Click("Leave");
                        Talk("Caller");
                        Click("StartWave");
                        if (crypt.Remaining != baseline + 6 || player.Build.ActiveAtlas.ArrivalRank(0) != MonsterRank.Rare)
                            throw new Exception("Atlas wave activation");
                        if (!crypt.Endless || crypt.Wave != 16 || player.Build.ResistancePenalty != 60 ||
                            Crypt.GuardianName(20) == null) throw new Exception("Endless transition");
                        var unknown = new Gear("Unknown", GearSlot.Ring, new(), Quality.Magic) { Identified = false };
                        int coins = player.Build.Gold;
                        var atlasDrop = new LootDrop { Position = player.Position + new Vector2(300, 0), Contents = new Loot(5, unknown) };
                        crypt.AddChild(atlasDrop);
                        atlasDrop._PhysicsProcess(.4);
                        if (player.Build.Gold != coins + 5 || atlasDrop.IsQueuedForDeletion() || unknown.Identified)
                            throw new Exception("Collector should leave distant gear alone");
                        atlasDrop.Position = player.Position + new Vector2(90, 0);
                        atlasDrop._PhysicsProcess(.1);
                        if (!unknown.Identified || !player.Build.Items.Contains(unknown) || player.Build.Gold != coins + 5)
                            throw new Exception("Atlas pickup radius or identification");
                        CheckSpecialists(crypt, player);
                        player.Health.SetCurrent(0);
                        break;
                    }
                }
                if (wave == 4)
                {
                    for (int frame = 0; frame < 18; frame++)
                        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                    foreach (var shortcut in new[] { "Shop&Skills", "Forge", "Chest", "WaveOptions" })
                        if (hud.FindChild(shortcut, true, false) != null) throw new Exception($"HUD shortcut {shortcut} survived");
                    Talk("Merchant");
                    if (GetTree().Paused || !Find("Leave").IsVisibleInTree()) throw new Exception("Intermission shop failed");
                    Click("Leave");
                }
                player.Position = new(0,365);
                if (!crypt.StartNextWave()) throw new Exception("Next wave failed");
                var spawned = crypt.GetChildren().OfType<Hollow>().ToArray();
                if (spawned.Any(m => m.Position.DistanceTo(player.Position) < 180 ||
                    spawned.Any(other => other != m && other.Position.DistanceTo(m.Position) < 22)))
                    throw new Exception("Unsafe survival spawn");
            }
            async System.Threading.Tasks.Task Retry()
            {
                for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                Escape();
                if (!GetTree().Paused || player.CanProcess() || !hud.IsVisibleInTree() ||
                        main.GetNode<Player>("Crypt/Player") != player || !Find("DeathMainMenu").IsVisibleInTree())
                        throw new Exception("Death dialog did not preserve the paused arena");
                Click("DeathRetry");
                if (GetTree().Paused) throw new Exception("Retry left game paused");
                player = main.GetNode<Player>("Crypt/Player");
                hud = (GameHud)main.FindChild("GameHud", true, false);
                if (player.Character.Name != "Ash" || player.Build.Skills[0] != null || player.Build.Gold != 0)
                    throw new Exception("Retry did not reset build");
            }
            await Retry();
            if (player.Build.Buffs != 0 || player.Build.WorldBuffsUnlocked) throw new Exception("Endgame survived death");
            var shared = new SharedChest(main.GetNode<Crypt>("Crypt"), player.Build, main.VaultPath);
            if (!shared.Available || shared.Items.Count != 1 || shared.Items[0].Weapon != hidden.Weapon || shared.Items[0].Attribute != hidden.Attribute || shared.Items[0].Bonus != hidden.Bonus ||
                !shared.Items[0].Identified || shared.Items[0].RequiredLevel != 5 || shared.Gems.Count != 1 || shared.Gems[0] is not { Level: 2, Experience: 25 } ||
                shared.Count(Currency.Gold) == 0 || shared.CanDeposit) throw new Exception("Shared storage reload failed");
            if (!shared.MoveGear(shared.Items[0], false) || !shared.MoveGem(shared.Gems[0], false) ||
                !shared.MoveFunds(Currency.Gold, false, int.MaxValue) || player.Build.Skills.Stored(Support.Rime) == null)
                throw new Exception("Shared withdrawal failed");
            var reopened = new SharedChest(main.GetNode<Crypt>("Crypt"), player.Build, main.VaultPath);
            if (reopened.Items.Count != 0 || reopened.Gems.Count != 0 || reopened.Count(Currency.Gold) != 0)
                throw new Exception("Vault withdrawal duplicated items");
            var legacy = new
            {
                Items = new[] { new { Name = "Old bow", Slot = GearSlot.Weapon, Level = 4, Quality = Quality.Common,
                    Weapon = WeaponType.Bow, TwoHanded = true, Attribute = GearAttribute.Int, Identified = true,
                    Rolls = new[] { GearRoll.Existing(GearStat.PhysicalDamage, 8), GearRoll.Existing(GearStat.Shield, 5) } } },
                Gems = Array.Empty<object>(), Funds = new { }
            };
            System.IO.File.WriteAllText(main.VaultPath, System.Text.Json.JsonSerializer.Serialize(legacy));
            var migrated = new SharedChest(main.GetNode<Crypt>("Crypt"), player.Build, main.VaultPath);
            if (!migrated.Available || migrated.Items.Single() is not { Attribute: null, Requirement: GearAttribute.Dex,
                RequiredPoints: 13, SocketCount: 6, Bonus: { PhysicalDamage: 8, Shield: 0 } })
                throw new Exception("Legacy weapon migration failed");
            System.IO.File.Delete(main.VaultPath);
            foreach (var slot in new[] { GearSlot.Weapon, GearSlot.Armor, GearSlot.Helmet, GearSlot.Belt, GearSlot.Boots })
            {
                var piece = new Gear("Test", slot, new(), twoHanded: slot == GearSlot.Weapon, weapon: WeaponType.Staff);
                if (!player.Build.Store(piece) || !player.Build.Toggle(piece)) throw new Exception("Socket test setup");
            }
            Press(Key.K);
            if (!Find("SocketWeapon5").IsVisibleInTree()) throw new Exception("Missing sixth staff socket");
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click("SupportRime");
            Click("GemPage");
            Click("SocketBoots3");
            if (player.Build.Worn(GearSlot.Boots)!.Sockets[3]?.Modifier != Support.Rime)
                throw new Exception("Lost selected gem across gear pages");
            Press(Key.K);
            player.Build.CollectOrb(Orb.Transmutation);
            string orbSlot = "Gear" + player.Build.Items.Count;
            Press(Key.I);
            var stack = Find(orbSlot);
            SendInput(new InputEventMouseMotion { Position = stack.GetGlobalRect().GetCenter() }, true);
            var orbCard = (Label)main.FindChild("ItemDetails", true, false);
            if (!orbCard.IsVisibleInTree() || !orbCard.Text.Contains("Common to Magic"))
                throw new Exception("Orb hover did not show the effect");
            if (!stack.TooltipText.Contains("Common to Magic") || !stack.TooltipText.Contains("Right-click"))
                throw new Exception("Missing backpack orb tooltip");
            Click(orbSlot, MouseButton.Right);
            Click("WornWeapon");
            Click("Gear6");
            if (player.Build.Worn(GearSlot.Weapon) == null || player.Build.Count(Orb.Transmutation) != 1 ||
                player.Build.Items[6].Quality != Quality.Magic) throw new Exception("Invalid orb target changed gear");
            Escape();
            if (GetTree().Paused || !stack.IsVisibleInTree()) throw new Exception("Esc did not cancel targeting");
            Click(orbSlot, MouseButton.Right);
            Click("Gear0");
            if (player.Build.Items[0].Quality != Quality.Magic || player.Build.Count(Orb.Transmutation) != 0 ||
                stack.TooltipText != "") throw new Exception("Backpack orb failed");
            Press(Key.I);
            var xp = hud.GetNode<ProgressBar>("Bar/Experience");
            player.Build.RewardKill(0);
            if (xp.Value != 30 || xp.MaxValue != 100) throw new Exception("XP bar did not advance");
            player.Build.RewardKill(4);
            if (xp.Value != 0 || xp.MaxValue != 151) throw new Exception("XP bar lost level overflow");
            while (player.Build.Level < 5) player.Build.RewardKill(4);
            Press(Key.P);
            Click("ClassTree");
            if (!Find("Passive" + ClassPassives.Start).Disabled || player.Build.Points != 7 || player.Build.ClassPoints != 0)
                throw new Exception("Level 5 should only grant shared points");
            Escape();
            var arena = main.GetNode<Crypt>("Crypt");
            // The replacement arena's navigation region can sync after the first physics ticks.
            var map = player.GetWorld2D().NavigationMap;
            var merchantPosition = arena.GetNode<Resident>("Merchant").GlobalPosition;
            for (int frame = 0; frame < 60; frame++)
            {
                if (NavigationServer2D.MapGetPath(map, new Vector2(0,96), merchantPosition, true).Length > 0) break;
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            }
            foreach (bool shop in new[] { false, true })
            {
                var attacker = arena.GetNode<Hollow>(shop ? "East" : "North");
                attacker.Position = player.Position + new Vector2(shop ? -32 : 32, 0);
                int before = player.Health.Current + player.Shield.Current;
                double arrival = arena.ArrivalTime;
                if (shop) Talk("Merchant");
                else Press(Key.I);
                for (int frame = 0; frame < 6; frame++)
                    await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                if (player.Health.Current + player.Shield.Current >= before || arena.ArrivalTime >= arrival)
                    throw new Exception($"Combat or wave timer stopped during {(shop ? "trade" : "inventory")}");
                if (!shop) Escape();
            }
            player.Health.SetCurrent(0);
            await Retry();
            if (player.Build.Buffs != 0) throw new Exception("World buff survived death");
            if (hud.GetNode<ProgressBar>("Bar/Experience").Value != 0) throw new Exception("XP bar did not reset");
            player.Position = new(80, 96);
            Escape();
            if (!GetTree().Paused || player.CanProcess() || main.GetNode<Crypt>("Crypt").GetChildren().OfType<Hollow>().Any(m => m.CanProcess()))
                throw new Exception("Game menu failed to pause combat");
            Click("Controls");
            Click("BindUp");
            SendInput(new InputEventKey { Keycode = Key.K, PhysicalKeycode = Key.K, Pressed = true }, true);
            if (!InputMap.ActionHasEvent("move_up", new InputEventKey { PhysicalKeycode = Key.K }) ||
                InputMap.ActionHasEvent("move_up", new InputEventKey { PhysicalKeycode = Key.W }) ||
                !InputMap.ActionHasEvent("move_up", new InputEventKey { Keycode = Key.Up }))
                throw new Exception("Rebind failed");
            Escape();
            Click("Settings");
            Click("Keybinds");
            Click("NextKeys");
            Click("BindSkill1");
            Press(Key.Key1);
            Keybinds.Load(main.BindingPath);
            if (Keybinds.Label(Command.Skill1) != "1" || Keybinds.Label(Command.Flask1) != "Q" || !Find("Flask1").Text.Contains("Q"))
                throw new Exception("Key swap, persistence or HUD refresh failed");
            Click("BindSkill2");
            Press(Key.F8);
            if (Keybinds.Label(Command.Skill2) != "F8") throw new Exception("Function key failed");
            Click("BindLoot");
            void MiddleClick()
            {
                foreach (bool pressed in new[] { true, false })
                    SendInput(new InputEventMouseButton
                        { ButtonIndex = MouseButton.Middle, Position = new(640,360), Pressed = pressed }, true);
            }
            MiddleClick();
            Escape();
            Click("Resume");
            var current = main.GetNode<Crypt>("Crypt");
            bool wasHidden = current.Filter.Hidden;
            Press(Key.Z);
            if (current.Filter.Hidden != wasHidden) throw new Exception("Old loot binding still active");
            MiddleClick();
            if (current.Filter.Hidden == wasHidden) throw new Exception("Mouse binding inactive");
            MiddleClick();
            Escape();
            Click("Controls");
            Click("Resetbindings");
            if (Keybinds.Label(Command.Skill1) != "Q") throw new Exception("Binding reset");
            System.IO.File.Delete(ProjectSettings.GlobalizePath(main.BindingPath));
            Escape();
            Click("Settings");
            if (!GetTree().Paused || player.CanProcess()) throw new Exception("Settings did not pause combat");
            var frozenTime = current.ArrivalTime;
            for (int frame = 0; frame < 4; frame++)
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (current.ArrivalTime != frozenTime) throw new Exception("Settings did not freeze wave timers");
            Click("CameraZoom");
            Click("ShowHUD");
            if (hud.Visible != TouchControls.Enabled) throw new Exception("Unexpected HUD visibility");
            Click("ShowHUD");
            if (!hud.Visible) throw new Exception("HUD did not return");
            if (player.GetNode<Camera2D>("Camera2D").Zoom.X != 1.25f)
                throw new Exception("Zoom failed");
            Escape();
            if (!GetTree().Paused) throw new Exception("Leaving settings resumed combat");
            Click("Resume");
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (GetTree().Paused || player.Position != new Vector2(80, 96) || !player.CanProcess())
                throw new Exception("Resume failed");
            Escape();
            Click("QuitGame");
            Click("Cancel");
            Escape();
            if (GetTree().Paused) throw new Exception("Escape did not resume");
            Escape();
            player.Build.CollectGold(45);
            var equipped = player.Build.Items[0];
            if (!player.Build.Toggle(equipped) || !player.Build.BuySkill(Skill.Frostbolt) ||
                !player.Build.Skills.Socket(equipped, 0, player.Build.Skills.ActiveGem(Skill.Frostbolt)!))
                throw new Exception("Save setup failed");
            player.Build.RewardKill(0);
            player.Build.Learn(9);
            player.Health.SetCurrent(41);
            current.GetNode<Hollow>("North").TakeHit(4);
            int mobLife = current.GetNode<Hollow>("North").Health.Current;
            current.AddChild(new LootDrop { Position = new(-410,55), DroppedOrb = Orb.Chaos });
            current.SetAutoWaves(false);
            double savedArrival = current.ArrivalTime;
            Click("ExittoMainMenu");
            Click("Confirm");
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!Find("NewCharacter").IsVisibleInTree() || main.HasNode("Crypt"))
                throw new Exception("Return failed");
            if (!Find("Continue").IsVisibleInTree() || !Find("Continue").Text.Contains("Ash"))
                throw new Exception("Missing Continue");
            string original = System.IO.Directory.GetFiles(main.RunDirectory).Single();
            string duplicate = System.IO.Path.Combine(main.RunDirectory, "zz-test.json");
            System.IO.File.WriteAllText(duplicate, System.IO.File.ReadAllText(original).Replace("Ash", "WWWWWWWWWWWWWWWWWW"));
            var nextMain = GD.Load<PackedScene>("res://Scenes/UI/Main.tscn").Instantiate<Main>();
            nextMain.RunDirectory = main.RunDirectory;
            nextMain.BindingPath = main.BindingPath;
            nextMain.VaultPath = main.VaultPath;
            RemoveChild(main);
            main.QueueFree();
            main = nextMain;
            AddChild(main);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var resume = Find("Continue");
            var center = resume.GetGlobalRect().GetCenter();
            if (!resume.Text.Contains("WWWW") || center.X != Find("NewCharacter").GetGlobalRect().GetCenter().X ||
                center * 2 != Find("PreviousRun").GetGlobalRect().GetCenter() + Find("NextRun").GetGlobalRect().GetCenter())
                throw new Exception($"Save selector misaligned {resume.Text} {center} {Find("PreviousRun").GetGlobalRect()} {Find("NextRun").GetGlobalRect()}");
            Click("NextRun");
            if (!resume.Text.Contains("Ash") || resume.GetGlobalRect().GetCenter() != center)
                throw new Exception("Save selector shifted");
            Click("PreviousRun");
            Click("DeleteRun");
            if (!System.IO.File.Exists(duplicate)) throw new Exception("Deleted without confirmation");
            Click("DeleteRun");
            if (System.IO.File.Exists(duplicate) || !resume.Text.Contains("Ash") || resume.TooltipText.Length != 0)
                throw new Exception("Character deletion failed");
            Click("Continue");
            var restored = main.GetNode<Crypt>("Crypt");
            player = restored.GetNode<Player>("Player");
            if (player.Position != new Vector2(80,96) || player.Health.Current != 41 || player.Build.Experience != 30 ||
                player.Build.Gold != 37 || !player.Build.Learned(9) || player.Build.Skills[0] != Skill.Frostbolt ||
                player.Build.Skills.Source(Skill.Frostbolt) != player.Build.Worn(GearSlot.Weapon) ||
                player.Build.Skills.ActiveGem(Skill.Frostbolt)?.Experience != 30 ||
                restored.AutoWaves || restored.ArrivalTime != savedArrival || restored.GetNode<Hollow>("North").Health.Current != mobLife ||
                !restored.GetChildren().OfType<LootDrop>().Any(d => d.DroppedOrb == Orb.Chaos && d.Position == new Vector2(-410,55)))
                throw new Exception("Continue lost run state");
            player.Health.SetCurrent(0);
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click("DeathMainMenu");
            if (GetTree().Paused || main.HasNode("Crypt") || !Find("NewCharacter").IsVisibleInTree())
                throw new Exception("Death dialog did not return to title");
            if (Find("Continue").IsVisibleInTree() || System.IO.Directory.GetFiles(main.RunDirectory).Length != 0)
                throw new Exception("Dead character still available");
            System.IO.Directory.Delete(main.RunDirectory);
            // Let the last run's queued nodes and event handlers leave the tree before shutdown.
            main.QueueFree();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GD.Print("PASS endless waves, bank deposits, defeat and retry, guardians, navigation, quick sell, recycling, crafting, wave caller, trading, smithing, inventory, passives, HUD and menu navigation, name validation, customization, pause, rebinding, settings, drag and drop, saved runs and exit");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
