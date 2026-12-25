using System;
using System.Linq;
using System.Numerics;
using TrebucketSiege.Core.Units;

namespace TrebucketSiege.Core.Controllers;

/// <summary>
/// Commands one rival trebuchet. It aims at where a machine <i>is</i> when it starts to charge,
/// not where it will be: the charge is the warning, and moving is the answer.
/// </summary>
public sealed class RivalGunner
{
    /// <summary>Elevation of every rival shot: steep enough to clear the fortress.</summary>
    public const float ShotAngle = 60f;

    private readonly Random _random;
    private readonly BattleRules _rules;
    private float _pause;
    private float _wantedCharge;

    /// <summary>Creates a gunner.</summary>
    /// <param name="random">Random numbers of the battle.</param>
    /// <param name="rules">Rules of the battle.</param>
    public RivalGunner(Random random, BattleRules rules)
    {
        _random = random;
        _rules = rules;
        _pause = rules.RivalPauseSeconds * (1f + Next());
    }

    /// <summary>Where it is aiming, or null between shots.</summary>
    public Vector2? Target { get; private set; }

    /// <summary>Decides what the rival machine does in the next step.</summary>
    /// <param name="battle">Read-only view of the battle.</param>
    /// <param name="machine">The rival machine.</param>
    /// <param name="seconds">Length of the step.</param>
    public MachineCommand GetCommand(IBattleView battle, Trebuchet machine, float seconds)
    {
        if (Target is null)
        {
            _pause -= seconds;
            if (_pause > 0f || !machine.IsReady || !TryAim(battle, machine))
            {
                return new MachineCommand(AimAngle: ShotAngle);
            }
        }

        if (machine.IsCharging && machine.Charge >= _wantedCharge)
        {
            Target = null;
            _pause = _rules.RivalPauseSeconds * (0.7f + 0.6f * Next());
            return default;
        }

        return new MachineCommand(AimAngle: ShotAngle, Charge: true);
    }

    /// <summary>Picks a machine in range and works out the power that reaches it.</summary>
    private bool TryAim(IBattleView battle, Trebuchet machine)
    {
        var from = machine.ReleasePoint(battle.Terrain);
        var targets = battle.Machines.Where(target => target.IsAlive).ToList();
        if (targets.Count == 0)
        {
            return false;
        }

        var chosen = targets[_random.Next(targets.Count)];
        var aim = new Vector2(chosen.X, battle.Terrain.HeightAt(chosen.X));
        var error = (Next() * 2f - 1f) * _rules.RivalError;
        var speed = Ballistics.SolveSpeed(from, aim + new Vector2(error, 0f), ShotAngle, battle.WindNow);
        if (speed is null || speed > Trebuchet.MaxShotSpeed)
        {
            // Out of range: the far end of the field is safe from rivals, but also far from the walls.
            _pause = 1f;
            return false;
        }

        _wantedCharge = Math.Clamp(Trebuchet.ChargeFor(speed.Value), 0.01f, 1f);
        Target = aim;
        return true;
    }

    /// <summary>Random number from 0 to 1.</summary>
    private float Next() => (float)_random.NextDouble();
}
