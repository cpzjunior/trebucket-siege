using System;
using System.Linq;
using System.Numerics;
using TrebucketSiege.Core;
using TrebucketSiege.Core.Campaign;
using Xunit;

namespace TrebucketSiege.Tests;

public class FortressTests
{
    private static Fortress Build(params string[] map) => FortressLayout.Parse(map, Terrain.Flat).Fortress;

    private static void Break(Fortress fortress, int column, int row) =>
        Assert.True(fortress.Damage(fortress.At(column, row)!, 10_000f));

    [Fact]
    public void A_column_falls_when_its_base_breaks()
    {
        var fortress = Build("s", "s", "s");

        Break(fortress, 0, 0);
        var loose = fortress.DetachUnsupported(Vector2.Zero);

        Assert.Equal(2, loose.Count);
        Assert.Empty(fortress.Blocks);
    }

    [Fact]
    public void A_neighbor_column_holds_an_undermined_one()
    {
        var fortress = Build("ss", "ss");

        Break(fortress, 0, 0);

        Assert.Empty(fortress.DetachUnsupported(Vector2.Zero));
    }

    [Fact]
    public void Blocks_hang_only_up_to_the_overhang_limit()
    {
        // The base holds the first column; the fourth block is three steps away from it.
        var fortress = Build("ssss", "s...");

        var loose = fortress.DetachUnsupported(Vector2.Zero);

        Assert.Equal(new[] { 3 }, loose.Select(block => block.Source.Column));
    }

    [Fact]
    public void Falling_blocks_land_on_what_is_below()
    {
        var fortress = Build("ssss", "s...", "s..s");
        fortress.DetachUnsupported(Vector2.Zero);

        Block? landing = null;
        for (var i = 0; i < 120 && fortress.Falling.Count > 0; i++)
        {
            foreach (var crash in fortress.UpdateFalling(Terrain.Flat, 1f / 60f))
            {
                landing = crash.Landing;
            }
        }

        Assert.Empty(fortress.Falling);
        Assert.Same(fortress.At(3, 0), landing);
    }

    [Fact]
    public void The_keep_falls_before_its_last_block()
    {
        var fortress = Build("SS", "SS", "SS");
        Assert.Equal(1f, fortress.KeepRatio);

        Break(fortress, 0, 2);
        Break(fortress, 1, 2);
        Break(fortress, 0, 1);
        Assert.False(fortress.KeepHasFallen);
        Break(fortress, 1, 1);

        Assert.True(fortress.KeepHasFallen);
    }

    [Fact]
    public void Touching_finds_the_closest_block()
    {
        var fortress = Build("ss");
        var center = fortress.CenterOf(1, 0) - new Vector2(4f, 0f);

        Assert.Equal(1, fortress.FindTouching(center, 14f)!.Column);
        Assert.Null(fortress.FindTouching(new Vector2(fortress.Left - 40f, 10f), 14f));
    }

    [Fact]
    public void Broken_maps_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => Build("ss", "s"));
        Assert.Throws<ArgumentException>(() => Build("sx"));
    }
}

public class BattleCatalogTests
{
    [Fact]
    public void Every_fortress_stands_by_itself()
    {
        foreach (var battle in BattleCatalog.All)
        {
            var layout = FortressLayout.Parse(battle.Map, battle.Terrain);

            Assert.True(layout.Fortress.DetachUnsupported(Vector2.Zero).Count == 0, $"{battle.Id} collapses alone");
            Assert.True(layout.Fortress.KeepRatio > 0f, $"{battle.Id} has no keep");
            Assert.True(layout.Fortress.Right < Battlefield.Width, $"{battle.Id} does not fit");
            Assert.All(layout.ArcherPositions, feet => Assert.NotNull(
                layout.Fortress.At(layout.Fortress.ColumnAt(feet.X), layout.Fortress.RowAt(feet.Y - 1f))));
        }
    }

    [Fact]
    public void Every_fortress_has_two_battles_in_order()
    {
        var expected = Enum.GetValues<FortressId>().SelectMany(id => new[] { (id, 1), (id, 2) });

        Assert.Equal(expected, BattleCatalog.All.Select(battle => (battle.Fortress, battle.Number)));
    }

    [Fact]
    public void Harder_difficulties_press_harder()
    {
        var rules = new BattleRules();
        var easy = Difficulties.Apply(rules, Difficulty.Easy);
        var hard = Difficulties.Apply(rules, Difficulty.Hard);

        Assert.Equal(rules, Difficulties.Apply(rules, Difficulty.Normal));
        Assert.True(easy.DeadlineSeconds > hard.DeadlineSeconds);
        Assert.True(easy.ArcherError > hard.ArcherError);
        Assert.True(easy.RivalPauseSeconds > hard.RivalPauseSeconds);
    }
}

public class CampaignProgressTests
{
    [Fact]
    public void Only_the_next_battle_is_unlocked()
    {
        var progress = new CampaignProgress();
        Assert.True(progress.IsUnlocked(0));
        Assert.False(progress.IsUnlocked(1));

        progress.RecordVictory(0, 50f);

        Assert.True(progress.IsUnlocked(1));
        Assert.False(progress.IsUnlocked(2));
    }

    [Fact]
    public void Only_better_times_are_kept()
    {
        var progress = new CampaignProgress();

        Assert.True(progress.RecordVictory(0, 50f));
        Assert.False(progress.RecordVictory(0, 60f));
        Assert.True(progress.RecordVictory(0, 40f));
        Assert.False(progress.RecordVictory(5, 40f));

        Assert.Equal(40f, progress.BestOf(0));
        Assert.Equal(1, progress.BattlesWon);
    }

    [Fact]
    public void Broken_saves_are_repaired()
    {
        var progress = new CampaignProgress { BestSeconds = Enumerable.Repeat(-5f, 50).ToList() };

        progress.Sanitize();

        Assert.Equal(BattleCatalog.All.Count, progress.BattlesWon);
        Assert.True(progress.IsComplete);
        Assert.Equal(1f, progress.BestOf(0));
    }
}
