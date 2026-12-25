using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TrebucketSiege.Rendering;

namespace TrebucketSiege.Scenes;

/// <summary>
/// The scenery behind the menus: drifting clouds, a castle on the horizon and two trebuchets that
/// shoot now and then. It is shared by every menu screen, so it never restarts between them.
/// </summary>
public sealed class Backdrop
{
    private const float ShotSeconds = 5f;

    private float _time;

    /// <summary>Creates the backdrop for a screen size.</summary>
    /// <param name="width">Virtual screen width.</param>
    /// <param name="height">Virtual screen height.</param>
    public Backdrop(int width, int height)
    {
        Width = width;
        Height = height;
    }

    /// <summary>Virtual screen width.</summary>
    public int Width { get; }

    /// <summary>Virtual screen height.</summary>
    public int Height { get; }

    /// <summary>Advances the clouds and the machines.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds) => _time += deltaSeconds;

    /// <summary>Draws the sky, clouds, castle and machines with the theme's colors.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void Draw(Renderer renderer)
    {
        var theme = renderer.Theme;
        renderer.FillVerticalGradient(new Rectangle(0, 0, Width, Height), theme.Background, theme.BackgroundLow);

        var cloud = Color.White * 0.16f;
        for (var i = 0; i < 6; i++)
        {
            var x = (i * 260f + _time * (10f + i * 3f)) % (Width + 300f) - 150f;
            var y = 70f + i * 47f % 200f;
            renderer.FillEllipse(new Vector2(x, y), 70f, 18f, cloud);
            renderer.FillEllipse(new Vector2(x + 40f, y - 10f), 44f, 16f, cloud);
        }

        var hill = Color.Lerp(theme.BackgroundLow, Color.Black, 0.28f);
        DrawCastle(renderer, new Vector2(1090f, 566f), Color.Lerp(theme.BackgroundLow, Color.Black, 0.45f));
        renderer.FillDome(new Vector2(1080f, 724f), 420f, 170f, hill);
        renderer.FillDome(new Vector2(120f, 724f), 380f, 90f, hill);

        DrawMachine(renderer, new Vector2(110f, 640f), 0f);
        DrawMachine(renderer, new Vector2(240f, 652f), 2.3f);
    }

    /// <summary>A trebuchet that shoots every few seconds, with the stone it throws.</summary>
    private void DrawMachine(Renderer renderer, Vector2 ground, float offset)
    {
        var cycle = (_time + offset) % ShotSeconds;
        var arm = cycle < 0.22f
            ? MathHelper.Lerp(2.2f, -0.45f, cycle / 0.22f)
            : MathHelper.Lerp(-0.45f, 2.2f, MathHelper.SmoothStep(0f, 1f, (cycle - 0.22f) / (ShotSeconds - 0.4f)));
        MachineArt.Draw(renderer, ground, 0.9f, new MachinePose(1, arm, 0f, null, cycle > 1.5f, MachineArt.PlayerBanner));

        // The same parabola as in the battle, straight from the formula p = v·t + g·t²/2.
        if (cycle is > 0.15f and < 2.6f)
        {
            var t = cycle - 0.15f;
            var stone = ground + new Vector2(360f * t, -110f - 430f * t + 180f * t * t);
            renderer.FillCircle(stone, 8f, Color.Lerp(renderer.Theme.BackgroundLow, Color.Black, 0.6f));
        }
    }

    /// <summary>The silhouette of a castle.</summary>
    private static void DrawCastle(Renderer renderer, Vector2 ground, Color color)
    {
        void Tower(float x, float width, float height)
        {
            renderer.FillRect(ground.X + x, ground.Y - height, width, height + 60f, color);
            for (var i = 0; i < 3; i++)
            {
                renderer.FillRect(ground.X + x + i * width * 0.4f, ground.Y - height - 12f, width * 0.2f, 13f, color);
            }
        }

        Tower(-130f, 46f, 110f);
        Tower(-90f, 180f, 62f);
        Tower(-30f, 60f, 168f);
        Tower(84f, 46f, 110f);
    }
}

/// <summary>Drawing helpers shared by every screen.</summary>
public static class ScreenDrawing
{
    /// <summary>Darkens everything drawn so far, for overlays and pause screens.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="amount">0 (no change) to 1 (black).</param>
    public static void Dim(Renderer renderer, float amount = 0.65f) =>
        renderer.FillRect(0f, 0f, renderer.Width, renderer.Height, Color.Black * amount);

    /// <summary>Screen title in the standard position.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="title">Text of the title.</param>
    /// <param name="y">Top of the title.</param>
    public static void DrawTitle(Renderer renderer, string title, float y = 60f) =>
        DrawShadowedText(renderer, renderer.TitleFont, title, new Vector2(renderer.Width / 2f, y), renderer.Theme.Text, 0.8f);

    /// <summary>
    /// Centered text with a soft dark shadow, so big words stay readable over the backdrop
    /// in every theme.
    /// </summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="font">Font to use.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="position">Top center of the text.</param>
    /// <param name="color">Text color.</param>
    /// <param name="scale">Size multiplier.</param>
    public static void DrawShadowedText(Renderer renderer, SpriteFont font, string text, Vector2 position, Color color, float scale)
    {
        renderer.DrawText(font, text, position + new Vector2(3f, 3f), Color.Black * 0.35f, TextAlign.Center, scale);
        renderer.DrawText(font, text, position, color, TextAlign.Center, scale);
    }

    /// <summary>Small dim text centered near the bottom of the screen (hints, help).</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="y">Top of the text.</param>
    public static void DrawFooter(Renderer renderer, string text, float y = 665f)
    {
        // Long translations shrink a little instead of leaving the screen.
        var scale = MathF.Min(0.7f, 0.7f * 1200f / renderer.MeasureWidth(renderer.UiFont, text, 0.7f));
        renderer.DrawText(renderer.UiFont, text, new Vector2(renderer.Width / 2f, y), renderer.Theme.TextDim, TextAlign.Center, scale);
    }
}
