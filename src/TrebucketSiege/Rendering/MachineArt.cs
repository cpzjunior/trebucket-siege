using System;
using Microsoft.Xna.Framework;
using TrebucketSiege.Core.Units;

namespace TrebucketSiege.Rendering;

/// <summary>How a trebuchet looks at one moment, independent of where it is.</summary>
/// <param name="Direction">1 facing right, -1 facing left.</param>
/// <param name="ArmAngle">Rotation of the arm in radians: 0 points up, positive leans back.</param>
/// <param name="WheelAngle">Rotation of the wheels.</param>
/// <param name="Shield">Health of the raised shield from 0 to 1, or null while it is down.</param>
/// <param name="Loaded">True to draw the stone in the sling.</param>
/// <param name="Banner">Color of the banner: whose machine it is.</param>
public readonly record struct MachinePose(
    int Direction,
    float ArmAngle,
    float WheelAngle,
    float? Shield,
    bool Loaded,
    Color Banner);

/// <summary>Draws trebuchets with rectangles and circles.</summary>
public static class MachineArt
{
    /// <summary>Color of the player's banners.</summary>
    public static readonly Color PlayerBanner = new(64, 120, 220);

    /// <summary>Color of the enemy banners.</summary>
    public static readonly Color EnemyBanner = new(206, 58, 52);

    private const float RestAngle = 1.35f;
    private const float LoadedAngle = 2.2f;
    private const float FollowThrough = -0.45f;
    private const float SwingSeconds = 0.22f;

    private static readonly Color Beam = new(120, 80, 46);
    private static readonly Color DarkBeam = new(84, 54, 32);
    private static readonly Color Iron = new(70, 72, 80);

    /// <summary>
    /// Works out the pose of a machine: the arm swings right after a shot, comes back while
    /// reloading and leans further back as the counterweight goes up.
    /// </summary>
    /// <param name="machine">The machine.</param>
    /// <param name="banner">Color of its banner.</param>
    public static MachinePose PoseOf(Trebuchet machine, Color banner)
    {
        float arm;
        if (machine.SinceShot < SwingSeconds)
        {
            var swing = machine.SinceShot / SwingSeconds;
            arm = MathHelper.Lerp(LoadedAngle, FollowThrough, swing * swing);
        }
        else if (machine.ReloadRemaining > 0f)
        {
            var back = 1f - machine.ReloadRemaining / Trebuchet.ReloadSeconds;
            arm = MathHelper.Lerp(FollowThrough, RestAngle, MathHelper.SmoothStep(0f, 1f, back));
        }
        else
        {
            arm = MathHelper.Lerp(RestAngle, LoadedAngle, machine.Charge);
        }

        return new MachinePose(
            machine.Direction,
            arm,
            machine.Rolled / 13f,
            machine.ShieldUp ? machine.Shield / Trebuchet.MaxShield : null,
            machine.ReloadRemaining <= 0f,
            banner);
    }

    /// <summary>Draws a machine.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="ground">Point of the ground under its center, on the screen.</param>
    /// <param name="scale">Size: 1 is one pixel per world unit.</param>
    /// <param name="pose">How it looks.</param>
    public static void Draw(Renderer renderer, Vector2 ground, float scale, MachinePose pose)
    {
        Vector2 At(float x, float y) => ground + new Vector2(x * pose.Direction, -y) * scale;

        var pivot = At(6f, 84f);

        // Far side of the frame first, then the arm, then the near side: a cheap sense of depth.
        renderer.DrawLine(At(-26f, 16f), pivot, DarkBeam, 6f * scale);
        renderer.DrawLine(At(38f, 16f), pivot, DarkBeam, 6f * scale);
        DrawArm(renderer, pivot, scale, pose);
        renderer.DrawLine(At(-32f, 14f), pivot, Beam, 7f * scale);
        renderer.DrawLine(At(32f, 14f), pivot, Beam, 7f * scale);
        renderer.DrawLine(At(-18f, 44f), At(23f, 44f), Beam, 5f * scale);
        renderer.FillCircle(pivot, 6f * scale, Iron);

        renderer.DrawLine(At(-46f, 14f), At(46f, 14f), DarkBeam, 9f * scale);
        DrawWheel(renderer, At(-32f, 11f), 13f * scale, pose.WheelAngle * pose.Direction);
        DrawWheel(renderer, At(32f, 11f), 13f * scale, pose.WheelAngle * pose.Direction);

        renderer.DrawLine(At(-42f, 18f), At(-42f, 66f), DarkBeam, 3f * scale);
        renderer.FillRotatedRect(At(-52f, 58f), 20f * scale, 14f * scale, pose.Banner, 0f);

        if (pose.Shield is { } shield)
        {
            DrawShield(renderer, At(60f, 34f), scale, pose.Direction, shield);
        }
    }

    /// <summary>The long arm with the sling, and the counterweight on the short end.</summary>
    private static void DrawArm(Renderer renderer, Vector2 pivot, float scale, MachinePose pose)
    {
        var back = pose.ArmAngle * -pose.Direction;
        var along = new Vector2(MathF.Sin(back), -MathF.Cos(back));
        var tip = pivot + along * 66f * scale;
        var shortEnd = pivot - along * 24f * scale;

        renderer.DrawLine(shortEnd, tip, new Color(146, 100, 58), 6f * scale);

        // The counterweight hangs from a hinge, so it always points down.
        var weight = shortEnd + new Vector2(0f, 14f * scale);
        renderer.DrawLine(shortEnd, weight, Iron, 3f * scale);
        renderer.FillRotatedRect(weight, 26f * scale, 22f * scale, Iron, 0f);
        renderer.FillRotatedRect(weight, 20f * scale, 4f * scale, new Color(100, 102, 112), 0f);

        var sling = tip + new Vector2(0f, 12f * scale);
        renderer.DrawLine(tip, sling, new Color(210, 196, 160), 2f * scale);
        if (pose.Loaded)
        {
            renderer.FillCircle(sling, 9f * scale, new Color(120, 118, 116));
        }
    }

    /// <summary>A spoked wheel.</summary>
    private static void DrawWheel(Renderer renderer, Vector2 center, float radius, float angle)
    {
        renderer.FillCircle(center, radius, DarkBeam);
        renderer.FillCircle(center, radius * 0.76f, new Color(164, 118, 72));
        for (var i = 0; i < 3; i++)
        {
            renderer.FillRotatedRect(center, radius * 1.6f, radius * 0.2f, DarkBeam, angle + i * MathF.PI / 3f);
        }

        renderer.FillCircle(center, radius * 0.26f, Iron);
    }

    /// <summary>A tall wooden shield; boards darken as it wears out.</summary>
    private static void DrawShield(Renderer renderer, Vector2 center, float scale, int direction, float health)
    {
        var lean = 0.12f * direction;
        var boards = Color.Lerp(new Color(90, 50, 40), new Color(176, 128, 74), health);
        renderer.FillRotatedRect(center, 14f * scale, 82f * scale, DarkBeam, lean);
        renderer.FillRotatedRect(center, 9f * scale, 78f * scale, boards, lean);
        renderer.FillRotatedRect(center + new Vector2(0f, -22f * scale), 16f * scale, 5f * scale, Iron, lean);
        renderer.FillRotatedRect(center + new Vector2(0f, 22f * scale), 16f * scale, 5f * scale, Iron, lean);
    }
}
