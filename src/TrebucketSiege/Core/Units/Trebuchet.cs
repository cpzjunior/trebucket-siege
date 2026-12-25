using System;
using System.Numerics;

namespace TrebucketSiege.Core.Units;

/// <summary>What a controller wants one trebuchet to do during one step.</summary>
/// <param name="Move">-1 (left) to 1 (right).</param>
/// <param name="AimAngle">Elevation to turn to, in degrees, or null to keep the current one.</param>
/// <param name="Charge">True while the counterweight is being raised. Releasing it fires.</param>
/// <param name="ToggleShield">True on the step the shield must go up or down.</param>
/// <param name="CancelCharge">True to lower the counterweight without firing. A new charge needs a new press.</param>
public readonly record struct MachineCommand(
    float Move = 0f,
    float? AimAngle = null,
    bool Charge = false,
    bool ToggleShield = false,
    bool CancelCharge = false);

/// <summary>How a hit was split between the shield and the machine.</summary>
/// <param name="Absorbed">Damage taken by the shield.</param>
/// <param name="Dealt">Damage taken by the machine.</param>
public readonly record struct HitOutcome(float Absorbed, float Dealt);

/// <summary>
/// A mobile trebuchet. The player's machines and the rivals' are the same class with the same
/// limits: only the direction and the controller change, so nobody cheats.
/// </summary>
public sealed class Trebuchet
{
    /// <summary>Lowest elevation, in degrees.</summary>
    public const float MinAngle = 20f;

    /// <summary>Highest elevation, in degrees.</summary>
    public const float MaxAngle = 80f;

    /// <summary>How fast the elevation changes, in degrees/s.</summary>
    public const float AimSpeed = 55f;

    /// <summary>Speed of the weakest shot.</summary>
    public const float MinShotSpeed = 300f;

    /// <summary>Speed of the strongest shot.</summary>
    public const float MaxShotSpeed = 1200f;

    /// <summary>Seconds to go from the weakest to the strongest shot.</summary>
    public const float ChargeSeconds = 1.6f;

    /// <summary>Seconds between a shot and the next charge.</summary>
    public const float ReloadSeconds = 3f;

    /// <summary>Speed over the ground, in units/s.</summary>
    public const float MoveSpeed = 95f;

    /// <summary>Half of the width of the machine.</summary>
    public const float HalfWidth = 46f;

    /// <summary>Height of the frame, for collisions.</summary>
    public const float Height = 92f;

    /// <summary>Height at which the sling releases the stone.</summary>
    public const float ReleaseHeight = 118f;

    /// <summary>Damage a new shield absorbs.</summary>
    public const float MaxShield = 60f;

    /// <summary>Shield repaired per second while it is down.</summary>
    public const float ShieldRepairPerSecond = 2.5f;

    /// <summary>A shield weaker than this cannot be raised.</summary>
    public const float MinShieldToRaise = 15f;

    private bool _mustRelease;

    /// <summary>Creates a machine at rest.</summary>
    /// <param name="x">World X of its center.</param>
    /// <param name="direction">1 if it shoots right, -1 if it shoots left.</param>
    /// <param name="health">Damage it can take.</param>
    public Trebuchet(float x, int direction, float health)
    {
        X = x;
        Direction = direction;
        Health = health;
        MaxHealth = health;
    }

    /// <summary>World X of the center.</summary>
    public float X { get; internal set; }

    /// <summary>1 if it shoots right, -1 if it shoots left.</summary>
    public int Direction { get; }

    /// <summary>Damage it can still take.</summary>
    public float Health { get; internal set; }

    /// <summary>Health when new.</summary>
    public float MaxHealth { get; }

    /// <summary>True while it works.</summary>
    public bool IsAlive => Health > 0f;

    /// <summary>Elevation of the shot, in degrees.</summary>
    public float Angle { get; internal set; } = 45f;

    /// <summary>True while the counterweight is going up.</summary>
    public bool IsCharging { get; private set; }

    /// <summary>Power of the shot being charged, from 0 to 1.</summary>
    public float Charge { get; private set; }

    /// <summary>Power of the last shot, or null before the first. The HUD marks it, so players can correct.</summary>
    public float? LastCharge { get; private set; }

    /// <summary>Seconds until it can charge again.</summary>
    public float ReloadRemaining { get; internal set; }

    /// <summary>True while the shield is up.</summary>
    public bool ShieldUp { get; internal set; }

    /// <summary>Damage the shield can still absorb.</summary>
    public float Shield { get; internal set; } = MaxShield;

    /// <summary>Seconds of sabotage left.</summary>
    public float SabotageRemaining { get; internal set; }

    /// <summary>True while a sabotage keeps it out of action.</summary>
    public bool IsSabotaged => SabotageRemaining > 0f;

    /// <summary>Distance rolled so far, used to turn the wheels.</summary>
    public float Rolled { get; private set; }

    /// <summary>Seconds since the last shot, used to swing the arm.</summary>
    public float SinceShot { get; private set; } = 99f;

    /// <summary>True if it can start to charge right now.</summary>
    public bool IsReady => IsAlive && !IsSabotaged && !ShieldUp && ReloadRemaining <= 0f;

    /// <summary>Launch speed of a power.</summary>
    /// <param name="charge">Power from 0 to 1.</param>
    public static float SpeedOf(float charge) => MinShotSpeed + (MaxShotSpeed - MinShotSpeed) * Math.Clamp(charge, 0f, 1f);

    /// <summary>Power that gives a launch speed. It may be outside 0..1 if the machine cannot reach it.</summary>
    /// <param name="speed">Launch speed.</param>
    public static float ChargeFor(float speed) => (speed - MinShotSpeed) / (MaxShotSpeed - MinShotSpeed);

    /// <summary>Point where the stone leaves the sling.</summary>
    /// <param name="terrain">The ground.</param>
    public Vector2 ReleasePoint(Terrain terrain) => new(X, terrain.HeightAt(X) + ReleaseHeight);

    /// <summary>Applies one step of a command.</summary>
    /// <param name="command">What the controller wants.</param>
    /// <param name="terrain">The ground, to know where the stone leaves from.</param>
    /// <param name="seconds">Length of the step.</param>
    /// <returns>Position and velocity of the stone if it fired in this step.</returns>
    public (Vector2 Position, Vector2 Velocity)? Update(MachineCommand command, Terrain terrain, float seconds)
    {
        SinceShot += seconds;
        if (!IsAlive)
        {
            return null;
        }

        if (!command.Charge)
        {
            _mustRelease = false;
        }

        ReloadRemaining = MathF.Max(0f, ReloadRemaining - seconds);
        if (!ShieldUp)
        {
            Shield = MathF.Min(MaxShield, Shield + ShieldRepairPerSecond * seconds);
        }

        if (IsSabotaged)
        {
            SabotageRemaining = MathF.Max(0f, SabotageRemaining - seconds);
            return null;
        }

        if (command.ToggleShield && (ShieldUp || Shield >= MinShieldToRaise))
        {
            ShieldUp = !ShieldUp;
            CancelIfCharging();
        }

        if (command.CancelCharge)
        {
            CancelIfCharging();
        }

        if (command.AimAngle is { } wanted)
        {
            var target = Math.Clamp(wanted, MinAngle, MaxAngle);
            Angle += Math.Clamp(target - Angle, -AimSpeed * seconds, AimSpeed * seconds);
        }

        // A shield up or a counterweight in the air pins the machine down: that is the risk of shooting.
        if (!ShieldUp && !IsCharging && command.Move != 0f)
        {
            var newX = Math.Clamp(
                X + Math.Clamp(command.Move, -1f, 1f) * MoveSpeed * seconds,
                Battlefield.SiegeLeft,
                Battlefield.SiegeRight);
            Rolled += newX - X;
            X = newX;
        }

        if (command.Charge && !command.CancelCharge)
        {
            if (IsCharging)
            {
                Charge = MathF.Min(1f, Charge + seconds / ChargeSeconds);
            }
            else if (IsReady && !_mustRelease)
            {
                IsCharging = true;
                Charge = 0f;
            }

            return null;
        }

        return IsCharging ? Fire(terrain) : null;
    }

    /// <summary>Takes damage; a raised shield absorbs what it can first.</summary>
    /// <param name="damage">Damage of the hit.</param>
    public HitOutcome TakeHit(float damage)
    {
        var absorbed = ShieldUp ? MathF.Min(Shield, damage) : 0f;
        Shield -= absorbed;
        if (ShieldUp && Shield <= 0f)
        {
            ShieldUp = false;
        }

        var dealt = MathF.Min(Health, damage - absorbed);
        Health -= dealt;
        if (Health <= 0f)
        {
            StopCharging();
        }

        return new HitOutcome(absorbed, dealt);
    }

    /// <summary>Puts the machine out of action for a while.</summary>
    /// <param name="seconds">How long.</param>
    public void Sabotage(float seconds)
    {
        SabotageRemaining = MathF.Max(SabotageRemaining, seconds);
        CancelIfCharging();
    }

    /// <summary>
    /// Lowers the counterweight without shooting, keeping the stone. The button is probably still
    /// down, so it must be released before the next charge; otherwise a new one would start at once.
    /// </summary>
    public void CancelCharge()
    {
        _mustRelease = true;
        StopCharging();
    }

    /// <summary>Cancels only a charge in progress, so a button held while switching machines still works.</summary>
    private void CancelIfCharging()
    {
        if (IsCharging)
        {
            CancelCharge();
        }
    }

    /// <summary>Puts the counterweight down.</summary>
    private void StopCharging()
    {
        IsCharging = false;
        Charge = 0f;
    }

    /// <summary>Releases the stone with the current power and angle.</summary>
    private (Vector2 Position, Vector2 Velocity) Fire(Terrain terrain)
    {
        var velocity = Ballistics.Launch(SpeedOf(Charge), Angle, Direction);
        LastCharge = Charge;
        ReloadRemaining = ReloadSeconds;
        SinceShot = 0f;
        StopCharging();
        return (ReleasePoint(terrain), velocity);
    }
}
