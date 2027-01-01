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
    public EncounterDirector Director { get; private set; }
    private readonly EnemyDefinition _common;
    public int Bell { get; private set; } = 450;
    public int Depth => FloorsCleared+(AtLanding ? 0 : 1);
    public bool AtLanding { get; private set; }
    public bool CanBank => AtLanding && (Definition.Contract?.Endless==true || FloorsCleared%Math.Max(1,Definition.LandingInterval)==0);
    public Contract? CurrentPlan { get; private set; }
    public double PreviousTime { get; private set; }
    public void HitBell(int damage) => Bell=Math.Max(0,Bell-damage);
    public ExperienceDrops Drops { get; } = new();
    public RunUpgrades Upgrades { get; private set; }
    public event Action? Leveled;
    public event Action? ExperienceCollected;
    internal CombatMeter? Meter;
    internal bool Assisted;
    internal readonly Ledger Tally=new();
    internal readonly Dictionary<string,int> Encounters=new();
    internal void Observe(Hit hit,EnemySimulation enemies)
    {
        if (State!=RunState.Active || Assisted || hit.Target==0) return;
        Tally.Add("Damage",hit.Amount);
        Tally.Best("Best hit",hit.Amount);
        if (!enemies.TryGet(hit.Target,out var enemy)) return;
        if (hit.Killed && enemy.Type.Rank==EnemyRank.Elite) Tally.Add("Elites");
        if (hit.Killed && enemy.Type.Rank==EnemyRank.Guardian) Tally.Add("Bosses");
        if (Bestiary.Key(Definition.Region,enemy.Type.Name) is {} key)
            Encounters[key]=Encounters.GetValueOrDefault(key)+(hit.Killed ? 1 : 0);
    }
    public int Level { get; private set; } = 1;
    // Settlement reads this after room cleanup resets the temporary level.
    public long TotalExperience { get; private set; }
    public int Experience { get; private set; }
    public int Pending { get; private set; }
    public int FloorsCleared { get; internal set; }
    internal readonly HashSet<string> GuardiansSlain = new();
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
        common=Definition.Pool[EnemyRank.Common];
        _common=common;
        CurrentPlan=Definition.Contract;
        if (Definition.Type==DungeonType.Delve) Director=NextFloor();
        else if (Definition.Type==DungeonType.Siege)
        {
            Director=new(seed,common,[
                new("First breach",0,38,3,5,1,1,20,0),
                new("Crossfire",55,65,2.8f,7,1.1f,1,30,22),
                new("Last bell",120,85,3,6,1.2f,1.2f,35,28)],180);
            Director.Guardian=Director.Guardian with { MaxHealth=850, Damage=(int)(16*Definition.Difficulty) };
        }
        else if (Definition.ShortSurvival)
        {
            Director = new(seed, common, EncounterDirector.ShortPhases, 300);
            var reward = BossPlan.King.Reward with { Weights = [0, 400, 460, 110, 28, 2] };
            Director.Guardian = Director.Guardian with
            {
                MaxHealth = 900, Damage = 12, Boss = BossPlan.King with { Reward = reward }
            };
        }
        else Director = new(seed, common);
        if (Definition.Type!=DungeonType.Delve) Director.Guardian=Definition.Region.Scale(Factions.Ruler(Director.Guardian,Definition.Region));
        if (Definition.Type == DungeonType.Survival && Definition.Difficulty != 1)
            Director.Guardian = Director.Guardian with { Damage = (int)(Director.Guardian.Damage * Definition.Difficulty) };
        Director.Format=Definition.Type;
        Director.Apply(Definition.Region,Definition.Contract);
        Upgrades = new(seed, body, slots, Drops);
    }

    private EncounterDirector NextFloor()
    {
        int n=Math.Min(FloorsCleared,20);
        float scale=1+n*.1f;
        var director=new EncounterDirector(unchecked(Seed+FloorsCleared*7919),_common,[
            new("Descent",0,36+n*9,2.5f,5+n/3,scale,scale,15+n,n>0 ? 18 : 0),
            new("Gatekeeper",30,50+n*9,3,4+n/3,scale,scale,25+n,22)],50);
        director.Guardian=director.Guardian with { MaxHealth=400+n*100, Damage=(int)((10+n)*Definition.Difficulty),
            Boss=BossPlan.Keeper with { Reward=new(1,1,1,5+n,Math.Min(n+1,8),
                Weights:[0,400,400,140,55+n*3,5+n]) } };
        director.Format=DungeonType.Delve;
        director.Guardian=Definition.Region.Scale(Factions.Ruler(director.Guardian,Definition.Region));
        return director;
    }

    internal void Descend()
    {
        if (!AtLanding || State!=RunState.Active) return;
        PreviousTime+=Director.Elapsed;
        AtLanding=false;
        if (CurrentPlan!=null)
        {
            int seed=unchecked(Seed+FloorsCleared*7919);
            if (FloorsCleared%2==0) CurrentPlan=CurrentPlan.Add(seed) ?? CurrentPlan;
            if (CurrentPlan.Endless)
            {
                int n=Math.Min(FloorsCleared,20);
                Director=new(seed,_common,[
                    new("Abyssal",0,200+n*25,1.4f,10+n/2,1.5f,.95f,30,14),
                    new("Last bell",80,300+n*25,2,8+n/2,1.7f,1,35,12)],120);
                Director.Guardian=Definition.Region.Scale(Factions.Ruler(Director.Guardian with { MaxHealth=1800+90*n },Definition.Region));
                Director.Apply(Definition.Region,CurrentPlan);
                return;
            }
        }
        Director=NextFloor();
        Director.Apply(Definition.Region,CurrentPlan);
    }

    public void Start()
    {
        if (State == RunState.Preparing) State = RunState.Active;
    }

    public void Kill(Enemy enemy)
    {
        if (State != RunState.Active) return;
        Kills++;
        if (enemy.Type.Experience>0 && Upgrades.Gear is { InDungeon:true, Character:{} hero } gear)
            foreach (var id in hero.Skills)
                if (id!=null && gear.Socketed(id)) hero.GrantSkillXp(id,enemy.Type.Experience);
        if (enemy.Type.Rank==EnemyRank.Guardian)
        {
            RulersSlain++;
            if (Bestiary.Key(Definition.Region,enemy.Type.Name) is {} key && Bestiary.Guardians.Contains(key))
                GuardiansSlain.Add(key);
        }
        Director.Killed(enemy.Id);
        if (Definition.Type == DungeonType.Expedition)
            TotalExperience += Math.Max(0, enemy.Type.Experience);
        else Drops.Add(enemy.Position, enemy.Type.Experience);
    }

    public void AfterCombat(Vector2 position, float delta)
    {
        if (State != RunState.Active) return;
        if (!_body.Dead && (Definition.Type==DungeonType.Delve || CurrentPlan?.Endless==true) && Director.Won)
        {
            if (!AtLanding) { AtLanding=true; FloorsCleared++; }
            if (Definition.Type!=DungeonType.Delve)
            {
                CollectExperience(Drops.Collect(position,delta));
                return;
            }
        }
        else if (_body.Dead || Bell<=0 || Director.Won)
        {
            Finish(!_body.Dead && Bell>0);
            return;
        }
        _healing += Upgrades.Regen * delta;
        _body.Heal((int)_healing);
        _healing -= (int)_healing;
        CollectExperience(Drops.Collect(position,delta));
    }

    private void CollectExperience(int collected, bool ending = false)
    {
        if (collected>0) ExperienceCollected?.Invoke();
        Grant(collected, ending);
    }

    public void Grant(int amount) => Grant(amount, ending: false);

    private void Grant(int amount, bool ending)
    {
        if (Definition.Type==DungeonType.Expedition || State != RunState.Active || amount <= 0) return;
        TotalExperience += amount;
        if (Meter!=null) Meter.Experience+=amount;
        Experience += amount;
        while (Experience >= Required)
        {
            Experience -= Required;
            Level++;
            Leveled?.Invoke();
            if (!ending) Pending++;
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
        // Victory pauses the arena immediately. Credit remaining orbs without opening a draft.
        if (victory) CollectExperience(Drops.CollectAll(), ending: true);
        State = victory ? RunState.Victory : RunState.Defeat;
        Outcome = State;
    }

    internal void ResetProgress()
    {
        _body.ClearWard();
        _body.UpdateStats(_initial);
        Drops.Clear();
        _slots.ResetRanks();
        for (int i = 0; i < _slots.Count; i++)
        {
            _slots.Equip(i, _initialSkills[i]);
        }
        Upgrades = new(Seed, _body, _slots, Drops);
        Pending = Experience = 0;
        Level = 1;
    }

    public void Complete() => State = RunState.Completed;
}
