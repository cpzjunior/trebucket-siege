using System;
using Microsoft.Xna.Framework;
using TrebucketSiege.Core;
using TrebucketSiege.Core.Campaign;
using TrebucketSiege.Core.Units;
using NVector2 = System.Numerics.Vector2;

namespace TrebucketSiege.Rendering;

/// <summary>
/// Draws the world of a battle with primitive shapes. Everything decorative is a function of
/// position and time (see <see cref="Hash"/>), so nothing flickers and nothing must be stored.
/// </summary>
public static class BattleArt
{
    private const float Zoom = SiegeCamera.Zoom;
    private const float RiverLeft = 1370f;
    private const float RiverRight = 1520f;

    /// <summary>A repeatable "random" number from an integer: the same input gives the same detail in every frame.</summary>
    /// <param name="value">Any integer, usually a position or an index.</param>
    public static int Hash(int value)
    {
        unchecked
        {
            var h = (uint)value * 2654435761u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            return (int)(h & 0x7FFFFFFF);
        }
    }

    /// <summary>Sky, sun, clouds and two layers of hills that move slower than the ground.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="palette">Colors of the place.</param>
    /// <param name="cameraLeft">World X of the left edge of the screen.</param>
    /// <param name="time">Seconds, to move the clouds.</param>
    /// <param name="wind">Current wind: clouds follow it.</param>
    public static void DrawSky(Renderer renderer, FortressPalette palette, float cameraLeft, float time, float wind)
    {
        renderer.FillVerticalGradient(new Rectangle(0, 0, renderer.Width, 620), palette.SkyTop, palette.SkyBottom);
        renderer.FillCircle(new Vector2(1010f, 190f), 62f, palette.Sun * 0.25f);
        renderer.FillCircle(new Vector2(1010f, 190f), 44f, palette.Sun);

        for (var i = 0; i < 7; i++)
        {
            var speed = 6f + i * 2f + wind * 0.02f;
            var x = Wrap(i * 260f + time * speed - cameraLeft * 0.06f, 1700f) - 200f;
            var y = 110f + Hash(i) % 170;
            var color = Color.White * 0.42f;
            renderer.FillEllipse(new Vector2(x, y), 80f, 17f, color);
            renderer.FillEllipse(new Vector2(x + 34f, y - 13f), 44f, 18f, color);
            renderer.FillEllipse(new Vector2(x - 30f, y - 8f), 36f, 14f, color);
        }

        for (var i = 0; i < 8; i++)
        {
            var x = i * 260f - cameraLeft * 0.12f;
            renderer.FillDome(new Vector2(x, 612f), 230f, 130f + Hash(i + 20) % 90, palette.FarHills);
        }

        for (var i = 0; i < 9; i++)
        {
            var x = i * 230f - cameraLeft * 0.25f;
            renderer.FillDome(new Vector2(x, 612f), 190f, 60f + Hash(i + 50) % 60, palette.NearHills);
        }
    }

    /// <summary>The ground down to the bottom of the screen, with a bit of grass.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="palette">Colors of the place.</param>
    /// <param name="camera">The camera.</param>
    /// <param name="terrain">Shape of the ground.</param>
    /// <param name="fortress">Which fortress, because one of them has a river.</param>
    /// <param name="time">Seconds, to move the water and the grass.</param>
    public static void DrawGround(Renderer renderer, FortressPalette palette, SiegeCamera camera, Terrain terrain, FortressId fortress, float time)
    {
        // Slices one screen wide would hide the ramp, and one pixel wide would be 1280 of them.
        const float slice = 4f;
        for (var x = -slice; x < renderer.Width + slice; x += slice)
        {
            var world = camera.ToWorld(new Vector2(x + slice / 2f, 0f)).X;
            var top = camera.ToScreen(world, terrain.HeightAt(world)).Y;
            renderer.FillRect(x, top, slice + 1f, renderer.Height - top + 20f, palette.Soil);
            renderer.FillRect(x, top, slice + 1f, 10f, palette.Grass);
        }

        var first = (int)(camera.Left / 22f) - 1;
        for (var i = first; i < first + 84; i++)
        {
            var h = Hash(i);
            var world = i * 22f + h % 18;
            var root = camera.ToScreen(world, terrain.HeightAt(world));
            var height = 4f + h % 7;
            var sway = MathF.Sin(time * 1.8f + i) * 1.5f;
            renderer.DrawLine(root, root + new Vector2(sway, -height), Color.Lerp(palette.Grass, Color.Black, 0.18f), 2f);
        }

        if (fortress == FortressId.RiverFort)
        {
            DrawRiver(renderer, camera, palette, time);
        }
    }

    /// <summary>Every standing and falling block.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="palette">Colors of the place.</param>
    /// <param name="camera">The camera.</param>
    /// <param name="fortress">The walls.</param>
    public static void DrawFortress(Renderer renderer, FortressPalette palette, SiegeCamera camera, Fortress fortress)
    {
        foreach (var block in fortress.Blocks)
        {
            DrawBlock(renderer, palette, camera.ToScreen(fortress.CenterOf(block.Column, block.Row)), block, 0f);
        }

        foreach (var falling in fortress.Falling)
        {
            DrawBlock(renderer, palette, camera.ToScreen(falling.Position), falling.Source, falling.Rotation);
        }
    }

    /// <summary>
    /// The enemy leader. Every fortress has its own, bigger and more colorful than an archer
    /// because he is the target of the whole battle.
    /// </summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="feet">Screen position of the feet.</param>
    /// <param name="leader">The leader, for his pose.</param>
    /// <param name="fortress">Whose leader he is.</param>
    /// <param name="time">Seconds, to move the legs and the cape.</param>
    public static void DrawLeader(Renderer renderer, Vector2 feet, Leader leader, FortressId fortress, float time)
    {
        var cloth = fortress switch
        {
            FortressId.RiverFort => new Color(36, 92, 104),
            FortressId.HillCastle => new Color(104, 48, 118),
            FortressId.WindyPass => new Color(38, 70, 150),
            FortressId.RoyalCitadel => new Color(160, 28, 48),
            _ => new Color(120, 92, 54),
        };
        var side = leader.Facing;
        var falling = leader.FallSpeed < 0f;

        // Lying down is the same drawing turned on its back: every point goes through this function.
        var lying = leader.IsAlive && leader.IsDown && !falling;
        Vector2 At(float x, float y) => lying
            ? feet + new Vector2(-y * side + 14f * side, -5f - x)
            : feet + new Vector2(x * side, -y);
        void Box(float x, float y, float width, float height, Color color) => renderer.FillRotatedRect(
            At(x, y), lying ? height : width, lying ? width : height, color, 0f);

        var moving = leader.IsAlive && !leader.IsDown && !falling;
        var stride = moving ? MathF.Sin(time * (leader.IsRunning ? 20f : 8f)) * 4f : 0f;
        var boots = new Color(44, 36, 36);
        renderer.DrawLine(At(-2.5f, 11f), At(-2.5f + stride, 0f), boots, 4f);
        renderer.DrawLine(At(2.5f, 11f), At(2.5f - stride, 0f), boots, 4f);

        // Nobles wear a cape that trails behind them.
        if (fortress != FortressId.Palisade)
        {
            var wave = MathF.Sin(time * 6f) * 1.5f;
            renderer.DrawLine(At(-4f, 24f), At(-10f - wave, 7f), Color.Lerp(cloth, Color.Black, 0.35f), 7f);
        }

        Box(0f, 18f, 14f, 16f, cloth);
        Box(0f, 12f, 14f, 3f, new Color(214, 176, 70));
        renderer.FillCircle(At(0f, 31f), 6.5f, new Color(232, 190, 154));
        DrawHeadgear(At, Box, renderer, fortress);

        // He raises both arms while he falls, and a white flag when he gives up.
        var hand = falling ? At(11f, 36f) : leader.IsAlive ? At(11f, 14f) : At(11f, 30f);
        renderer.DrawLine(At(5f, 23f), hand, cloth, 4f);
        renderer.DrawLine(At(-5f, 23f), falling ? At(-11f, 36f) : At(-9f, 13f), cloth, 4f);
        if (!leader.IsAlive)
        {
            var tip = hand - new Vector2(0f, 24f);
            renderer.DrawLine(hand + new Vector2(0f, 6f), tip, new Color(110, 80, 50), 2f);
            renderer.FillRotatedRect(tip + new Vector2(9f * side, 6f), 18f, 12f, Color.White, MathF.Sin(time * 5f) * 0.08f);
        }

        if (lying)
        {
            for (var i = 0; i < 3; i++)
            {
                var angle = time * 5f + i * MathF.Tau / 3f;
                renderer.FillCircle(At(0f, 34f) + new Vector2(MathF.Cos(angle) * 11f, -11f + MathF.Sin(angle) * 3f), 2f, new Color(255, 226, 110));
            }
        }
    }

    /// <summary>The hat tells the rank at a glance: helmet, feather, coronet, circlet or crown.</summary>
    private static void DrawHeadgear(
        Func<float, float, Vector2> at,
        Action<float, float, float, float, Color> box,
        Renderer renderer,
        FortressId fortress)
    {
        var gold = new Color(246, 200, 66);
        switch (fortress)
        {
            case FortressId.Palisade:
                box(0f, 36f, 14f, 6f, new Color(104, 108, 118));
                box(0f, 33f, 18f, 2.5f, new Color(78, 82, 92));
                break;
            case FortressId.RiverFort:
                box(0f, 36f, 20f, 4f, new Color(40, 44, 58));
                box(0f, 39f, 11f, 5f, new Color(40, 44, 58));
                renderer.DrawLine(at(-3f, 40f), at(-13f, 48f), new Color(240, 240, 232), 4f);
                break;
            case FortressId.HillCastle:
                box(0f, 25f, 18f, 5f, new Color(236, 230, 218));
                box(0f, 37f, 14f, 4f, gold);
                renderer.FillCircle(at(0f, 41f), 3f, new Color(190, 40, 60));
                break;
            case FortressId.WindyPass:
                box(-2f, 35f, 14f, 6f, new Color(226, 186, 92));
                box(0f, 35f, 15f, 2.5f, new Color(222, 226, 236));
                break;
            default:
                box(0f, 37f, 15f, 5f, gold);
                box(-6f, 42f, 3f, 6f, gold);
                box(0f, 43f, 3f, 8f, gold);
                box(6f, 42f, 3f, 6f, gold);
                break;
        }
    }

    /// <summary>An archer on the walls.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="feet">Screen position of the feet.</param>
    /// <param name="aiming">True just before shooting: the bow goes up.</param>
    public static void DrawArcher(Renderer renderer, Vector2 feet, bool aiming)
    {
        var cloth = new Color(150, 44, 44);
        renderer.FillRect(feet.X - 4f, feet.Y - 9f, 3f, 9f, new Color(60, 48, 44));
        renderer.FillRect(feet.X + 1f, feet.Y - 9f, 3f, 9f, new Color(60, 48, 44));
        renderer.FillRect(feet.X - 5f, feet.Y - 20f, 10f, 12f, cloth);
        renderer.FillCircle(feet + new Vector2(0f, -24f), 5f, new Color(232, 190, 154));
        renderer.FillDome(feet + new Vector2(0f, -25f), 6f, 6f, new Color(94, 98, 108));

        var tilt = aiming ? 0.5f : 0f;
        var hand = feet + new Vector2(-9f, -17f);
        var up = new Vector2(MathF.Sin(tilt), -MathF.Cos(tilt)) * 10f;
        renderer.DrawLine(feet + new Vector2(-2f, -17f), hand, cloth, 3f);
        renderer.DrawLine(hand + new Vector2(3f, 0f) + up, hand, new Color(96, 62, 34), 2f);
        renderer.DrawLine(hand + new Vector2(3f, 0f) - up, hand, new Color(96, 62, 34), 2f);
    }

    /// <summary>A knight on his horse.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="feet">Screen position of the ground under the horse.</param>
    /// <param name="knight">The knight, for his pose.</param>
    /// <param name="time">Seconds, to move the legs.</param>
    public static void DrawKnight(Renderer renderer, Vector2 feet, Knight knight, float time)
    {
        var side = knight.Facing;
        Vector2 At(float x, float y) => feet + new Vector2(x * side, -y);

        var riding = knight.State != KnightState.Attacking;
        var gallop = riding ? time * 14f : 0f;
        var bounce = riding ? MathF.Abs(MathF.Sin(gallop)) * 3f : 0f;
        var coat = new Color(92, 66, 48);

        for (var i = 0; i < 4; i++)
        {
            var hip = At(-13f + i * 8f, 16f + bounce);
            renderer.DrawLine(hip, hip + new Vector2(MathF.Sin(gallop + i * 1.7f) * 7f, 15f + bounce), Color.Lerp(coat, Color.Black, 0.25f), 3.5f);
        }

        renderer.FillEllipse(At(-1f, 22f + bounce), 19f, 9f, coat);
        renderer.DrawLine(At(13f, 24f + bounce), At(22f, 38f + bounce), coat, 8f);
        renderer.FillEllipse(At(26f, 38f + bounce), 8f, 4.5f, coat, 0.3f * side);
        renderer.FillRotatedRect(At(-1f, 23f + bounce), 20f, 11f, new Color(170, 46, 46), 0f);

        var steel = new Color(182, 188, 200);
        renderer.FillRotatedRect(At(-2f, 36f + bounce), 11f, 17f, steel, 0f);
        renderer.FillCircle(At(-2f, 49f + bounce), 6.5f, steel);
        renderer.FillRotatedRect(At(1f, 49f + bounce), 7f, 2f, new Color(40, 40, 48), 0f);

        // The axe comes down exactly when the blow lands (BlowRemaining reaches zero).
        var raise = riding ? 0.4f : MathHelper.Lerp(1.5f, -0.3f, knight.BlowRemaining / Knight.BlowSeconds);
        var hand = At(6f, 38f + bounce);
        var head = hand + new Vector2(MathF.Sin(raise) * side, -MathF.Cos(raise)) * 22f;
        renderer.DrawLine(hand, head, new Color(110, 78, 48), 3f);
        renderer.FillCircle(head, 6f, steel);
    }

    /// <summary>A stone in flight.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Screen position.</param>
    /// <param name="fromPlayer">Rival stones have a red glow, so they are easy to tell apart.</param>
    public static void DrawStone(Renderer renderer, Vector2 center, bool fromPlayer)
    {
        if (!fromPlayer)
        {
            renderer.FillCircle(center, Stone.Radius * Zoom + 4f, MachineArt.EnemyBanner * 0.5f);
        }

        renderer.FillCircle(center, Stone.Radius * Zoom, new Color(70, 68, 68));
        renderer.FillCircle(center - new Vector2(2f, 2f), Stone.Radius * Zoom * 0.7f, new Color(128, 124, 122));
    }

    /// <summary>An arrow in flight, pointing where it goes.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="tip">Screen position of the tip.</param>
    /// <param name="velocity">World velocity.</param>
    public static void DrawArrow(Renderer renderer, Vector2 tip, NVector2 velocity)
    {
        var direction = Vector2.Normalize(new Vector2(velocity.X, -velocity.Y));
        renderer.DrawLine(tip - direction * 20f, tip, new Color(60, 44, 34), 2f);
        renderer.DrawLine(tip - direction * 20f, tip - direction * 15f, new Color(230, 226, 214), 4f);
        renderer.DrawLine(tip - direction * 5f, tip, new Color(200, 204, 212), 3.5f);
    }

    /// <summary>One block, with its texture and its cracks.</summary>
    private static void DrawBlock(Renderer renderer, FortressPalette palette, Vector2 center, Block block, float rotation)
    {
        const float size = Fortress.CellSize * Zoom;
        var seed = Hash(block.Column * 31 + block.Row * 977);
        var tint = block.Material == Material.Wood ? palette.Wood : palette.Stone;
        tint = Color.Lerp(tint, seed % 2 == 0 ? Color.White : Color.Black, seed / 2 % 100 / 1000f);
        if (block.IsKeep)
        {
            tint = Color.Lerp(tint, new Color(150, 60, 60), 0.2f);
        }

        var dark = Color.Lerp(tint, Color.Black, 0.35f);
        var cos = MathF.Cos(rotation);
        var sin = MathF.Sin(rotation);
        Vector2 Turn(float x, float y) => center + new Vector2(x * cos - y * sin, x * sin + y * cos);

        // The overlap of half a pixel hides the seams between blocks.
        renderer.FillRotatedRect(center, size + 0.5f, size + 0.5f, dark, rotation);
        renderer.FillRotatedRect(center, size - 1.5f, size - 1.5f, tint, rotation);

        if (block.Material == Material.Wood)
        {
            for (var i = -1; i <= 1; i++)
            {
                renderer.FillRotatedRect(Turn(i * size / 3.2f, 0f), 1.5f, size - 2f, dark * 0.7f, rotation);
            }
        }
        else
        {
            renderer.FillRotatedRect(center, size - 2f, 1.5f, dark * 0.7f, rotation);
            renderer.FillRotatedRect(Turn(seed % 9 - 4f, -size / 4f), 1.5f, size / 2f, dark * 0.7f, rotation);
            renderer.FillRotatedRect(Turn(seed / 9 % 9 - 4f, size / 4f), 1.5f, size / 2f, dark * 0.7f, rotation);
        }

        // Dark windows on the tower: they say "somebody important lives here".
        if (block.IsKeep && block.Row >= 2 && block.Row % 2 == 0 && block.Column % 2 == 0)
        {
            renderer.FillRotatedRect(center, size * 0.3f, size * 0.55f, new Color(32, 26, 34), rotation);
        }

        var cracks = block.HealthRatio > 0.95f ? 0 : block.HealthRatio > 0.6f ? 1 : block.HealthRatio > 0.3f ? 2 : 4;
        for (var i = 0; i < cracks; i++)
        {
            var h = Hash(seed + i * 71);
            var from = Turn(h % 17 - 8f, h / 17 % 17 - 8f);
            var to = Turn(h / 289 % 23 - 11f, h / 6647 % 23 - 11f);
            renderer.DrawLine(from, to, new Color(24, 20, 22) * 0.85f, 2f);
        }
    }

    /// <summary>The river in front of the fort, with a bridge that keeps the road level.</summary>
    private static void DrawRiver(Renderer renderer, SiegeCamera camera, FortressPalette palette, float time)
    {
        var left = camera.ToScreen(RiverLeft, 0f);
        var right = camera.ToScreen(RiverRight, 0f);
        if (left.X > renderer.Width)
        {
            return;
        }

        var width = right.X - left.X;
        renderer.FillRect(left.X, left.Y + 4f, width, 200f, new Color(54, 112, 164));
        for (var i = 0; i < 9; i++)
        {
            var y = left.Y + 18f + i * 11f;
            var x = Wrap(time * (16f + i * 3f) + i * 37f, width - 26f);
            renderer.FillRect(left.X + x, y, 24f, 2f, Color.White * 0.35f);
        }

        renderer.FillRect(left.X - 8f, left.Y - 2f, width + 16f, 8f, palette.Wood);
        for (var x = left.X; x <= right.X; x += 18f)
        {
            renderer.FillRect(x, left.Y - 2f, 2f, 8f, Color.Black * 0.35f);
        }

        renderer.FillRect(left.X + width * 0.3f, left.Y + 6f, 7f, 120f, Color.Lerp(palette.Wood, Color.Black, 0.4f));
        renderer.FillRect(left.X + width * 0.7f, left.Y + 6f, 7f, 120f, Color.Lerp(palette.Wood, Color.Black, 0.4f));
    }

    /// <summary>Remainder that is never negative, for things that scroll in circles.</summary>
    private static float Wrap(float value, float length)
    {
        var rest = value % length;
        return rest < 0f ? rest + length : rest;
    }
}
