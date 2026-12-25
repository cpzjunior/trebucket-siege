namespace TrebucketSiege.Core;

/// <summary>
/// Every number that changes from one battle to another. Battles and difficulties are variations
/// written with <c>with</c>, so a new one is data and never a new <c>if</c>.
/// </summary>
public sealed record BattleRules
{
    /// <summary>Trebuchets of the player.</summary>
    public int Machines { get; init; } = 1;

    /// <summary>Health of each of the player's trebuchets.</summary>
    public float MachineHealth { get; init; } = 100f;

    /// <summary>The king's patience, in seconds. It also keeps a battle from lasting forever.</summary>
    public float DeadlineSeconds { get; init; } = 240f;

    /// <summary>Seconds of the trajectory shown by the aim guide. Never the whole path: ranging is the game.</summary>
    public float AimGuideSeconds { get; init; } = 0.9f;

    /// <summary>Seconds between the arrows of an archer.</summary>
    public float ArcherReloadSeconds { get; init; } = 4.5f;

    /// <summary>Largest error of an archer at full range, in units.</summary>
    public float ArcherError { get; init; } = 90f;

    /// <summary>Damage of an arrow.</summary>
    public float ArrowDamage { get; init; } = 4f;

    /// <summary>Knights the fortress sends during the battle, in total.</summary>
    public int Knights { get; init; }

    /// <summary>Seconds between one knight and the next.</summary>
    public float KnightIntervalSeconds { get; init; } = 22f;

    /// <summary>Seconds a trebuchet stays out of action after a sabotage.</summary>
    public float SabotageSeconds { get; init; } = 6f;

    /// <summary>Seconds a rival trebuchet waits after reloading, on average.</summary>
    public float RivalPauseSeconds { get; init; } = 7f;

    /// <summary>Largest error of a rival trebuchet, in units.</summary>
    public float RivalError { get; init; } = 130f;

    /// <summary>Damage of a direct hit from a rival trebuchet.</summary>
    public float RivalDamage { get; init; } = 26f;

    /// <summary>Hits that the enemy leader takes before he is defeated.</summary>
    public int LeaderArmor { get; init; } = 3;

    /// <summary>How long before the impact the leader runs from a stone. Zero: he never does.</summary>
    public float LeaderDodgeSeconds { get; init; } = 0.45f;

    /// <summary>Strongest wind, as a horizontal acceleration in units/s².</summary>
    public float WindStrength { get; init; }
}

/// <summary>Difficulty of a quick battle.</summary>
public enum Difficulty
{
    /// <summary>Slower, clumsier enemies and a patient king.</summary>
    Easy,

    /// <summary>The numbers of the campaign.</summary>
    Normal,

    /// <summary>Faster, sharper enemies and an impatient king.</summary>
    Hard,
}

/// <summary>Applies a difficulty to the rules of a battle.</summary>
public static class Difficulties
{
    /// <summary>Returns the rules changed by a difficulty.</summary>
    /// <param name="rules">Rules of the campaign.</param>
    /// <param name="difficulty">Which difficulty.</param>
    public static BattleRules Apply(BattleRules rules, Difficulty difficulty)
    {
        var pressure = difficulty switch
        {
            Difficulty.Easy => 0.7f,
            Difficulty.Hard => 1.35f,
            _ => 1f,
        };

        return rules with
        {
            DeadlineSeconds = rules.DeadlineSeconds / pressure,
            ArcherReloadSeconds = rules.ArcherReloadSeconds / pressure,
            ArcherError = rules.ArcherError / pressure,
            KnightIntervalSeconds = rules.KnightIntervalSeconds / pressure,
            RivalPauseSeconds = rules.RivalPauseSeconds / pressure,
            RivalError = rules.RivalError / pressure,
        };
    }
}
