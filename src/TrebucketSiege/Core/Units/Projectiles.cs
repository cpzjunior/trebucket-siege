using System.Numerics;

namespace TrebucketSiege.Core.Units;

/// <summary>A stone in flight.</summary>
public sealed class Stone
{
    /// <summary>Collision radius.</summary>
    public const float Radius = 14f;

    /// <summary>Creates a stone.</summary>
    /// <param name="position">Where it leaves the sling.</param>
    /// <param name="velocity">Launch velocity.</param>
    /// <param name="fromPlayer">True if the player fired it.</param>
    public Stone(Vector2 position, Vector2 velocity, bool fromPlayer)
    {
        Position = position;
        Velocity = velocity;
        FromPlayer = fromPlayer;
    }

    /// <summary>Center.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Velocity.</summary>
    public Vector2 Velocity { get; internal set; }

    /// <summary>True if the player fired it.</summary>
    public bool FromPlayer { get; }

    /// <summary>True once it stopped.</summary>
    public bool IsSpent { get; internal set; }
}

/// <summary>An arrow in flight.</summary>
public sealed class Arrow
{
    /// <summary>Creates an arrow.</summary>
    /// <param name="position">Where it leaves the bow.</param>
    /// <param name="velocity">Launch velocity.</param>
    public Arrow(Vector2 position, Vector2 velocity)
    {
        Position = position;
        Velocity = velocity;
    }

    /// <summary>Position of the tip.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Velocity.</summary>
    public Vector2 Velocity { get; internal set; }

    /// <summary>True once it hit something.</summary>
    public bool IsSpent { get; internal set; }
}
