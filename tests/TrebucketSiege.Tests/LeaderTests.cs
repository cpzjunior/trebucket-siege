using System;
using System.Collections.Generic;
using System.Numerics;
using TrebucketSiege.Core;
using TrebucketSiege.Core.Campaign;
using TrebucketSiege.Core.Units;
using Xunit;

namespace TrebucketSiege.Tests;

public class LeaderTests
{
    private const float Step = 1f / 60f;

    private static readonly IReadOnlyList<Stone> NoStones = Array.Empty<Stone>();

    private static Fortress Build(params string[] map) => FortressLayout.Parse(map, Terrain.Flat).Fortress;

    private static void Run(Leader leader, Fortress fortress, float seconds, Action? check = null)
    {
        for (var i = 0; i < seconds * 60f; i++)
        {
            leader.Update(fortress, Terrain.Flat, NoStones, Step);
            check?.Invoke();
        }
    }

    [Fact]
    public void He_patrols_the_whole_tower_and_never_jumps_or_leaves_it()
    {
        var fortress = Build(".SSSS.", ".SSSS.");
        var leader = new Leader(fortress, 3, 0f);
        var height = leader.Position.Y;
        var (min, max, last) = (float.MaxValue, float.MinValue, leader.Position.X);

        Run(leader, fortress, 30f, () =>
        {
            Assert.True(MathF.Abs(leader.Position.X - last) <= Leader.WalkSpeed * Step + 0.01f);
            Assert.Equal(height, leader.Position.Y);
            last = leader.Position.X;
            min = MathF.Min(min, last);
            max = MathF.Max(max, last);
        });

        Assert.InRange(min, fortress.Left + Fortress.CellSize, fortress.Left + Fortress.CellSize * 1.5f);
        Assert.InRange(max, fortress.Left + Fortress.CellSize * 4.5f, fortress.Left + Fortress.CellSize * 5f);
    }

    [Fact]
    public void He_turns_around_at_a_hole_and_at_a_step()
    {
        // From the middle column he cannot go left (a hole) nor right (a higher block).
        var fortress = Build("..S", "SSS", "SSS");
        var leader = new Leader(fortress, 3, 0f);
        fortress.Damage(fortress.At(0, 1)!, 1000f);

        Run(leader, fortress, 20f, () => Assert.Equal(1, fortress.ColumnAt(leader.Position.X)));

        Assert.Equal(3, leader.Armor);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    [InlineData(6, 5)]
    public void A_fall_costs_a_point_per_block_after_the_first(int blocks, int damage)
    {
        var map = new string[blocks];
        Array.Fill(map, "S");
        var fortress = Build(map);
        var leader = new Leader(fortress, 9, 0f);
        for (var row = 0; row < blocks; row++)
        {
            fortress.Damage(fortress.At(0, row)!, 1000f);
        }

        Run(leader, fortress, 3f);

        Assert.Equal(9 - damage, leader.Armor);
        Assert.Equal(0f, leader.Position.Y, 2);
        Assert.Equal(0f, leader.FallSpeed);
    }

    [Fact]
    public void A_second_hit_does_not_count_while_he_is_down()
    {
        var fortress = Build("SSS");
        var leader = new Leader(fortress, 3, 0f);

        Assert.True(leader.TakeHit());
        Assert.False(leader.TakeHit());
        var x = leader.Position.X;
        Run(leader, fortress, Leader.DownSeconds - 0.1f);
        Assert.Equal(x, leader.Position.X);
        Run(leader, fortress, 0.2f);

        Assert.True(leader.TakeHit());
        Assert.Equal(1, leader.Armor);
    }

    [Theory]
    [InlineData(-20f)]
    [InlineData(20f)]
    public void He_runs_away_from_where_the_stone_will_land(float offset)
    {
        var fortress = Build("SSSS");
        var leader = new Leader(fortress, 3, 0.5f);
        var start = leader.Position.X;
        var stone = new Stone(leader.Body + new Vector2(offset, 200f), new Vector2(0f, -400f), fromPlayer: true);

        leader.Update(fortress, Terrain.Flat, new[] { stone }, Step);

        Assert.True(leader.IsRunning);
        Assert.Equal(-MathF.Sign(offset), MathF.Sign(leader.Position.X - start));
    }

    [Fact]
    public void The_guard_does_not_dodge()
    {
        var fortress = Build("SSSS");
        var leader = new Leader(fortress, 2, 0f);
        var stone = new Stone(leader.Body + new Vector2(10f, 60f), new Vector2(0f, -400f), fromPlayer: true);

        leader.Update(fortress, Terrain.Flat, new[] { stone }, Step);

        Assert.False(leader.IsRunning);
        Assert.Equal(0f, BattleCatalog.All[0].Rules.LeaderDodgeSeconds);
        Assert.True(BattleCatalog.All[2].Rules.LeaderDodgeSeconds > 0f);
    }
}
