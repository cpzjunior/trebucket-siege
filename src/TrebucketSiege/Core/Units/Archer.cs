using System.Numerics;

namespace TrebucketSiege.Core.Units;

/// <summary>
/// An archer on the walls. Archers never move by themselves, but they stand on blocks: break
/// the wall under one and gravity does the rest.
/// </summary>
public sealed class Archer
{
    /// <summary>Speed of an arrow. It sets the range: about 1120 units on flat ground.</summary>
    public const float ArrowSpeed = 820f;

    /// <summary>Falling faster than this kills. One block of height is safe, two are not.</summary>
    public const float DeadlyFallSpeed = 240f;

    /// <summary>Height of the bow above the feet.</summary>
    public const float BowHeight = 26f;

    /// <summary>Creates an archer.</summary>
    /// <param name="position">Position of the feet.</param>
    /// <param name="reload">Seconds until the first arrow.</param>
    public Archer(Vector2 position, float reload)
    {
        Position = position;
        ReloadRemaining = reload;
    }

    /// <summary>Position of the feet.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Vertical speed while falling (negative is down).</summary>
    public float FallSpeed { get; internal set; }

    /// <summary>Seconds until the next arrow.</summary>
    public float ReloadRemaining { get; internal set; }

    /// <summary>False after being hit or falling too far.</summary>
    public bool IsAlive { get; internal set; } = true;

    /// <summary>Where the arrows leave from.</summary>
    public Vector2 Bow => Position + new Vector2(0f, BowHeight);
}
