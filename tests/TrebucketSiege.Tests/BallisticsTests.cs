using System;
using System.Numerics;
using TrebucketSiege.Core;
using Xunit;

namespace TrebucketSiege.Tests;

public class BallisticsTests
{
    private static Vector2 Fly(Vector2 position, Vector2 velocity, float wind, float seconds, float step)
    {
        for (var i = 0; i < (int)MathF.Round(seconds / step); i++)
        {
            Ballistics.Step(ref position, ref velocity, wind, step);
        }

        return position;
    }

    [Fact]
    public void The_path_does_not_depend_on_the_step_size()
    {
        var velocity = Ballistics.Launch(900f, 50f, 1);

        var coarse = Fly(Vector2.Zero, velocity, 80f, 2f, 0.1f);
        var fine = Fly(Vector2.Zero, velocity, 80f, 2f, 1f / 240f);

        Assert.InRange(Vector2.Distance(coarse, fine), 0f, 0.5f);
    }

    [Theory]
    [InlineData(1500f, 0f, 45f, 0f)]
    [InlineData(1500f, 200f, 60f, 0f)]
    [InlineData(1200f, 100f, 50f, 90f)]
    [InlineData(1200f, 100f, 50f, -90f)]
    [InlineData(-1400f, -100f, 60f, 70f)]
    public void Solved_speed_passes_through_the_target(float x, float y, float angle, float wind)
    {
        var target = new Vector2(x, y);

        var speed = Ballistics.SolveSpeed(Vector2.Zero, target, angle, wind);

        Assert.NotNull(speed);
        var position = Vector2.Zero;
        var velocity = Ballistics.Launch(speed.Value, angle, Math.Sign(x));
        var closest = float.MaxValue;
        for (var i = 0; i < 6000; i++)
        {
            Ballistics.Step(ref position, ref velocity, wind, 0.001f);
            closest = MathF.Min(closest, Vector2.Distance(position, target));
        }

        Assert.InRange(closest, 0f, 2f);
    }

    [Fact]
    public void No_speed_reaches_a_target_above_the_line_of_fire()
    {
        Assert.Null(Ballistics.SolveSpeed(Vector2.Zero, new Vector2(100f, 500f), 45f, 0f));
    }

    [Fact]
    public void Direct_shot_hits_or_reports_out_of_range()
    {
        var velocity = Ballistics.SolveDirectShot(new Vector2(0f, 150f), new Vector2(-900f, 0f), 820f);

        Assert.NotNull(velocity);
        Assert.True(velocity.Value.X < 0f);
        var end = Fly(new Vector2(0f, 150f), velocity.Value, 0f, -900f / velocity.Value.X, 0.001f);
        Assert.InRange(end.Y, -5f, 5f);
        Assert.Null(Ballistics.SolveDirectShot(Vector2.Zero, new Vector2(3000f, 0f), 820f));
    }

    [Fact]
    public void Wind_is_repeatable_and_never_stronger_than_its_limit()
    {
        var wind = new Wind(80f, 1.3f);

        for (var t = 0f; t < 300f; t += 0.5f)
        {
            Assert.Equal(wind.At(t), new Wind(80f, 1.3f).At(t));
            Assert.InRange(wind.At(t), -80f, 80f);
        }
    }

    [Fact]
    public void A_hill_rises_along_its_ramp()
    {
        var hill = Terrain.Hill(100f);

        Assert.Equal(0f, hill.HeightAt(0f));
        Assert.Equal(50f, hill.HeightAt(Battlefield.FortressLeft - 140f), 2);
        Assert.Equal(100f, hill.HeightAt(Battlefield.FortressLeft));
    }
}
