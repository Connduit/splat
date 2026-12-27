using Godot;
using System;
using System.Collections.Generic;

public partial class SkillTest : Node
{
    private static void Check(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException(name);
    }

    public override void _Ready()
    {
        try
        {
            Run();
            GD.Print("PASS skill costs, slots, triggers, modifiers, targeting, fields, statuses and healing");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private static void Run()
    {
        var bounds = new CryptBounds(10);
        var enemies = new EnemySimulation(20, bounds);
        var player = new Combatant(0, new CharacterStats(100, 240, 0, 1));
        var combat = new CombatSystem(enemies, bounds, player);
        var skills = new SkillSystem(enemies, combat, player) { Automatic = false };
        var slots = skills.Slots;
        var origin = Vector2.Zero;
        bool Cast(int slot) => skills.TryCast(slot, origin, Vector2.Right);
        Enemy Spawn(float x)
        {
            Check(enemies.TrySpawn(new("test", 0, 500), new(x, 0), origin), "spawn");
            return enemies.Active[^1];
        }
        void Tick(float delta)
        {
            skills.Step(origin, Vector2.Right, 0, delta);
            combat.Step(new(origin, Vector2.Right, false), Weapon.Sword, delta, false);
            skills.Triggers.Flush(delta);
        }
        void Reset()
        {
            skills.Clear();
            enemies.Clear();
            combat.Clear();
            skills.Mana.SetCurrent(100);
        }

        Check(!Cast(4) && !Cast(7) && slots[4]!.Remaining == 0, "missing target or full health");
        Check(!skills.TryCast(0, origin, origin) && skills.Mana.Current == 100, "no aim");
        skills.Mana.SetCurrent(0);
        Check(!Cast(0) && slots[0]!.Remaining == 0, "insufficient mana");
        Tick(2);
        Check(skills.Mana.Current == 20 && Cast(0) && skills.Mana.Current == 4, "regen and cost");
        Check(slots.Equip(2, SkillCatalog.Fireball) && slots[0] == null, "move skill");
        skills.Mana.SetCurrent(100);
        Check(!Cast(2) && !slots.Equip(4, SkillCatalog.Fireball), "cooldown and slot kind");
        slots.Equip(0, SkillCatalog.Fireball);
        Reset();
        var boost = new SkillModifiers(.5f, .25f, .25f, 2, 2, .5f);
        slots[0]!.Modify(boost);
        Check(Cast(0) && combat.Shots.Count == 3 && slots[0]!.Modifiers.ExtraChains == 0, "compatible boost");
        Check(combat.Shots[0].Spec.Blast == 115 && combat.Shots[0].Payload.Amount.Value == 30 &&
            Mathf.IsEqualApprox(slots[0]!.Remaining, .6375f), "area, damage and cooldown");
        Reset();
        slots[0]!.Modify(default);
        var first = Spawn(80);
        var second = Spawn(120);
        Check(Cast(0), "fireball");
        Tick(.2f);
        Check(first.Body.Health == 480 && second.Body.Health == 480 && skills.Statuses.Count == 2, "impact");
        Tick(3);
        Check(first.Body.Health == 468 && skills.Statuses.Count == 0, "three burn ticks");
        Reset();
        var ids = new List<long>();
        combat.HitResolved += (hit, _) => ids.Add(hit.Target);
        for (int i = 1; i <= 8; i++) Spawn(i * 40);
        slots[4]!.Modify(boost);
        Check(Cast(4) && ids.Count == 7 && new HashSet<long>(ids).Count == 7 &&
            ids[0] == enemies.Active[0].Id, "nearest chain with distinct targets");
        Reset();
        first = Spawn(88);
        Check(Cast(5), "orbit");
        Tick(.01f);
        Check(first.Body.Health == 488, "orbit contact gate");
        Tick(.51f);
        Check(first.Body.Health == 476, "second blade after gate");
        Tick(4);
        Check(skills.Fields.Count == 0, "orbit expires");
        Reset();
        first = Spawn(80);
        Check(Cast(1) && first.Body.Health == 491, "whirlwind starts");
        for (int i = 0; i < 90; i++) Tick(1f / 60);
        Check(first.Body.Health == 446 && skills.Fields.Count == 0, "six pulses");
        Check(Cast(6) && Mathf.IsEqualApprox(first.Body.SpeedFactor, .6f), "chill");
        Tick(2);
        Check(first.Body.SpeedFactor == 1, "chill ends");
        var poison = new StatusPayload(StatusDefinition.Poison, player.Attack(DamageType.Poison, 2), 4);
        for (int i = 0; i < 6; i++) skills.Statuses.Apply(first.Id, poison);
        int before = first.Body.Health;
        Tick(1);
        Check(first.Body.Health == before - 10, "poison cap");
        skills.Statuses.Apply(first.Id, poison);
        Tick(3);
        Check(skills.Statuses.Count == 1, "refresh");
        Tick(1);
        Check(skills.Statuses.Count == 0, "expire");
        Reset();
        player.Receive(new(10, DamageType.Fire, 50, 0, 1), 1);
        skills.Automatic = true;
        Tick(.2f);
        Check(player.Health == 72, "automatic heal");
        player.Receive(new(10, DamageType.Fire, 100, 0, 1), 1);
        Tick(5);
        Check(player.Dead && !Cast(1), "no revival or casts after defeat");

        var triggers = new SkillTriggers();
        int count = 0;
        foreach (var kind in Enum.GetValues<TriggerKind>())
            triggers.On(kind, message =>
            {
                count++;
                triggers.Publish(message);
                triggers.Publish(message with { Kind = (TriggerKind)((int)message.Kind + 1) });
            });
        triggers.Publish(new(TriggerKind.Activated, 0, 1));
        triggers.Flush(.01f);
        Check(count == 4, "bounded recursion");
        triggers.Publish(new(TriggerKind.Activated, 0, 1));
        triggers.Flush(.01f);
        Check(count == 4, "activation frequency");
    }
}
