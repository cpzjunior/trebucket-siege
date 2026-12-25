namespace TrebucketSiege.Core.Units;

/// <summary>What a knight is doing.</summary>
public enum KnightState
{
    /// <summary>Riding towards the closest trebuchet.</summary>
    Charging,

    /// <summary>Next to a trebuchet, swinging the axe.</summary>
    Attacking,

    /// <summary>Riding home after a sabotage, or after giving up on a shield.</summary>
    Leaving,
}

/// <summary>
/// A knight who rides out to sabotage a trebuchet. He needs a few blows: a machine that raises
/// its shield in time repels him, one that does not is put out of action.
/// </summary>
public sealed class Knight
{
    /// <summary>Riding speed. A bit faster than a trebuchet, so running away only buys time.</summary>
    public const float Speed = 125f;

    /// <summary>Blows needed for the sabotage, or for giving up on a shield.</summary>
    public const int BlowsNeeded = 3;

    /// <summary>Seconds between blows.</summary>
    public const float BlowSeconds = 0.9f;

    /// <summary>Damage of a blow.</summary>
    public const float BlowDamage = 6f;

    /// <summary>Distance from the center of the machine where he stops to attack.</summary>
    public const float Reach = Trebuchet.HalfWidth + 16f;

    /// <summary>Creates a knight at the gate.</summary>
    /// <param name="x">World X.</param>
    public Knight(float x)
    {
        X = x;
    }

    /// <summary>World X.</summary>
    public float X { get; internal set; }

    /// <summary>What he is doing.</summary>
    public KnightState State { get; internal set; }

    /// <summary>False after being hit by a stone.</summary>
    public bool IsAlive { get; internal set; } = true;

    /// <summary>Seconds until the next blow.</summary>
    public float BlowRemaining { get; internal set; } = BlowSeconds;

    /// <summary>Blows that hit the bare machine.</summary>
    public int Blows { get; internal set; }

    /// <summary>Blows that hit a raised shield.</summary>
    public int BlockedBlows { get; internal set; }

    /// <summary>-1 while riding left, 1 while riding right.</summary>
    public int Facing { get; internal set; } = -1;
}
