using System.Collections.Generic;
using System.Numerics;

namespace TrebucketSiege.Core;

/// <summary>The ground, as a line that joins a few points. Flat ground needs only one point.</summary>
public sealed class Terrain
{
    private readonly IReadOnlyList<Vector2> _points;

    /// <summary>Creates the ground.</summary>
    /// <param name="points">Points of the surface, from left to right; the ends extend forever.</param>
    public Terrain(IReadOnlyList<Vector2> points)
    {
        _points = points;
    }

    /// <summary>Points of the surface, from left to right.</summary>
    public IReadOnlyList<Vector2> Points => _points;

    /// <summary>Flat ground at height zero.</summary>
    public static Terrain Flat { get; } = new(new[] { Vector2.Zero });

    /// <summary>Flat ground, then a ramp up to a plateau where the fortress stands.</summary>
    /// <param name="height">Height of the plateau.</param>
    public static Terrain Hill(float height) => new(new[]
    {
        new Vector2(Battlefield.FortressLeft - 230f, 0f),
        new Vector2(Battlefield.FortressLeft - 50f, height),
    });

    /// <summary>Height of the ground at a position.</summary>
    /// <param name="x">World X.</param>
    public float HeightAt(float x)
    {
        if (x <= _points[0].X)
        {
            return _points[0].Y;
        }

        for (var i = 1; i < _points.Count; i++)
        {
            if (x <= _points[i].X)
            {
                var start = _points[i - 1];
                var end = _points[i];
                return start.Y + (end.Y - start.Y) * (x - start.X) / (end.X - start.X);
            }
        }

        return _points[^1].Y;
    }
}

/// <summary>Fixed measures of every battlefield, in world units.</summary>
public static class Battlefield
{
    /// <summary>Total width.</summary>
    public const float Width = 2700f;

    /// <summary>Leftmost position of the player's trebuchets.</summary>
    public const float SiegeLeft = 80f;

    /// <summary>Rightmost position of the player's trebuchets: close enough to feel dangerous.</summary>
    public const float SiegeRight = 1300f;

    /// <summary>Left edge of the first column of the fortress.</summary>
    public const float FortressLeft = 1650f;
}
