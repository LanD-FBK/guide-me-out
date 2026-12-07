using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Stratified 10-scenario subsample of the 9 maps (ScenarioSet.Subsample10).
/// Per map: 2 Easy + 6 Medium + 2 Hard scenarios, drawn at random (seed 42) from the
/// map's full list in PredefinedScenarios. Mirrors analysis/scenario_subsample10.csv,
/// which the analysis uses to match these episodes to the full runs -- keep both in sync.
/// </summary>
public static class PredefinedScenariosSubsample
{
    // 1-based indices into the full scenario list of each map, in original order
    // (tiers in the comment: E = Easy, M = Medium, H = Hard).
    public static readonly Dictionary<SimulationRules.MapType, int[]> Indices =
        new Dictionary<SimulationRules.MapType, int[]>
    {
        { SimulationRules.MapType.easy_1, new[] { 1, 2, 13, 14, 15, 18, 19, 23, 41, 46 } },  // E E M M M M M H H M
        { SimulationRules.MapType.easy_2, new[] { 1, 2, 16, 22, 24, 34, 35, 40, 47, 49 } },  // E E M M M M M M H H
        { SimulationRules.MapType.easy_3, new[] { 4, 8, 16, 21, 25, 27, 31, 40, 45, 46 } },  // E E M M M M M M H H
        { SimulationRules.MapType.medium_1, new[] { 3, 4, 13, 15, 17, 18, 23, 27, 37, 49 } },  // E E M M M M M M H H
        { SimulationRules.MapType.medium_2, new[] { 6, 12, 17, 19, 32, 35, 38, 40, 43, 46 } },  // E E M M M M M M H H
        { SimulationRules.MapType.medium_3, new[] { 10, 11, 17, 18, 23, 24, 29, 38, 42, 46 } },  // E E M M M M M M H H
        { SimulationRules.MapType.hard_1, new[] { 2, 4, 13, 16, 19, 27, 33, 34, 36, 42 } },  // E E M M M H M M M H
        { SimulationRules.MapType.hard_2, new[] { 3, 6, 19, 21, 23, 26, 28, 32, 44, 46 } },  // E E M M M M M M H H
        { SimulationRules.MapType.hard_3, new[] { 11, 12, 17, 23, 27, 37, 40, 41, 44, 50 } },  // E E M M M M M M H H
    };

    public static SpawnScenario[] GetScenariosForMap(SimulationRules.MapType map)
    {
        if (!Indices.TryGetValue(map, out int[] idx))
            return new SpawnScenario[0];
        var full = PredefinedScenarios.GetScenariosForMap(map);
        return idx.Select(i => full[i - 1]).ToArray();
    }
}
