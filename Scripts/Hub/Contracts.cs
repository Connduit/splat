using Godot;
using System.Collections.Generic;
using System;
using System.Linq;

public partial class GameShell
{
    private int _tier = 1, _modIndex, _targetIndex;
    private Contract? _contractPreview;

    private void ConfigureGate()
    {
        var hero = Account.Hero;
        var journey = hero.Journey;
        var type = _route.Type;
        var stored = journey.Plan;
        _tier = stored?.Region == _region.Id && stored.Format == type ? stored.Tier : journey.Open(type);
        _contractPreview = null;
        _message = "";
        _page = Service.Contracts;
        Render();
    }

    private void Contracts()
    {
        Ui.Window(_panel, 1050, 720, .88f, left: true);
        _back = () => { _page = Service.Gate; Render(); };
        var hero = Account.Hero;
        var journey = hero.Journey;
        var type = _route.Type;
        var open = journey.Open(type);
        Text(30, 18, $"Endgame    /    {_region.Name}    /    {_route.Name}", 25, Ui.Brass);
        Button(850, 15, 170, "Routes", _back);
        if (!Endgame.Eligible(hero, Account.World, _region))
        {
            Text(36, 114, "Unlock regional challenges", 24, Ui.Brass);
            Text(36, 188, $"Reach level {Endgame.EntryLevel}    •    Current level {hero.Level}");
            Text(36, 246, $"Return successfully from {_region.Name}    •    " + (Account.World.Victories.Any(k => k.StartsWith(_region.Id + "/")) ? "Done" : "Pending"));
            Text(36, 304, $"Defeat any regional ruler    •    {Account.World.Bosses.GetValueOrDefault(_region.Id)} kills");
            Wrap(36, 397, 800, "Each format starts at Veteran 1. Clear your highest tier to advance toward Nightmare 6, Infernal 11 and Cataclysm 16.", Ui.Jade);
            return;
        }
        var paid = journey.Plan;
        var saved = paid?.Region == _region.Id && paid.Format == type && paid.Tier == _tier;
        int seed = HashCodeFor(hero.Id, type, _tier, journey.Sequence);
        var plan = saved ? paid! : _contractPreview ??= new Contract(_region.Id, type, _tier, seed).Roll(seed);
        void Tier(int change) { _tier += change; _contractPreview = null; _modIndex = 0; Render(); }
        Button(30, 79, 60, "‹", () => Tier(-1), _tier > 1);
        Text(108, 85, plan.Label, 20, Ui.Brass);
        Button(305, 79, 60, "›", () => Tier(1), _tier < open);
        Text(390, 86, $"Cleared T{journey.Completed.GetValueOrDefault(type)}   /   Open T{open}    •    {Account.Pack.Gold} gold    {Account.Pack.Iron} iron");
        Ui.Surface(_panel, 26, 143, 610, 353);
        Ui.Surface(_panel, 650, 143, 374, 353);
        Text(44, 157, $"Modifiers    •    Risk {plan.Risk}/{Endgame.Band(_tier).Budget}    •    Drop chance +{plan.Bonus}% relative", 16, Ui.Brass);
        _modIndex = Math.Clamp(_modIndex, 0, Math.Max(0, plan.Mods.Length - 1));
        for (int i = 0; i < plan.Mods.Length; i++)
        {
            int slot = i;
            var mod = plan.Active.Single(m => m.Id == plan.Mods[slot]);
            Button(42, 199 + slot * 56, 174, mod.Name, () => { _modIndex = slot; Render(); }, selected: slot == _modIndex);
            Wrap(229, 197 + slot * 56, 390, $"{mod.Description}\nRisk {mod.Risk}    •    +{mod.Reward}% drops", Ui.Paper, 15);
        }
        void Edit(Contract? next, int gold, int iron)
        {
            if (next == null || !next.Compatible() || next.Risk == 0) return;
            if (paid != null && !saved) { Confirm("Replace prepared route?", "This discards your previous paid configuration.", Apply); return; }
            Apply();
            void Apply()
            {
                bool ok = Account.Pack.Fund(gold, iron, () =>
                {
                    journey.Plan = next;
                    if (Save()) return true;
                    journey.Plan = paid;
                    return false;
                });
                _message = ok ? "Prepared for one entry." : "Could not pay or save. No change.";
                Render();
            }
        }
        int roll = Random.Shared.Next();
        var add = plan.Add(roll);
        var less = plan with { Mods = plan.Mods.Where((_, i) => i != _modIndex).ToArray() };
        var replacements=DungeonMod.Pool.Where(m=>!plan.Has(m.Id))
            .Select(m=>(Mod:m,Plan:less with { Mods=[..less.Mods,m.Id] }))
            .Where(pair=>pair.Plan.Risk>0 && pair.Plan.Compatible()).ToArray();
        Text(667, 156, "Prepare one entry    /    Gold + iron", 16, Ui.Brass);
        Button(667, 200, 158, "Reroll   12 + 2", () => Edit(plan.Roll(roll), 12, 2));
        Button(841, 200, 164, "Add   18 + 3", () => Edit(add, 18, 3), add != null);
        Button(667, 253, 158, "Remove   20 + 3", () => Edit(less, 20, 3), less.Risk > 0);
        var swap=new OptionButton { Position=new(841,253),Size=new(164,42),FitToLongestItem=false,ClipText=true,
            Disabled=replacements.Length==0,TooltipText="Select a modifier on the left, then choose its replacement." };
        Art.Dress(swap);
        swap.AddItem("Replace 15 + 2");
        foreach(var pair in replacements) swap.AddItem($"{pair.Mod.Name} • Risk {pair.Mod.Risk}");
        swap.ItemSelected+=index=>{
            if (index<=0) return;
            var chosen=replacements[(int)index-1];
            swap.Selected=0;
            Confirm("Replace "+plan.Mods[_modIndex]+"?", $"{chosen.Mod.Name} • {chosen.Mod.Description}\nRisk {chosen.Plan.Risk} • +{chosen.Plan.Bonus}% drops\n15 gold and 2 iron",()=>Edit(chosen.Plan,15,2));
        };
        _panel.AddChild(swap);
        var target = LootFocus.All[_targetIndex];
        var focus=new OptionButton { Position=new(667,316),Size=new(338,41),FitToLongestItem=false,ClipText=true };
        Art.Dress(focus);
        foreach (var option in LootFocus.All) focus.AddItem($"{option.Kind}   /   {option.Name}");
        focus.Selected=_targetIndex;
        focus.ItemSelected+=i=>{ _targetIndex=(int)i; Callable.From(Render).CallDeferred(); };
        _panel.AddChild(focus);
        Button(667, 373, 338, "Attune ruler drop   30 + 5", () => Edit(plan with { Target = target.Id }, 30, 5), plan.Target != target.Id);
        Wrap(668, 427, 338, plan.Target == null ? $"Regional focus   •   {_region.Focus}" :
            $"{20 + _tier}% ruler chance   •   " + LootFocus.All.Single(i => i.Id == plan.Target).Name, Ui.Jade);
        Wrap(32, 511, 965, $"Gear level +{plan.LevelBonus}   •   {_route.Aim}   {_route.Exit}", Ui.Jade);
        Wrap(32, 560, 965, "Advance by " + (type == DungeonType.Expedition ? "extracting or finishing." : type == DungeonType.Delve ? "banking at a checkpoint." : "completing all objectives.") +
            " Death loses unsecured finds. Paid changes are spent on entry.", Ui.Muted);
        if (type == DungeonType.Hunt)
        {
            var boss = Pinnacle.For(_region.Id);
            Text(32, 607, $"T5+   •   {boss.Name}   /   Destroy both {boss.Beacon}s   •   Chance for {Inscription.All.Single(i => i.Id == boss.Prize).Name}" +
                (journey.Trials.Contains(boss.Id) ? "   ✓" : ""), 15, Ui.Brass);
        }
        if (type == DungeonType.Survival && _tier == Endgame.Last)
            Button(32, 594, 490, "Abyssal   /   10 min then bank every 2 min", () => Enter(type, challenge: plan with { Endless = true }));
        Button(712, 643, 310, "Enter " + plan.Label, () => Enter(type, challenge: plan));
        string ruler=plan.Ruler(_region);
        int seals=journey.Seals.GetValueOrDefault(ruler);
        var pieces=Inscription.All.Where(i=>i.Boss==ruler).ToArray();
        if (plan.SingleCourt && seals==Journey.SealCost && plan.Target==null)
        {
            for (int i=0;i<pieces.Length;i++)
            {
                var piece=pieces[i];
                var claim=Button(32+i*327,643,318,$"4 seals • {piece.Name}",()=>
                    Confirm("Spend four seals and enter?", $"Guarantee {piece.Name} from {ruler}. Pick it up and extract. Seals are spent even on death.",
                        ()=>Enter(type,challenge:plan,exclusive:piece.Id)));
                claim.TooltipText="Enter with a guaranteed ruler drop. Normal entry preserves your seals.";
            }
            if (_message!="") Text(32,693,Short(_message),13,Ui.Brass);
        }
        else Wrap(32,645,660,_message!="" ? _message :
            $"{ruler}   •   {seals}/{Journey.SealCost} seals   •   +1 on ruler clear, +1 risk 8+, +1 trial\nSpend in room routes without targeting. Mastery {Account.World.Mastered(_region)}/12 • ◆ risk 8+ return.",Ui.Brass,14);
    }

    private static int HashCodeFor(Guid id, DungeonType type, int tier, int sequence) =>
        unchecked(BitConverter.ToInt32(id.ToByteArray()) + 7919 * sequence + 397 * tier + 31 * (int)type);
}
