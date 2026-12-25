using System;
using System.Linq;
using System.Numerics;
using TrebucketSiege.Core.Units;

namespace TrebucketSiege.Core.Controllers;

/// <summary>How well an <see cref="AutoEngineer"/> plays.</summary>
/// <param name="Name">Name used in the balance reports.</param>
/// <param name="FirstError">Relative error of the first shot (0.1 = up to 10% too strong or weak).</param>
/// <param name="BestError">Error left after learning from many shots.</param>
/// <param name="Learning">Factor applied to the error after each shot (lower learns faster).</param>
/// <param name="ThinkSeconds">Pause before each shot.</param>
/// <param name="ShieldSkill">Chance of raising the shield in time against a knight.</param>
/// <param name="DodgeSkill">Chance of moving away from the mark of a rival.</param>
public sealed record EngineerProfile(
    string Name,
    float FirstError,
    float BestError,
    float Learning,
    float ThinkSeconds,
    float ShieldSkill,
    float DodgeSkill)
{
    /// <summary>Someone who is holding the controls for the first time.</summary>
    public static EngineerProfile Weak { get; } = new("weak", 0.30f, 0.11f, 0.9f, 2.6f, 0.25f, 0.2f);

    /// <summary>Someone who has played a few battles.</summary>
    public static EngineerProfile Medium { get; } = new("medium", 0.18f, 0.055f, 0.8f, 1.5f, 0.6f, 0.55f);

    /// <summary>Someone who knows the game well.</summary>
    public static EngineerProfile Strong { get; } = new("strong", 0.10f, 0.03f, 0.7f, 0.7f, 0.9f, 0.9f);
}

/// <summary>
/// Plays the player's side by itself. It exists to balance the campaign: hundreds of simulated
/// battles tell how hard each one is, far faster than any person could.
/// </summary>
public sealed class AutoEngineer : ISiegeController
{
    private const float ShotAngle = 48f;
    private const float DangerDistance = 170f;

    private readonly EngineerProfile _profile;
    private readonly Random _random;
    private float _error;
    private float _think;
    private float _wantedCharge = -1f;
    private float? _dangerX;
    private bool _dodging;
    private bool _dodgeDecided;
    private bool _shieldDecided;
    private bool _willShield;
    private int _dodgeDirection = 1;

    /// <summary>Creates an engineer.</summary>
    /// <param name="profile">How well it plays.</param>
    /// <param name="random">Source of its mistakes.</param>
    public AutoEngineer(EngineerProfile profile, Random random)
    {
        _profile = profile;
        _random = random;
        _error = profile.FirstError;
        _think = profile.ThinkSeconds;
    }

    /// <inheritdoc />
    public SiegeCommand GetCommand(IBattleView battle, float seconds)
    {
        var machine = battle.Selected;
        if (DefendFromKnights(battle, machine) is { } defense)
        {
            return defense;
        }

        if (DodgeRivals(battle, machine) is { } dodge)
        {
            return dodge;
        }

        if (machine.IsCharging)
        {
            // Not charging any more is what fires the stone.
            return machine.Charge >= _wantedCharge
                ? new SiegeCommand(new MachineCommand())
                : new SiegeCommand(new MachineCommand(Charge: true));
        }

        if (!machine.IsReady)
        {
            // Another machine may be ready to shoot meanwhile.
            var ready = Enumerable.Range(0, battle.Machines.Count).FirstOrDefault(i => battle.Machines[i].IsReady, -1);
            return ready >= 0 ? new SiegeCommand(default, ready) : default;
        }

        _think -= seconds;
        if (_think > 0f)
        {
            return new SiegeCommand(new MachineCommand(AimAngle: ShotAngle));
        }

        _think = _profile.ThinkSeconds * (0.7f + 0.6f * Next());
        PlanShot(battle, machine);
        return new SiegeCommand(new MachineCommand(Charge: true));
    }

    /// <summary>Chooses a target and the power for it, with an error that shrinks with practice.</summary>
    private void PlanShot(IBattleView battle, Trebuchet machine)
    {
        var from = machine.ReleasePoint(battle.Terrain);
        var speed = Ballistics.SolveSpeed(from, PickTarget(battle), machine.Angle, battle.WindNow) ?? Trebuchet.MaxShotSpeed;

        // Two random numbers added: small mistakes are more common than big ones.
        speed *= 1f + (Next() + Next() - 1f) * _error;
        _error = MathF.Max(_profile.BestError, _error * _profile.Learning);
        _wantedCharge = Math.Clamp(Trebuchet.ChargeFor(speed), 0f, 1f);
    }

    /// <summary>The tower that carries the leader first, then the leader himself, then whoever is left.</summary>
    private Vector2 PickTarget(IBattleView battle)
    {
        var fortress = battle.Fortress;
        var keep = fortress.Blocks.Where(block => block.IsKeep).ToList();
        if (battle.Leader.IsAlive && !fortress.KeepHasFallen && keep.Count > 0)
        {
            var block = keep[_random.Next(keep.Count)];
            return fortress.CenterOf(block.Column, block.Row);
        }

        if (battle.Leader.IsAlive)
        {
            return battle.Leader.Body;
        }

        if (battle.Archers.Count > 0)
        {
            return battle.Archers[0].Position;
        }

        var rival = battle.Rivals.FirstOrDefault(r => r.IsAlive);
        return rival is null
            ? fortress.CenterOf(fortress.Columns / 2, 0)
            : new Vector2(rival.X, battle.Terrain.HeightAt(rival.X) + 30f);
    }

    /// <summary>Raises the shield of a threatened machine and lowers it when the danger is gone.</summary>
    private SiegeCommand? DefendFromKnights(IBattleView battle, Trebuchet machine)
    {
        var threatened = -1;
        for (var i = 0; i < battle.Machines.Count && threatened < 0; i++)
        {
            var candidate = battle.Machines[i];
            if (candidate.IsAlive && !candidate.IsSabotaged
                && battle.Knights.Any(knight => knight.State != KnightState.Leaving && MathF.Abs(knight.X - candidate.X) < DangerDistance))
            {
                threatened = i;
            }
        }

        if (threatened < 0)
        {
            _shieldDecided = false;
            var raised = Enumerable.Range(0, battle.Machines.Count).FirstOrDefault(i => battle.Machines[i].ShieldUp, -1);
            return raised < 0 ? null : new SiegeCommand(new MachineCommand(ToggleShield: true), raised);
        }

        if (!_shieldDecided)
        {
            _shieldDecided = true;
            _willShield = Next() < _profile.ShieldSkill;
        }

        var target = battle.Machines[threatened];
        if (!_willShield || target.ShieldUp || target.Shield < Trebuchet.MinShieldToRaise)
        {
            return target.ShieldUp && target == machine ? default(SiegeCommand) : null;
        }

        return new SiegeCommand(new MachineCommand(ToggleShield: true), threatened);
    }

    /// <summary>Moves away while a rival aims at the selected machine.</summary>
    private SiegeCommand? DodgeRivals(IBattleView battle, Trebuchet machine)
    {
        // The mark disappears when the rival fires, but the stone is still on its way there.
        var marks = battle.RivalTargets;
        if (marks.Count > 0)
        {
            _dangerX = marks[0].X;
        }
        else if (!battle.Stones.Any(stone => !stone.FromPlayer))
        {
            _dangerX = null;
        }

        if (_dangerX is not { } danger)
        {
            _dodgeDecided = false;
            return null;
        }

        if (!_dodgeDecided)
        {
            _dodgeDecided = true;
            _dodging = Next() < _profile.DodgeSkill;
            _dodgeDirection = machine.X > 900f ? -1 : 1;
        }

        return _dodging && MathF.Abs(danger - machine.X) < DangerDistance && !machine.ShieldUp && !machine.IsSabotaged
            ? new SiegeCommand(new MachineCommand(Move: _dodgeDirection, CancelCharge: true))
            : null;
    }

    /// <summary>Random number from 0 to 1.</summary>
    private float Next() => (float)_random.NextDouble();
}
