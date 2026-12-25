using System;
using TrebucketSiege.Core;
using TrebucketSiege.Core.Campaign;

namespace TrebucketSiege.Settings;

/// <summary>Weather of a quick battle.</summary>
public enum WindOption
{
    /// <summary>No wind.</summary>
    Calm,

    /// <summary>Enough to notice.</summary>
    Breeze,

    /// <summary>Every shot needs a correction.</summary>
    Gale,
}

/// <summary>
/// Choices of the quick battle screen. They never affect the campaign, whose rules are fixed;
/// otherwise it could be trivialized.
/// </summary>
public sealed class QuickBattleSettings
{
    /// <summary>Most trebuchets a battle can have.</summary>
    public const int MaxMachines = 3;

    /// <summary>Which fortress to attack.</summary>
    public FortressId Fortress { get; set; } = FortressId.Palisade;

    /// <summary>How dangerous the enemies are.</summary>
    public Difficulty Difficulty { get; set; } = Difficulty.Normal;

    /// <summary>Trebuchets of the player.</summary>
    public int Machines { get; set; } = 2;

    /// <summary>Weather.</summary>
    public WindOption Wind { get; set; } = WindOption.Calm;

    /// <summary>The battle these choices describe.</summary>
    public BattleDefinition Definition => BattleCatalog.ForQuickBattle(Fortress);

    /// <summary>Turns the choices into the numbers the battle understands.</summary>
    public BattleRules ToRules() => Difficulties.Apply(Definition.Rules, Difficulty) with
    {
        Machines = Machines,
        WindStrength = Wind switch
        {
            WindOption.Breeze => 60f,
            WindOption.Gale => 110f,
            _ => 0f,
        },
    };

    /// <summary>Brings every value back into its valid range.</summary>
    public void Sanitize()
    {
        Fortress = Enum.IsDefined(Fortress) ? Fortress : FortressId.Palisade;
        Difficulty = Enum.IsDefined(Difficulty) ? Difficulty : Difficulty.Normal;
        Wind = Enum.IsDefined(Wind) ? Wind : WindOption.Calm;
        Machines = Math.Clamp(Machines, 1, MaxMachines);
    }
}
