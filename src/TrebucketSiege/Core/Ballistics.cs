using System;
using System.Numerics;

namespace TrebucketSiege.Core;

/// <summary>
/// The physics of everything that flies: stones, arrows and falling masonry. World units are
/// pixels of the virtual screen, X grows to the right and, unlike the screen, <b>Y grows up</b>,
/// so the formulas look like the ones in a physics textbook. Only the camera flips Y.
/// </summary>
public static class Ballistics
{
    /// <summary>Downward acceleration, in units/s². Chosen by feel: a full shot flies about 2.8 s.</summary>
    public const float Gravity = 600f;

    /// <summary>Velocity of a shot, from its speed and elevation.</summary>
    /// <param name="speed">Launch speed, in units/s.</param>
    /// <param name="angleDegrees">Elevation above the horizon.</param>
    /// <param name="direction">1 to shoot right, -1 to shoot left.</param>
    public static Vector2 Launch(float speed, float angleDegrees, int direction)
    {
        var radians = angleDegrees * MathF.PI / 180f;
        return new Vector2(MathF.Cos(radians) * speed * direction, MathF.Sin(radians) * speed);
    }

    /// <summary>
    /// Advances a body by one step. With constant acceleration, <c>p + v·t + a·t²/2</c> is the
    /// exact solution and not an approximation, so the path is the same whatever the step size:
    /// the aim guide, the AI and the real stone always agree.
    /// </summary>
    /// <param name="position">Position, updated in place.</param>
    /// <param name="velocity">Velocity, updated in place.</param>
    /// <param name="wind">Horizontal acceleration caused by the wind, in units/s².</param>
    /// <param name="seconds">Length of the step.</param>
    public static void Step(ref Vector2 position, ref Vector2 velocity, float wind, float seconds)
    {
        var acceleration = new Vector2(wind, -Gravity);
        position += velocity * seconds + acceleration * (0.5f * seconds * seconds);
        velocity += acceleration * seconds;
    }

    /// <summary>
    /// Launch speed that makes a shot with a given elevation pass through a target, or null if
    /// no speed does (the target is above the line of fire).
    /// </summary>
    /// <remarks>
    /// Both axes give <c>dx = v·cos·t + w·t²/2</c> and <c>dy = v·sin·t - g·t²/2</c>. Isolating
    /// <c>v·t</c> in the first and replacing it in the second leaves only <c>t²</c>, so there is
    /// a direct answer and nothing to search for.
    /// </remarks>
    /// <param name="from">Where the shot starts.</param>
    /// <param name="to">Point it must pass through.</param>
    /// <param name="angleDegrees">Elevation above the horizon.</param>
    /// <param name="wind">Horizontal acceleration caused by the wind.</param>
    public static float? SolveSpeed(Vector2 from, Vector2 to, float angleDegrees, float wind)
    {
        var direction = to.X >= from.X ? 1f : -1f;
        var dx = (to.X - from.X) * direction;
        var dy = to.Y - from.Y;
        var push = wind * direction;
        var radians = angleDegrees * MathF.PI / 180f;
        var tangent = MathF.Tan(radians);

        var divisor = 0.5f * (Gravity + push * tangent);
        var timeSquared = (dx * tangent - dy) / divisor;
        if (divisor <= 0f || timeSquared <= 0f)
        {
            return null;
        }

        var speed = (dx - 0.5f * push * timeSquared) / (MathF.Cos(radians) * MathF.Sqrt(timeSquared));
        return speed > 0f ? speed : null;
    }

    /// <summary>
    /// Velocity of the flattest shot with a fixed speed that reaches a target, or null when it is
    /// out of range. Bows have a fixed speed and a free angle; trebuchets are the opposite case.
    /// </summary>
    /// <param name="from">Where the shot starts.</param>
    /// <param name="to">Point it must pass through.</param>
    /// <param name="speed">Fixed launch speed.</param>
    public static Vector2? SolveDirectShot(Vector2 from, Vector2 to, float speed)
    {
        var direction = to.X >= from.X ? 1 : -1;
        var dx = MathF.Max(1f, MathF.Abs(to.X - from.X));
        var dy = to.Y - from.Y;
        var squared = speed * speed;

        // The classic range equation; a negative root means that no angle reaches the target.
        var root = squared * squared - Gravity * (Gravity * dx * dx + 2f * dy * squared);
        if (root < 0f)
        {
            return null;
        }

        var tangent = (squared - MathF.Sqrt(root)) / (Gravity * dx);
        return Launch(speed, MathF.Atan(tangent) * 180f / MathF.PI, direction);
    }
}
