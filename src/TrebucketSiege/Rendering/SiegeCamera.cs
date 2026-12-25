using System;
using Microsoft.Xna.Framework;
using TrebucketSiege.Core;
using NVector2 = System.Numerics.Vector2;

namespace TrebucketSiege.Rendering;

/// <summary>
/// Converts between the world (Core: Y grows up, 2700 units wide) and the virtual screen
/// (Y grows down, 1280 pixels wide). It is the only place that knows about both.
/// </summary>
public sealed class SiegeCamera
{
    /// <summary>Pixels per world unit. Less than 1 shows more of the battlefield than fits at full size.</summary>
    public const float Zoom = 0.72f;

    /// <summary>Screen Y of the ground at height zero; the HUD uses the band below it.</summary>
    public const float GroundScreenY = 606f;

    /// <summary>World width visible at once.</summary>
    public const float ViewWidth = GameInfo.VirtualWidth / Zoom;

    /// <summary>World X of the left edge of the screen.</summary>
    public float Left { get; private set; } = MaxLeft;

    /// <summary>Screen offset of the current shake.</summary>
    public Vector2 Shake { get; set; }

    private static float MaxLeft => Battlefield.Width - ViewWidth;

    /// <summary>Glides towards a view that starts at a world X.</summary>
    /// <param name="left">Wanted left edge; it is kept inside the battlefield.</param>
    /// <param name="deltaSeconds">Frame duration.</param>
    /// <param name="sharpness">How fast it gets there: the remaining distance shrinks by e every 1/sharpness seconds.</param>
    public void Glide(float left, float deltaSeconds, float sharpness)
    {
        var target = Math.Clamp(left, 0f, MaxLeft);

        // Exponential smoothing written so the result does not depend on the frame rate.
        Left += (target - Left) * (1f - MathF.Exp(-sharpness * deltaSeconds));
    }

    /// <summary>Screen position of a world point.</summary>
    /// <param name="world">World position.</param>
    public Vector2 ToScreen(NVector2 world) => ToScreen(world.X, world.Y);

    /// <summary>Screen position of a world point.</summary>
    /// <param name="x">World X.</param>
    /// <param name="y">World Y.</param>
    public Vector2 ToScreen(float x, float y) =>
        new((x - Left) * Zoom + Shake.X, GroundScreenY - y * Zoom + Shake.Y);

    /// <summary>World position of a screen point (the inverse of <see cref="ToScreen(float, float)"/>, without the shake).</summary>
    /// <param name="screen">Virtual screen position.</param>
    public NVector2 ToWorld(Vector2 screen) =>
        new(screen.X / Zoom + Left, (GroundScreenY - screen.Y) / Zoom);
}
