using System.Collections.Generic;
using System.Linq;

namespace TrebucketSiege.Core.Campaign;

/// <summary>The five fortresses, from the easiest to the hardest.</summary>
public enum FortressId
{
    /// <summary>Wood and a couple of archers.</summary>
    Palisade,

    /// <summary>Adds knights.</summary>
    RiverFort,

    /// <summary>Adds stone walls and high ground.</summary>
    HillCastle,

    /// <summary>Adds wind and a rival trebuchet.</summary>
    WindyPass,

    /// <summary>Everything at once, behind a double wall.</summary>
    RoyalCitadel,
}

/// <summary>A battle as data: where it happens and its rules.</summary>
/// <param name="Fortress">Which fortress.</param>
/// <param name="Number">1 for the first battle at the fortress, 2 for the second.</param>
/// <param name="Terrain">The ground.</param>
/// <param name="Rules">Rules in the campaign.</param>
/// <param name="Map">The walls and the garrison (see <see cref="FortressLayout"/>).</param>
public sealed record BattleDefinition(
    FortressId Fortress,
    int Number,
    Terrain Terrain,
    BattleRules Rules,
    IReadOnlyList<string> Map)
{
    /// <summary>Identifier used in the translation keys, such as "Palisade.1".</summary>
    public string Id => $"{Fortress}.{Number}";
}

/// <summary>Every battle of the campaign, in order.</summary>
public static class BattleCatalog
{
    /// <summary>The ten battles.</summary>
    public static IReadOnlyList<BattleDefinition> All { get; } = new[]
    {
        // One machine, one archer and nothing that moves: the player only learns to aim.
        new BattleDefinition(FortressId.Palisade, 1, Terrain.Flat, new BattleRules { LeaderArmor = 2, LeaderDodgeSeconds = 0f, DeadlineSeconds = 300f, AimGuideSeconds = 1.3f, ArcherReloadSeconds = 6f }, new[]
        {
            "........WWW",
            ".a......WWW",
            ".ww.....WWW",
            ".ww.....WWW",
            ".ww.....WWW",
        }),
        new BattleDefinition(FortressId.Palisade, 2, Terrain.Flat, new BattleRules { LeaderArmor = 2, LeaderDodgeSeconds = 0f, Machines = 2, DeadlineSeconds = 270f, AimGuideSeconds = 1.1f, ArcherReloadSeconds = 5f }, new[]
        {
            "........WWWW...",
            "..a.....WWWW.a.",
            ".www....WWWWwww",
            ".www....WWWWw.w",
            ".w.w.wwwWWWWw.w",
            ".w.w.w.wWWWWw.w",
        }),
        new BattleDefinition(FortressId.RiverFort, 1, Terrain.Flat, new BattleRules { Machines = 2, Knights = 4, KnightIntervalSeconds = 20f }, new[]
        {
            ".........WWWW....",
            ".a..a....WWWW..a.",
            ".wwwww...WWWW.www",
            ".sw.sw...WWWWww.w",
            ".ss.ss...SSSSw..w",
            ".ss.ss...SSSSw..w",
        }),
        new BattleDefinition(FortressId.RiverFort, 2, Terrain.Flat, new BattleRules { Machines = 2, Knights = 6, KnightIntervalSeconds = 16f }, new[]
        {
            "..........WWWW.....",
            "...a......WWWW.....",
            "..ww......WWWW...a.",
            "..ss..a...SWWSwwwww",
            ".sssswww..SSSSs...s",
            ".ss.ss.w..SSSSs...s",
            ".ss.ss.w..SSSSs...s",
        }),
        new BattleDefinition(FortressId.HillCastle, 1, Terrain.Hill(110f), new BattleRules { Machines = 2, Knights = 5, KnightIntervalSeconds = 18f }, new[]
        {
            "..........SSSS....",
            "..........SSSS..a.",
            "..a..a....SSSS.sss",
            ".sssssss..SSSS.s.s",
            ".ss...ss..SSSSss.s",
            ".ss...ss..SSSSs..s",
        }),
        new BattleDefinition(FortressId.HillCastle, 2, Terrain.Hill(170f), new BattleRules { Machines = 2, Knights = 7, KnightIntervalSeconds = 15f, ArcherReloadSeconds = 4f }, new[]
        {
            "...........SSSS....",
            "...a.......SSSS....",
            "..sss..a...SSSS..a.",
            "..sss.sss..SSSS.sss",
            ".ssssssss..SSSSss.s",
            ".ss.ss.ss..SSSSs..s",
            ".ss.ss.ss..SSSSs..s",
        }),
        new BattleDefinition(FortressId.WindyPass, 1, Terrain.Flat, new BattleRules { Machines = 2, WindStrength = 70f, Knights = 3, KnightIntervalSeconds = 34f }, new[]
        {
            ".........WWWW.......",
            "..a......SSSS.......",
            ".sss..a..SSSS.......",
            ".sss.sss.SSSS.......",
            ".ss..s.s.SSSS.......",
            ".ss..s.s.SSSS...r...",
        }),
        new BattleDefinition(FortressId.WindyPass, 2, Terrain.Hill(80f), new BattleRules { Machines = 3, WindStrength = 95f, Knights = 6, KnightIntervalSeconds = 26f, RivalPauseSeconds = 6.6f, RivalError = 125f }, new[]
        {
            "..........SSSS.......",
            "..a.......SSSS.......",
            ".sss...a..SSSS.......",
            ".sss..sss.SSSS.......",
            ".sssssss..SSSS.......",
            ".ss.ss.s..SSSS.......",
            ".ss.ss.s..SSSS...r...",
        }),
        new BattleDefinition(FortressId.RoyalCitadel, 1, Terrain.Hill(90f), new BattleRules { Machines = 3, WindStrength = 60f, Knights = 8, KnightIntervalSeconds = 24f, ArcherReloadSeconds = 4f, RivalPauseSeconds = 5.2f, RivalError = 110f }, new[]
        {
            "...........SSSS.......",
            "...........SSSS.......",
            "..a....a...SSSS.......",
            ".sss..sss..SSSS.......",
            ".sss..sss..SSSS.......",
            ".ssssssss..SSSS.......",
            ".ss.ss.ss..SSSS.......",
            ".ss.ss.ss..SSSS...r...",
        }),
        new BattleDefinition(FortressId.RoyalCitadel, 2, Terrain.Hill(110f), new BattleRules { Machines = 3, WindStrength = 85f, Knights = 11, KnightIntervalSeconds = 17f, ArcherReloadSeconds = 3.6f, ArcherError = 80f, RivalPauseSeconds = 4.2f, RivalError = 100f }, new[]
        {
            "............SSSS.........",
            "............SSSS.........",
            "..a.....a...SSSS.........",
            ".sss...sss..SSSS..a......",
            ".sss...sss..SSSS.sss.....",
            ".sssssssss..SSSSss.s.....",
            ".ss.sss.ss..SSSSs..s.....",
            ".ss.sss.ss..SSSSs..s..r..",
        }),
    };

    /// <summary>The second battle of a fortress, which quick battles use because it shows all of it.</summary>
    /// <param name="fortress">Which fortress.</param>
    public static BattleDefinition ForQuickBattle(FortressId fortress) =>
        All.Last(battle => battle.Fortress == fortress);
}
