using Godot;
using System.Linq;

// Standalone Survival scene only. This roster never touches ProfileStore.
public partial class SurvivalMode
{
    private bool _showcase;
    private static Loadout ShowcaseGear()
    {
        var sample=new Profile("Aster",calling:Calling.Find("mage"));
        var pack=sample.Pack;
        sample.Grant(1200);
        void Add(string id,GearSlot? slot=null)
        {
            int index=pack.Free;
            pack.Add(ItemGenerator.Fixed(ItemCatalog.Items.Single(d=>d.Id==id)));
            if (slot!=null) pack.Equip(index,slot.Value);
        }
        Add("medium",GearSlot.Chest);
        Add("boots",GearSlot.Boots);
        Add("gloves",GearSlot.Gloves);
        Add("belt",GearSlot.Belt);
        Add("sword");
        Add("shield");
        Add("ring");
        Add("light");
        Add("heavy");
        var drops=new ItemGenerator(83);
        foreach (var tier in new[]{Quality.Uncommon,Quality.Rare,Quality.Epic})
            pack.Add(drops.Generate(12,quality:tier)!);
        sample.Hero.Style=new Appearance { Dye=2,Trim=1,Jewel=1 };
        sample.Hero.Assign(5,"lightning");
        return pack;
    }

    private void WelcomeParty()
    {
        var common=Run.Definition.Pool[EnemyRank.Common];
        Vector2[] spots=[new(-144,-48),new(-96,96),new(144,48),new(96,-96),new(0,-144)];
        int[] roles=[2,3,4,5,8];
        for (int i=0;i<spots.Length;i++)
            _arena.Simulation.TrySpawn(Factions.Unit(common,roles[i]),Actor.Position+spots[i],Actor.Position);
    }
}
