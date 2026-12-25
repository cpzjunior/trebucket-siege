using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TrebucketSiege.Core;
using TrebucketSiege.Core.Campaign;
using TrebucketSiege.Core.Controllers;
using TrebucketSiege.Core.Events;
using TrebucketSiege.Core.Units;
using Xunit;

namespace TrebucketSiege.Tests;

public class TrebuchetTests
{
    private const float Step = 1f / 60f;

    private static readonly MachineCommand Hold = new(Charge: true);

    private static Trebuchet NewMachine() => new(500f, 1, 100f);

    private static void Run(Trebuchet machine, MachineCommand command, float seconds)
    {
        for (var i = 0; i < seconds * 60f; i++)
        {
            machine.Update(command, Terrain.Flat, Step);
        }
    }

    [Fact]
    public void Releasing_the_charge_fires_and_starts_the_reload()
    {
        var machine = NewMachine();
        Run(machine, Hold, 0.8f);
        var charge = machine.Charge;

        var shot = machine.Update(default, Terrain.Flat, Step);

        Assert.NotNull(shot);
        Assert.InRange(charge, 0.45f, 0.55f);
        Assert.Equal(Trebuchet.SpeedOf(charge), shot.Value.Velocity.Length(), 1);
        Assert.Equal(charge, machine.LastCharge);
        Assert.False(machine.IsReady);
    }

    [Fact]
    public void A_canceled_charge_keeps_the_stone_and_needs_a_new_press()
    {
        var machine = NewMachine();
        Run(machine, Hold, 0.8f);

        Assert.Null(machine.Update(new MachineCommand(Charge: true, CancelCharge: true), Terrain.Flat, Step));
        Assert.False(machine.IsCharging);
        Assert.Null(machine.LastCharge);
        Assert.True(machine.IsReady);

        // Still holding: nothing starts. Releasing: nothing fires. Pressing again: it charges.
        Run(machine, Hold, 0.5f);
        Assert.False(machine.IsCharging);
        Assert.Null(machine.Update(default, Terrain.Flat, Step));
        Run(machine, Hold, 0.5f);
        Assert.True(machine.IsCharging);
    }

    [Fact]
    public void Cannot_charge_while_reloading()
    {
        var machine = NewMachine();
        Run(machine, Hold, 0.5f);
        machine.Update(default, Terrain.Flat, Step);

        Run(machine, Hold, 1f);

        Assert.False(machine.IsCharging);
    }

    [Fact]
    public void Charging_and_shielding_pin_the_machine_down()
    {
        var machine = NewMachine();
        Run(machine, new MachineCommand(Move: 1f), 1f);
        Assert.InRange(machine.X, 590f, 600f);

        var x = machine.X;
        Run(machine, new MachineCommand(Charge: true), 0.1f);
        Run(machine, new MachineCommand(Move: 1f, Charge: true), 0.5f);
        Assert.Equal(x, machine.X);

        machine.Update(new MachineCommand(ToggleShield: true), Terrain.Flat, Step);
        Run(machine, new MachineCommand(Move: 1f), 0.5f);
        Assert.Equal(x, machine.X);
        Assert.True(machine.ShieldUp);
        Assert.False(machine.IsCharging);
    }

    [Fact]
    public void Machines_stay_inside_the_siege_area()
    {
        var machine = NewMachine();

        Run(machine, new MachineCommand(Move: 50f), 30f);
        Assert.Equal(Battlefield.SiegeRight, machine.X);
        Run(machine, new MachineCommand(Move: -50f), 30f);
        Assert.Equal(Battlefield.SiegeLeft, machine.X);
    }

    [Fact]
    public void Aim_turns_at_a_limited_speed_and_within_limits()
    {
        var machine = NewMachine();

        machine.Update(new MachineCommand(AimAngle: 500f), Terrain.Flat, Step);
        Assert.InRange(machine.Angle, 45f, 46f);
        Run(machine, new MachineCommand(AimAngle: 500f), 3f);

        Assert.Equal(Trebuchet.MaxAngle, machine.Angle);
    }

    [Fact]
    public void Shield_absorbs_first_and_the_rest_goes_through()
    {
        var machine = NewMachine();
        machine.Update(new MachineCommand(ToggleShield: true), Terrain.Flat, Step);

        var outcome = machine.TakeHit(Trebuchet.MaxShield + 10f);

        Assert.Equal(Trebuchet.MaxShield, outcome.Absorbed);
        Assert.Equal(10f, outcome.Dealt);
        Assert.Equal(90f, machine.Health);
        Assert.False(machine.ShieldUp);

        // A broken shield needs repairs before going up again.
        machine.Update(new MachineCommand(ToggleShield: true), Terrain.Flat, Step);
        Assert.False(machine.ShieldUp);
        Run(machine, default, Trebuchet.MinShieldToRaise / Trebuchet.ShieldRepairPerSecond + 1f);
        machine.Update(new MachineCommand(ToggleShield: true), Terrain.Flat, Step);
        Assert.True(machine.ShieldUp);
    }

    [Fact]
    public void A_sabotaged_machine_ignores_orders_for_a_while()
    {
        var machine = NewMachine();
        machine.Sabotage(2f);

        Run(machine, new MachineCommand(Move: 1f), 1f);
        Assert.Equal(500f, machine.X);
        Run(machine, new MachineCommand(Move: 1f), 2f);

        Assert.True(machine.X > 500f);
    }
}

public class BattleTests
{
    private const float Step = 1f / 60f;

    /// <summary>Runs a battle and records its events.</summary>
    private sealed class Field
    {
        public Field(BattleRules rules, params string[] map)
        {
            void Record<T>() => Events.Subscribe<T>(e => Log.Add(e!));
            Record<MachineHit>();
            Record<MachineSabotaged>();
            Record<KnightRepelled>();
            Record<EnemyDefeated>();
            Record<KeepFell>();
            Record<RivalAiming>();
            Record<BattleEnded>();
            Record<StoneFired>();
            Battle = new Battle(new BattleDefinition(FortressId.Palisade, 1, Terrain.Flat, rules, map), rules, 7, Events);
            Run(Battle.ReadySeconds + 0.1f);
            Assert.Equal(BattlePhase.Fighting, Battle.Phase);
        }

        public EventBus Events { get; } = new();

        public List<object> Log { get; } = new();

        public Battle Battle { get; }

        public int Count<T>() => Log.OfType<T>().Count();

        public void Run(float seconds, SiegeCommand command = default)
        {
            for (var i = 0; i < seconds * 60f; i++)
            {
                Battle.Update(Step, command);
            }
        }

        public bool RunUntil(Func<bool> condition, float limit = 120f, SiegeCommand command = default)
        {
            for (var i = 0; i < limit * 60f && !condition(); i++)
            {
                Battle.Update(Step, command);
            }

            return condition();
        }
    }

    private static BattleRules Quiet { get; } = new() { ArcherReloadSeconds = 10_000f, DeadlineSeconds = 1000f };

    /// <summary>A bare tower far away, so that nothing else interferes.</summary>
    private static readonly string[] Tower = { "...S", "...S", "...S" };

    [Fact]
    public void An_archer_dies_when_the_wall_under_him_falls()
    {
        var field = new Field(Quiet, "a..S", "w..S", "w..S");
        var fortress = field.Battle.Fortress;

        fortress.Damage(fortress.At(0, 1)!, 1000f);
        fortress.Damage(fortress.At(0, 0)!, 1000f);
        field.Run(2f);

        Assert.Empty(field.Battle.Archers);
        Assert.Equal(1, field.Count<EnemyDefeated>());
    }

    [Fact]
    public void An_archer_survives_a_fall_of_one_block()
    {
        var field = new Field(Quiet, "a..S", "w..S");
        var fortress = field.Battle.Fortress;

        fortress.Damage(fortress.At(0, 0)!, 1000f);
        field.Run(2f);

        Assert.Single(field.Battle.Archers);
        Assert.InRange(field.Battle.Archers[0].Position.Y, -5f, 1f);
    }

    [Fact]
    public void Arrows_reach_and_damage_a_machine_in_range()
    {
        var field = new Field(new BattleRules { ArcherReloadSeconds = 1f, ArcherError = 0f }, "a..S", "s..S", "s..S");
        field.Battle.Selected.X = 1100f;

        Assert.True(field.RunUntil(() => field.Count<MachineHit>() > 0, 15f));
        Assert.True(field.Battle.Selected.Health < 100f);
    }

    [Fact]
    public void A_knight_sabotages_a_machine_without_shield()
    {
        var field = new Field(Quiet with { Knights = 1, KnightIntervalSeconds = 1f }, Tower);

        Assert.True(field.RunUntil(() => field.Count<MachineSabotaged>() == 1, 30f));
        Assert.True(field.Battle.Selected.IsSabotaged);

        // He goes home afterwards instead of finishing the machine.
        Assert.True(field.RunUntil(() => field.Battle.Knights.Count == 0, 30f));
        Assert.Equal(1, field.Count<MachineSabotaged>());
    }

    [Fact]
    public void A_raised_shield_repels_a_knight()
    {
        var field = new Field(Quiet with { Knights = 1, KnightIntervalSeconds = 1f }, Tower);
        field.Battle.Update(Step, new SiegeCommand(new MachineCommand(ToggleShield: true)));

        Assert.True(field.RunUntil(() => field.Count<KnightRepelled>() == 1, 30f));

        Assert.Equal(0, field.Count<MachineSabotaged>());
        Assert.Equal(100f, field.Battle.Selected.Health);
        Assert.True(field.Battle.Selected.Shield < Trebuchet.MaxShield);
    }

    [Fact]
    public void A_rival_warns_before_shooting_and_misses_who_moves_away()
    {
        string[] map = { "S.....", "S...r." };
        var rules = Quiet with { RivalPauseSeconds = 0.5f, RivalError = 0f };

        var still = new Field(rules, map);
        Assert.True(still.RunUntil(() => still.Count<MachineHit>() > 0, 20f));
        Assert.IsType<RivalAiming>(still.Log.First(e => e is RivalAiming or StoneFired));

        var moving = new Field(rules, map);
        moving.RunUntil(() => moving.Count<RivalAiming>() == 1, 20f);
        moving.RunUntil(() => moving.Battle.Stones.Count == 1, 20f, new SiegeCommand(new MachineCommand(Move: 1f)));
        moving.RunUntil(() => moving.Battle.Stones.Count == 0, 20f, new SiegeCommand(new MachineCommand(Move: 1f)));
        Assert.Equal(0, moving.Count<MachineHit>());
    }

    [Fact]
    public void Switching_machines_never_fires_a_shot()
    {
        var field = new Field(Quiet with { Machines = 2 }, Tower);
        field.Run(0.5f, new SiegeCommand(new MachineCommand(Charge: true)));

        field.Battle.Update(Step, new SiegeCommand(default, SelectNext: true));
        field.Run(0.5f);

        Assert.Equal(1, field.Battle.SelectedIndex);
        Assert.Equal(0, field.Count<StoneFired>());
        Assert.False(field.Battle.Machines[0].IsCharging);
    }

    [Fact]
    public void Canceling_before_the_button_is_released_never_fires()
    {
        // What the scene does when the player pauses or leaves the window in the middle of a charge.
        var field = new Field(Quiet, Tower);
        field.Run(0.5f, new SiegeCommand(new MachineCommand(Charge: true)));
        Assert.True(field.Battle.Selected.IsCharging);

        field.Battle.Selected.CancelCharge();
        field.Run(0.5f);

        Assert.Equal(0, field.Count<StoneFired>());
        Assert.True(field.Battle.Selected.IsReady);
    }

    [Fact]
    public void A_destroyed_machine_hands_over_to_the_next()
    {
        var field = new Field(Quiet with { Machines = 2 }, Tower);

        field.Battle.Selected.TakeHit(1000f);
        field.Run(0.1f);

        Assert.Equal(1, field.Battle.SelectedIndex);
        Assert.Equal(BattlePhase.Fighting, field.Battle.Phase);
    }

    [Fact]
    public void Victory_needs_the_leader_and_the_garrison()
    {
        var field = new Field(Quiet with { LeaderArmor = 1 }, "a..S", "s..S");

        Assert.True(field.Battle.Leader.TakeHit());
        field.Run(0.5f);
        Assert.Null(field.Battle.Result);

        field.Battle.Archers[0].IsAlive = false;
        field.Run(0.1f);

        Assert.Equal(BattleOutcome.Victory, field.Battle.Result!.Outcome);
    }

    [Fact]
    public void The_fall_of_the_tower_wins_only_if_it_defeats_the_leader()
    {
        // Two blocks high: the fall costs one point of three. Five blocks high: four points.
        var low = new Field(Quiet, "...S", "...S");
        low.Battle.Fortress.Damage(low.Battle.Fortress.At(3, 0)!, 1000f);
        low.Battle.Fortress.Damage(low.Battle.Fortress.At(3, 1)!, 1000f);
        low.Run(2f);
        Assert.Equal(1, low.Count<KeepFell>());
        Assert.Equal(2, low.Battle.Leader.Armor);
        Assert.Null(low.Battle.Result);

        var high = new Field(Quiet, "...S", "...S", "...S", "...S", "...S");
        foreach (var block in high.Battle.Fortress.Blocks.ToList())
        {
            high.Battle.Fortress.Damage(block, 1000f);
        }

        high.Run(2f);
        Assert.Equal(BattleOutcome.Victory, high.Battle.Result!.Outcome);
        Assert.Contains(high.Log.OfType<EnemyDefeated>(), defeated => defeated.Kind == EnemyKind.Leader);
    }

    [Fact]
    public void Knights_go_home_when_the_leader_surrenders()
    {
        var field = new Field(Quiet with { LeaderArmor = 1, Knights = 3, KnightIntervalSeconds = 1f }, "a..S", "s..S");
        Assert.True(field.RunUntil(() => field.Battle.Knights.Count == 2, 10f));

        field.Battle.Leader.TakeHit();

        Assert.True(field.RunUntil(() => field.Battle.Knights.Count == 0, 20f));
        Assert.Equal(1, field.Battle.KnightsWaiting);
    }

    [Fact]
    public void Losing_every_machine_or_the_deadline_is_a_defeat()
    {
        var lost = new Field(Quiet, Tower);
        lost.Battle.Selected.TakeHit(1000f);
        lost.Run(0.1f);
        Assert.Equal(BattleOutcome.MachinesLost, lost.Battle.Result!.Outcome);

        var late = new Field(Quiet with { DeadlineSeconds = 2f }, Tower);
        late.Run(3f);
        Assert.Equal(BattleOutcome.DeadlineMissed, late.Battle.Result!.Outcome);
        Assert.Equal(1, late.Count<BattleEnded>());
    }

    [Fact]
    public void The_same_seed_and_commands_replay_the_same_battle()
    {
        Assert.Equal(Simulation.Run(BattleCatalog.All[^1], EngineerProfile.Medium, 42), Simulation.Run(BattleCatalog.All[^1], EngineerProfile.Medium, 42));
    }

    [Fact]
    public void A_full_power_stone_never_jumps_over_a_wall()
    {
        // The wall is thin, tall and right in the way.
        var map = Enumerable.Repeat("s..S", 10).ToArray();
        for (var angle = 25f; angle <= 40f; angle += 5f)
        {
            var field = new Field(Quiet, map);
            field.Battle.Selected.X = 1300f;
            field.Battle.Selected.Angle = angle;
            var before = field.Battle.Fortress.Blocks.Where(b => !b.IsKeep).Sum(b => b.Health);

            field.Run(2f, new SiegeCommand(new MachineCommand(Charge: true)));
            field.Run(4f);

            Assert.True(field.Battle.Fortress.Blocks.Where(b => !b.IsKeep).Sum(b => b.Health) < before, $"angle {angle}");
        }
    }
}

/// <summary>Plays whole battles without a window.</summary>
public static class Simulation
{
    /// <summary>Plays one battle to the end.</summary>
    public static BattleResult Run(BattleDefinition definition, EngineerProfile profile, int seed)
    {
        var battle = new Battle(definition, definition.Rules, seed, new EventBus());
        var engineer = new AutoEngineer(profile, new Random(seed + 9999));
        while (battle.Result is null)
        {
            battle.Update(1f / 60f, engineer.GetCommand(battle, 1f / 60f));
        }

        return battle.Result;
    }

    /// <summary>Share of victories over many seeds, from 0 to 1.</summary>
    public static float WinRate(BattleDefinition definition, EngineerProfile profile, int battles) =>
        Enumerable.Range(0, battles).AsParallel().Count(seed => Run(definition, profile, seed).IsVictory) / (float)battles;
}

public class BalanceTests
{
    // Wide limits: they catch a change that ruins the balance, not a small shift.
    private const int Battles = 60;

    [Fact]
    public void The_first_fortress_is_really_easy()
    {
        Assert.True(Simulation.WinRate(BattleCatalog.All[0], EngineerProfile.Weak, Battles) >= 0.95f);
        Assert.True(Simulation.WinRate(BattleCatalog.All[1], EngineerProfile.Weak, Battles) >= 0.95f);
    }

    [Fact]
    public void The_last_battle_is_hard_but_possible()
    {
        Assert.True(Simulation.WinRate(BattleCatalog.All[^1], EngineerProfile.Weak, Battles) <= 0.5f);
        Assert.InRange(Simulation.WinRate(BattleCatalog.All[^1], EngineerProfile.Medium, Battles), 0.2f, 0.85f);
        Assert.True(Simulation.WinRate(BattleCatalog.All[^1], EngineerProfile.Strong, Battles) >= 0.6f);
    }

    [Fact]
    public void No_battle_is_won_with_a_single_shot()
    {
        // Chain collapses are fun, but one lucky stone should not decide a siege. The engineer always
        // shoots at the same angle; a perfect low shot can still win the first battle at once.
        foreach (var battle in BattleCatalog.All)
        {
            var fewest = Enumerable.Range(0, Battles).AsParallel()
                .Select(seed => Simulation.Run(battle, EngineerProfile.Strong, seed))
                .Where(result => result.IsVictory)
                .Min(result => result.StonesFired);
            Assert.True(fewest >= 2, $"{battle.Id} was won with {fewest} stones");
        }
    }
}
