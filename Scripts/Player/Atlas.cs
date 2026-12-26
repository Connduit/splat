using System;
using System.Linq;

[Flags]
public enum Atlas
{
    None = 0,
    Toll = 1, Mint = 2, Tribute = 4, Ransom = 8, Crown = 16,
    Cache = 32, Relics = 64, Forge = 128, Vault = 256, Crucible = 512,
    Swarm = 1024, Flood = 2048, Vanguard = 4096, Siege = 8192, Covenant = 16384,
    Lore = 32768, Study = 65536, Hunt = 131072, Oath = 262144, Regicide = 524288
}

public record AtlasNode(Atlas Id, Atlas Parent, string Name, string Effect, string Detail = "");

public static class AtlasTree
{
    public const int Limit = 10;
    public static readonly AtlasNode[] Nodes =
    [
        new(Atlas.Toll, 0, "Crypt Toll", "+2 gold per drop"),
        new(Atlas.Mint, Atlas.Toll, "Old Mint", "+15% gold chance"),
        new(Atlas.Tribute, Atlas.Toll, "Tribute", "+5% orb chance"),
        new(Atlas.Ransom, Atlas.Mint, "King’s Ransom", "Double gold", "Monsters have 25% more life."),
        new(Atlas.Crown, Atlas.Tribute, "Broken Crown", "+15% orb chance", "Gold drops are halved."),
        new(Atlas.Cache, 0, "Hidden Cache", "+5% gear chance"),
        new(Atlas.Relics, Atlas.Cache, "Lost Relics", "+5% rare chance"),
        new(Atlas.Forge, Atlas.Cache, "Deep Forge", "+8% gear chance"),
        new(Atlas.Vault, Atlas.Relics, "Sealed Vault", "+20% rare chance", "Gear drop chance falls by 10 percentage points."),
        new(Atlas.Crucible, Atlas.Forge, "Crucible", "+20% gear chance", "Monsters deal 2 additional damage."),
        new(Atlas.Swarm, 0, "Open Gates", "+2 reinforcements"),
        new(Atlas.Flood, Atlas.Swarm, "Undertow", "+4 reinforcements"),
        new(Atlas.Vanguard, Atlas.Swarm, "Vanguard", "2 elite arrivals", "The first two reinforcements become elites."),
        new(Atlas.Siege, Atlas.Flood, "Siege", "+8 reinforcements", "Monsters deal 1 additional damage."),
        new(Atlas.Covenant, Atlas.Vanguard, "Blood Covenant", "Rare arrivals", "The first two reinforcements become rare instead of elite."),
        new(Atlas.Lore, 0, "Dusty Archives", "+10% XP"),
        new(Atlas.Study, Atlas.Lore, "Forbidden Texts", "+15% XP"),
        new(Atlas.Hunt, Atlas.Lore, "Trophy Hunter", "+20% elite XP", "Applies to elites and rares, including guardians."),
        new(Atlas.Oath, Atlas.Study, "Scholar’s Oath", "+40% XP", "Monsters have 35% more life."),
        new(Atlas.Regicide, Atlas.Hunt, "Regicide", "Guardian bounty", "Guardians have 50% more life and always drop rare gear and an orb.")
    ];

    public static bool Has(this Atlas tree, Atlas flag) => (tree & flag) == flag;
    public static int Bonus(this Atlas tree, Atlas flag, int amount) => tree.Has(flag) ? amount : 0;
    public static int Arrivals(this Atlas tree) => tree.Bonus(Atlas.Swarm, 2) + tree.Bonus(Atlas.Flood, 4) + tree.Bonus(Atlas.Siege, 8);
    public static MonsterRank ArrivalRank(this Atlas tree, int index) => index >= 2 ? MonsterRank.Common :
        tree.Has(Atlas.Covenant) ? MonsterRank.Rare : tree.Has(Atlas.Vanguard) ? MonsterRank.Elite : MonsterRank.Common;
}

public sealed partial class CharacterBuild
{
    public Atlas PlannedAtlas { get; private set; }
    public Atlas ActiveAtlas { get; private set; }
    internal int AtlasEarned { get; private set; }
    public int AtlasPoints => AtlasEarned - System.Numerics.BitOperations.PopCount((uint)PlannedAtlas);
    internal void BeginWave() => ActiveAtlas = PlannedAtlas;

    public string AtlasLock(AtlasNode node)
    {
        if (PlannedAtlas.Has(node.Id))
        {
            if (AtlasTree.Nodes.Any(n => n.Parent == node.Id && PlannedAtlas.Has(n.Id))) return "Refund connected children first";
            return Funds < 1 ? "Need 1 gold to refund" : "";
        }
        if (!PlannedAtlas.Has(node.Parent)) return "Requires " + AtlasTree.Nodes.First(n => n.Id == node.Parent).Name;
        return AtlasPoints > 0 ? "" : "No available Atlas points";
    }

    public void ToggleAtlas(Atlas id)
    {
        var node = AtlasTree.Nodes.FirstOrDefault(n => n.Id == id);
        if (node == null || AtlasLock(node) != "") return;
        if (PlannedAtlas.Has(id) && !SpendGold(1)) return;
        PlannedAtlas ^= id;
    }
}
