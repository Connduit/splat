using Godot;
using System;
using System.Collections.Generic;

namespace Expedition;

public partial class Refuge
{
    private double _manaCredit;
    private Label _skills = null!;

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
        string summary = "";
        for (int i = 0; i < SkillBook.Keys.Length; i++)
        {
            if (book[i] is not Skill skill) continue;
            var command = Command.Skill1 + i;
            if (Keybinds.Held(command) && book.TrySpend(skill, _sheet.Mana))
            {
                var offset = _input.AimFrom(_walker);
                var attack = battle.Cast(skill, _walker.Position, offset, _walker.AimDirection);
                _world!.AddChild(new AttackEffect
                {
                    Position = _walker.Position,
                    Offset = attack.End - _walker.Position,
                    Attack = attack.Shape,
                    Tint = new Color(SkillBook.Info(skill).Color),
                    ZIndex = 1
                });
            }
            summary += $"\n[{Keybinds.Label(command)}]  {SkillBook.Info(skill).Name}";
            if (book.Remaining(skill) > 0) summary += $"   {book.Remaining(skill):0.0}s";
        }
        _skills.Text = summary.Length == 0 ? "" : $"Mana  {_sheet.Mana.Current}/{_sheet.Mana.Maximum}" + summary;
    }
}

public sealed partial class Battle
{
    internal (BasicAttack Shape, Vector2 End) Cast(Skill skill, Vector2 start, Vector2 cursor, Vector2 direction)
    {
        var build = _build!;
        var book = build.Skills;
        var shape = skill switch
        {
            Skill.Lance => BasicAttack.Pierce,
            Skill.Frostbolt => BasicAttack.Frostbolt,
            Skill.Rain => BasicAttack.Rain,
            Skill.Cleave => BasicAttack.Cleave,
            Skill.Stab => BasicAttack.Stab,
            _ => BasicAttack.Burst
        };
        var end = skill == Skill.Frost ? start : start + (shape.Line || skill == Skill.Cleave ?
            direction * shape.Range : cursor.LimitLength(shape.Range));
        var origin = shape == BasicAttack.Burst || shape == BasicAttack.Rain ? end : start;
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
            if (skill is Skill.Frost or Skill.Frostbolt || links.HasFlag(Support.Rime)) foe.Chill = 2;
            Damage(foe, power);
        }
        return (shape, end);
    }
}
