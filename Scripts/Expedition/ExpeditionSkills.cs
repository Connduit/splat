using Godot;
using System;
using System.Collections.Generic;

namespace Expedition;

public partial class Refuge
{
    private double _manaCredit;

    private void TickSkills(Battle battle, double delta)
    {
        var book = Build.Skills;
        book.Tick(delta);
        Build.TickTrinkets(delta);
        _manaCredit += delta * (5 + Build.Effects[Trait.ManaRegen]);
        if (_manaCredit >= 1)
        {
            _sheet.Mana.SetCurrent(_sheet.Mana.Current + (int)_manaCredit);
            _manaCredit %= 1;
        }
        for (int i = 0; i < SkillBook.Keys.Length; i++)
        {
            bool touched = _mobile?.ConsumeSkill(i) == true;
            if (book[_skillOffset + i] is not Skill skill) continue;
            var command = Command.Skill1 + i;
            if ((touched || Keybinds.Held(command)) && book.TrySpend(skill, _sheet.Mana))
            {
                var offset = touched ? TouchAim(battle, i) : _input.AimFrom(_walker);
                Cast(skill, offset, touched ? offset.Normalized() : _walker.AimDirection);
            }
        }
        for (int i = 0; i < SkillBook.SlotCount; i++)
        {
            if (book[i] is Skill skill && battle.TryAutoCast(skill, _walker.Position, _sheet.Mana, out var offset))
                Cast(skill, offset, offset.IsZeroApprox() ? _walker.AimDirection : offset.Normalized());
        }

        void Cast(Skill skill, Vector2 offset, Vector2 direction)
        {
            var attack = battle.Cast(skill, _walker.Position, offset, direction);
            _world!.AddChild(new AttackEffect
            {
                Position = _walker.Position,
                Offset = attack.End - _walker.Position,
                Attack = attack.Shape,
                Tint = new Color(SkillBook.Info(skill).Color),
                ZIndex = 1
            });
        }
    }
}

public sealed partial class Battle
{
    private static BasicAttack Shape(Skill skill) => skill switch
    {
        Skill.Lance => BasicAttack.Pierce,
        Skill.Frostbolt => BasicAttack.Frostbolt,
        Skill.Rain => BasicAttack.Rain,
        Skill.Cleave => BasicAttack.Cleave,
        Skill.Stab => BasicAttack.Stab,
        _ => BasicAttack.Burst
    };

    private int _linkRevision = -1;
    private readonly HashSet<Skill> _automated = [];

    internal bool TryAutoCast(Skill skill, Vector2 start, ResourcePool mana, out Vector2 offset)
    {
        offset = Vector2.Zero;
        var book = _build!.Skills;
        if (_linkRevision != book.Revision)
        {
            _automated.Clear();
            foreach (var active in SkillBook.SortedSkills)
                if (book.Linked(active).HasFlag(Support.AutoCast)) _automated.Add(active);
            _linkRevision = book.Revision;
        }
        if (!_automated.Contains(skill) || book.Remaining(skill) > 0) return false;
        var shape = Shape(skill);
        float range = skill == Skill.Frost ? shape.Radius : shape.Range;
        return FindTarget(start, range, out offset) && book.TrySpend(skill, mana);
    }

    internal bool FindTarget(Vector2 start, float range, out Vector2 offset)
    {
        offset = Vector2.Zero;
        float best = range * range;
        bool found = false;
        foreach (var foe in Enemies)
        {
            float distance = start.DistanceSquaredTo(foe.Point);
            if (distance > best || !Map.Visible(start, foe.Point)) continue;
            best = distance;
            offset = foe.Point - start;
            found = true;
        }
        return found;
    }

    internal (BasicAttack Shape, Vector2 End) Cast(Skill skill, Vector2 start, Vector2 cursor, Vector2 direction)
    {
        var build = _build!;
        var book = build.Skills;
        var shape = Shape(skill);
        int special = build.Specialty(skill);
        if (skill == Skill.Inferno && special > 0)
            shape = shape with { Radius = shape.Radius + 10 * special };
        var end = skill == Skill.Frost ? start : start + (shape.Line || skill == Skill.Cleave ?
            direction * shape.Range : cursor.LimitLength(shape.Range));
        var origin = skill is Skill.Frost or Skill.Inferno or Skill.Rain ? end : start;
        if (!Map.Visible(start, origin)) return (shape, end);
        var links = book.Linked(skill);
        int power = book.Power(skill, build.Stats, build.DamageFor(skill));
        var targets = new List<Foe>();
        foreach (var foe in Enemies)
        {
            if (skill == Skill.Cleave && Mathf.Abs(direction.AngleTo(foe.Point - start)) > BasicAttack.HalfArc) continue;
            bool hit = shape.ContainsPoint(origin, end, foe.Point);
            if (!hit && shape.Line && links.HasFlag(Support.GreaterMultipleProjectiles))
                for (int n = -2; n <= 2; n++)
                    hit |= shape.ContainsPoint(start, start + direction.Rotated(n * .18f) * shape.Range, foe.Point);
            if (hit && Map.Visible(origin, foe.Point)) targets.Add(foe);
        }
        if (skill == Skill.Stab && targets.Count > 1)
        {
            targets.Sort((a, b) => a.Point.DistanceSquaredTo(start).CompareTo(b.Point.DistanceSquaredTo(start)));
            targets.RemoveRange(1, targets.Count - 1);
        }
        int extra = (links.HasFlag(Support.Chain) ? 1 : 0) + (links.HasFlag(Support.Fork) ? 2 : 0);
        if (skill == Skill.Lance) extra += special;
        for (int i = 0; i < extra && targets.Count > 0; i++)
        {
            var from = targets[^1].Point;
            Foe? next = null;
            float best = 220 * 220;
            foreach (var foe in Enemies)
            {
                float d = from.DistanceSquaredTo(foe.Point);
                if (d < best && !targets.Contains(foe) && Map.Visible(from, foe.Point)) { best = d; next = foe; }
            }
            if (next == null) break;
            targets.Add(next);
        }
        foreach (var foe in targets)
        {
            int bonus = skill switch
            {
                Skill.Frostbolt when foe.Chill > 0 => 12 * special,
                Skill.Rain when foe.Kind == Kind.Warden => 15 * special,
                Skill.Stab when foe.HP * 2 < foe.Maximum => 20 * special,
                _ => 0
            };
            if (skill is Skill.Frost or Skill.Frostbolt || links.HasFlag(Support.Rime))
                foe.Chill = Mathf.Max(foe.Chill, 2 + (skill == Skill.Frost ? .5f * special : 0));
            Damage(foe, power * (100 + bonus) / 100);
        }
        if (skill == Skill.Cleave && special > 0 && targets.Count > 0)
            Life.SetCurrent(Life.Current + special);
        return (shape, end);
    }
}
