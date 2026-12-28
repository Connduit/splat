using System;
using System.Collections.Generic;
using Godot;

public enum RunState { Preparing, Active, UpgradeSelection, Victory, Defeat, Completed }

public sealed class SurvivalRun
{
    public DungeonDefinition Definition { get; }
    public Guid Id { get; }
    public int Seed { get; }
    public RunState State { get; private set; } = RunState.Preparing;
    public RunState? Outcome { get; private set; }
    public EncounterDirector Director { get; }
    public ExperienceDrops Drops { get; } = new();
    public RunUpgrades Upgrades { get; private set; }
    public event Action? Leveled;
    public event Action? ExperienceCollected;
    public int Level { get; private set; } = 1;
    public int Experience { get; private set; }
    public int Pending { get; private set; }
    public int FloorsCleared { get; internal set; }
    public int RulersSlain { get; internal set; }
    public int Kills { get; private set; }
    public int ChoiceCount { get; set; } = 3;
    public int BaseXp { get; set; } = 80;
    public int Growth { get; set; } = 32;
    public int Acceleration { get; set; } = 3;
    public int Required => Cost(Level);
    public int Cost(int level)
    {
        long n = level - 1;
        return (int)Math.Clamp(BaseXp + n * Growth + n * n * Acceleration, 1, int.MaxValue);
    }
    public IReadOnlyList<Upgrade> Choices { get; private set; } = Array.Empty<Upgrade>();
    private readonly Combatant _body;
    private readonly CharacterStats _initial;
    private readonly SkillLoadout _slots;
    private readonly SkillDefinition?[] _initialSkills;
    private float _healing;

    public SurvivalRun(int seed, Combatant body, SkillLoadout slots, EnemyDefinition common, DungeonDefinition? definition = null, Guid? runId = null)
    {
        Id = runId ?? Guid.NewGuid();
        Seed = seed;
        Definition = definition ?? DungeonDefinition.Create(common, DungeonType.Survival);
        _body = body;
        _initial = body.BaseStats;
        _slots = slots;
        _initialSkills = new SkillDefinition?[slots.Count];
        for (int i = 0; i < slots.Count; i++) _initialSkills[i] = slots[i]?.Definition;
        if (Definition.ShortSurvival)
        {
            Director = new(seed, common, EncounterDirector.ShortPhases, 300);
            var reward = BossPlan.King.Reward with { Weights = [0, 400, 460, 110, 28, 2] };
            Director.Guardian = Director.Guardian with
            {
                MaxHealth = 900, Damage = 12, Boss = BossPlan.King with { Reward = reward }
            };
        }
        else Director = new(seed, common);
        if (Definition.Type == DungeonType.Survival && Definition.Difficulty != 1)
            Director.Guardian = Director.Guardian with { Damage = (int)(Director.Guardian.Damage * Definition.Difficulty) };
        Upgrades = new(seed, body, slots, Drops);
    }

    public void Start()
    {
        if (State == RunState.Preparing) State = RunState.Active;
    }

    public void Kill(Enemy enemy)
    {
        if (State != RunState.Active) return;
        Kills++;
        if (enemy.Type.Rank==EnemyRank.Guardian) RulersSlain++;
        Director.Killed(enemy.Id);
        Drops.Add(enemy.Position, enemy.Type.Experience);
    }

    public void AfterCombat(Vector2 position, float delta)
    {
        if (State != RunState.Active) return;
        if (_body.Dead || Director.Won)
        {
            Finish(!_body.Dead);
            return;
        }
        _healing += Upgrades.Regen * delta;
        _body.Heal((int)_healing);
        _healing -= (int)_healing;
        int collected = Drops.Collect(position,delta);
        if (collected>0) ExperienceCollected?.Invoke();
        Grant(collected);
    }

    public void Grant(int amount)
    {
        if (State != RunState.Active || amount <= 0) return;
        Experience += amount;
        while (Experience >= Required)
        {
            Experience -= Required;
            Level++;
            Leveled?.Invoke();
            Pending++;
        }
        if (Pending > 0) Offer();
    }

    private void Offer()
    {
        Choices = Pending > 0 ? Upgrades.Draw(ChoiceCount) : Array.Empty<Upgrade>();
        if (Choices.Count == 0) Pending = 0;
        State = Pending > 0 ? RunState.UpgradeSelection : RunState.Active;
    }

    public bool Choose(IReadOnlyList<Upgrade> offer, int index)
    {
        if (State != RunState.UpgradeSelection || !ReferenceEquals(offer, Choices) ||
            index < 0 || index >= Choices.Count || !Upgrades.Apply(Choices[index])) return false;
        Pending--;
        Offer();
        return true;
    }

    public void Finish(bool victory)
    {
        if (State != RunState.Active) return;
        State = victory ? RunState.Victory : RunState.Defeat;
        Outcome = State;
    }

    internal void ResetProgress()
    {
        _body.ClearWard();
        _body.UpdateStats(_initial);
        Drops.Clear();
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i] is { } skill) skill.Rank = 1;
            _slots.Equip(i, _initialSkills[i]);
        }
        Upgrades = new(Seed, _body, _slots, Drops);
        Pending = Experience = 0;
        Level = 1;
    }

    public void Complete() => State = RunState.Completed;
}
