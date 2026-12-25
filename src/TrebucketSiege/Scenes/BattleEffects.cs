using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TrebucketSiege.Core;
using TrebucketSiege.Rendering;
using NVector2 = System.Numerics.Vector2;

namespace TrebucketSiege.Scenes;

/// <summary>
/// Purely visual feedback of a battle: flying splinters, dust, rubble left on the ground,
/// floating texts and screen shake. Nothing here affects the battle, so it can be changed (or
/// turned off with the motion effects option) without touching the rules.
/// </summary>
public sealed class BattleEffects
{
    private const int MaxParticles = 260;
    private const int MaxRubble = 170;
    private const float TextSeconds = 1.5f;

    private readonly List<Particle> _particles = new();
    private readonly List<(NVector2 Position, float Size, Color Color, float Rotation)> _rubble = new();
    private readonly List<FloatingText> _texts = new();
    private readonly Random _random = new();
    private float _shake;

    /// <summary>A bit of something that flies and fades.</summary>
    private sealed class Particle
    {
        public NVector2 Position;
        public NVector2 Velocity;
        public Color Color;
        public float Size;
        public float Growth;
        public float Gravity;
        public float Age;
        public float Life;
    }

    /// <summary>A short text that rises and fades.</summary>
    private sealed record FloatingText(NVector2 Position, string Text, Color Color, float Scale)
    {
        public float Age { get; set; }
    }

    /// <summary>The motion effects option: false removes shake and particles.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Current screen shake.</summary>
    public Vector2 ShakeOffset { get; private set; }

    /// <summary>Shows a rising text at a world position.</summary>
    /// <param name="position">World position.</param>
    /// <param name="text">Text to show.</param>
    /// <param name="color">Text color.</param>
    /// <param name="scale">Text size.</param>
    public void AddText(NVector2 position, string text, Color color, float scale = 0.6f) =>
        _texts.Add(new FloatingText(position, text, color, scale));

    /// <summary>Shakes the screen.</summary>
    /// <param name="strength">Pixels of the shake.</param>
    public void Shake(float strength)
    {
        if (Enabled)
        {
            _shake = MathF.Max(_shake, strength);
        }
    }

    /// <summary>Splinters that fly and fall.</summary>
    /// <param name="position">World position.</param>
    /// <param name="color">Color of the material.</param>
    /// <param name="count">How many.</param>
    public void Debris(NVector2 position, Color color, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var velocity = new NVector2(Range(-190f, 190f), Range(20f, 330f));
            Add(position, velocity, Color.Lerp(color, Color.Black, Range(0f, 0.4f)), Range(3f, 8f), 0f, Ballistics.Gravity, Range(0.5f, 1.1f));
        }
    }

    /// <summary>A cloud that grows and vanishes.</summary>
    /// <param name="position">World position.</param>
    /// <param name="color">Color of the dust or smoke.</param>
    /// <param name="count">How many puffs.</param>
    public void Dust(NVector2 position, Color color, int count)
    {
        for (var i = 0; i < count; i++)
        {
            Add(position, new NVector2(Range(-70f, 70f), Range(10f, 80f)), color * 0.5f, Range(8f, 16f), 26f, 0f, Range(0.5f, 1.2f));
        }
    }

    /// <summary>Leaves pieces of a broken block on the ground; the oldest disappear first.</summary>
    /// <param name="x">World X.</param>
    /// <param name="terrain">The ground.</param>
    /// <param name="color">Color of the material.</param>
    public void Rubble(float x, Terrain terrain, Color color)
    {
        for (var i = 0; i < 2; i++)
        {
            var place = x + Range(-22f, 22f);
            _rubble.Add((
                new NVector2(place, terrain.HeightAt(place) + Range(0f, 9f)),
                Range(8f, 17f),
                Color.Lerp(color, Color.Black, Range(0.1f, 0.4f)),
                Range(0f, 3f)));
        }

        if (_rubble.Count > MaxRubble)
        {
            _rubble.RemoveRange(0, _rubble.Count - MaxRubble);
        }
    }

    /// <summary>Ages everything.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        foreach (var particle in _particles)
        {
            particle.Age += deltaSeconds;
            particle.Velocity -= new NVector2(0f, particle.Gravity * deltaSeconds);
            particle.Position += particle.Velocity * deltaSeconds;
            particle.Size += particle.Growth * deltaSeconds;
        }

        _particles.RemoveAll(particle => particle.Age >= particle.Life);

        foreach (var text in _texts)
        {
            text.Age += deltaSeconds;
        }

        _texts.RemoveAll(text => text.Age >= TextSeconds);

        _shake = MathF.Max(0f, _shake - 24f * deltaSeconds);
        ShakeOffset = _shake > 0f ? new Vector2(Range(-_shake, _shake), Range(-_shake, _shake)) : Vector2.Zero;
    }

    /// <summary>Draws the rubble (behind the units).</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="camera">The camera.</param>
    public void DrawRubble(Renderer renderer, SiegeCamera camera)
    {
        foreach (var (position, size, color, rotation) in _rubble)
        {
            renderer.FillRotatedRect(camera.ToScreen(position), size * SiegeCamera.Zoom, size * SiegeCamera.Zoom, color, rotation);
        }
    }

    /// <summary>Draws the particles (in front of the units).</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="camera">The camera.</param>
    public void DrawParticles(Renderer renderer, SiegeCamera camera)
    {
        foreach (var particle in _particles)
        {
            var life = 1f - particle.Age / particle.Life;
            var position = camera.ToScreen(particle.Position);
            if (particle.Growth > 0f)
            {
                renderer.FillCircle(position, particle.Size * SiegeCamera.Zoom, particle.Color * life);
            }
            else
            {
                renderer.FillRotatedRect(position, particle.Size, particle.Size, particle.Color * MathF.Min(1f, life * 2f), particle.Age * 9f);
            }
        }
    }

    /// <summary>Draws the floating texts (on top of the world).</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="camera">The camera.</param>
    public void DrawTexts(Renderer renderer, SiegeCamera camera)
    {
        foreach (var text in _texts)
        {
            var life = MathF.Min(1f, 2f * (1f - text.Age / TextSeconds));
            var position = camera.ToScreen(text.Position) - new Vector2(0f, 34f + text.Age * 34f);

            // Kept on screen: a hit on a machine that the camera is not showing must still be read.
            var half = renderer.MeasureWidth(renderer.UiFont, text.Text, text.Scale) / 2f + 8f;
            position.X = Math.Clamp(position.X, half, renderer.Width - half);
            renderer.DrawText(renderer.UiFont, text.Text, position + new Vector2(2f, 2f), Color.Black * 0.6f * life, TextAlign.Center, text.Scale);
            renderer.DrawText(renderer.UiFont, text.Text, position, text.Color * life, TextAlign.Center, text.Scale);
        }
    }

    /// <summary>Adds a particle, unless there are too many or the option is off.</summary>
    private void Add(NVector2 position, NVector2 velocity, Color color, float size, float growth, float gravity, float life)
    {
        if (!Enabled || _particles.Count >= MaxParticles)
        {
            return;
        }

        _particles.Add(new Particle
        {
            Position = position,
            Velocity = velocity,
            Color = color,
            Size = size,
            Growth = growth,
            Gravity = gravity,
            Life = life,
        });
    }

    /// <summary>Random number in a range.</summary>
    private float Range(float min, float max) => min + (max - min) * (float)_random.NextDouble();
}
