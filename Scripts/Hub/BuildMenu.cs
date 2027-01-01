using System.Collections.Generic;
using Godot;
using System;
using System.IO;
using System.Linq;

public partial class GameShell
{
    private int _buildSlot;

    private void BuildMenu(Hero hero)
    {
        AtlasTabs(hero);
        var builds = hero.Builds;
        _buildSlot = Math.Clamp(_buildSlot, 0, Math.Max(0, builds.Count - 1));
        var selected = builds.ElementAtOrDefault(_buildSlot);
        Text(39, 94, $"Saved builds    •    {builds.Count}/{Account.World.BuildLimit}", 23, Ui.Brass);
        for (int i = 0; i < builds.Count; i++)
        {
            int slot = i;
            Button(40, 151 + i * 54, 310, builds[i].Name, () => { _buildSlot = slot; Render(); }, selected: i == _buildSlot);
        }
        var name = new LineEdit { Position = new(40, 446), Size = new(310, 44), MaxLength = 24, PlaceholderText = "Build name", Text = selected?.Name ?? "" };
        _panel.AddChild(name);
        void Store(bool replace, bool rename = false)
        {
            string label = name.Text.Trim();
            if (label.Length == 0 || builds.Any(b => (!replace || b != selected) && b.Name.Equals(label, StringComparison.OrdinalIgnoreCase)))
            {
                _message = "Choose a unique name.";
                Render();
                return;
            }
            var snapshot = rename ? selected! with { Name = label } : SavedBuild.Capture(label, Account);
            if (replace) builds[_buildSlot] = snapshot;
            else { _buildSlot = builds.Count; builds.Add(snapshot); }
            Change(true);
        }
        Button(40, 510, 310, "Save Current As New", () => Store(false), builds.Count < Account.World.BuildLimit);
        Button(40, 565, 310, "Rename Selected", () => Store(true, true), selected != null);
        Ui.Surface(_panel, 380, 88, 855, 539);
        if (selected != null)
        {
            Text(402, 108, $"{selected.Name}   /   {selected.Primary ?? hero.Class.Name}   {selected.Secondary}", 22, Ui.Brass);
            Wrap(402, 161, 804, "Skills    " + string.Join("  ·  ", selected.Skills.Select(s => s ?? "—")));
            Wrap(402, 230, 804, "Equipment    " + string.Join("   ", selected.Equipment.Select(p =>
                $"{p.Key}  {Account.Pack.Items().Concat(Account.Stash.Items()).FirstOrDefault(i => i.Id == p.Value)?.Name ?? "MISSING"}")), Ui.Jade);
            Wrap(402, 335, 804, $"Talent ranks   {selected.Talents.Values.Sum()}     Mastery   {selected.Mastery.Values.Sum()}     Supports   " + string.Join(", ", selected.Supports.Select(p => $"{p.Key} / {string.Join(", ",p.Value)}")));
            var linked=hero.Outfits.Find(o=>o.Id==selected.OutfitId);
            Button(402,492,490,"Linked outfit    /    "+(linked?.Name ?? "Keep current"),()=>{
                int index=linked==null ? 0 : hero.Outfits.IndexOf(linked)+1;
                builds[_buildSlot]=selected with { OutfitId=hero.Outfits.ElementAtOrDefault(index)?.Id };
                Change(true);
            },hero.Outfits.Count>0 || selected.OutfitId!=null);
            try
            {
                var next = selected.Preview(Account, out int fee);
                int removed = hero.Ranks.Sum(p => Math.Max(0, p.Value - selected.Talents.GetValueOrDefault(p.Key)));
                Text(402, 435, $"Returns {removed} talent ranks   •   Total refund fee {fee} gold", 17, Ui.Brass);
                Button(402, 548, 246, "Activate", () => Confirm("Activate " + selected.Name + "?",
                    $"Spend {fee} gold and replace equipment, skills, supports, talents and mastery. Displaced gear moves to the pack or stash.", () =>
                    {
                        if (!_store.Save(next)) { _message = _store.Error; Render(); return; }
                        Account = next;
                        _unsaved = false;
                        Return();
                    }));
            }
            catch (InvalidDataException error) { Wrap(402, 430, 790, error.Message, Ui.Brass); }
            Button(670, 548, 245, "Replace", () => Confirm("Replace saved build?", "Save your current configuration over " + selected.Name + ".", () =>
            {
                builds[_buildSlot] = SavedBuild.Capture(selected.Name, Account) with { OutfitId=selected.OutfitId };
                Change(true);
            }));
            Button(936, 548, 250, "Delete", () => Confirm("Delete build?", selected.Name + " will be removed. Equipment is kept.", () =>
            {
                builds.RemoveAt(_buildSlot);
                Change(true);
            }));
        }
        else Wrap(402, 134, 760, "Enter a name to save your equipped items, skills, supports, talents and mastery. Equipment is referenced by ID and must remain in this pack or the shared stash.");
        Wrap(40, 650, 950, Short(_message), Ui.Brass);
    }
}
