using System;
using Microsoft.Xna.Framework.Input;
using TrebucketSiege.Core;
using TrebucketSiege.Core.Controllers;
using TrebucketSiege.Core.Units;
using TrebucketSiege.Rendering;
using TrebucketSiege.Settings;

namespace TrebucketSiege.Input;

/// <summary>Creates the controller that matches the player's chosen <see cref="ControlScheme"/>.</summary>
public static class SiegeControllerFactory
{
    /// <summary>Returns a controller for a scheme.</summary>
    /// <param name="scheme">Chosen device.</param>
    /// <param name="input">Shared input snapshot.</param>
    /// <param name="camera">Converts the mouse pointer into a world position.</param>
    public static ISiegeController Create(ControlScheme scheme, InputState input, SiegeCamera camera) => scheme switch
    {
        ControlScheme.Mouse => new MouseSiegeController(input, camera),
        ControlScheme.Gamepad => new GamePadSiegeController(input),
        ControlScheme.Touch => new TouchSiegeController(input),
        _ => new KeyboardSiegeController(input),
    };

    /// <summary>Turns "up" and "down" into an angle to aim at; the machine limits how fast it gets there.</summary>
    /// <param name="direction">1 for up, -1 for down, 0 to stay.</param>
    internal static float? AimTowards(float direction) => direction switch
    {
        > 0f => Trebuchet.MaxAngle,
        < 0f => Trebuchet.MinAngle,
        _ => null,
    };
}

/// <summary>
/// A/D or left/right move, W/S or up/down aim, Space charges, Q cancels the charge, Tab or 1-3
/// change machine and E or Shift moves the shield.
/// </summary>
public sealed class KeyboardSiegeController : ISiegeController
{
    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public KeyboardSiegeController(InputState input)
    {
        _input = input;
    }

    /// <inheritdoc />
    public SiegeCommand GetCommand(IBattleView battle, float seconds)
    {
        var aim = Axis(Keys.W, Keys.Up) - Axis(Keys.S, Keys.Down);
        var machine = new MachineCommand(
            Axis(Keys.D, Keys.Right) - Axis(Keys.A, Keys.Left),
            SiegeControllerFactory.AimTowards(aim),
            _input.IsDown(Keys.Space),
            _input.Pressed(Keys.E) || _input.Pressed(Keys.LeftShift) || _input.Pressed(Keys.RightShift),
            _input.Pressed(Keys.Q));
        return new SiegeCommand(machine, NumberKey(_input), _input.Pressed(Keys.Tab));
    }

    /// <summary>Index chosen with the number keys 1 to 3, or null.</summary>
    /// <param name="input">Shared input snapshot.</param>
    internal static int? NumberKey(InputState input) =>
        input.Pressed(Keys.D1) ? 0
        : input.Pressed(Keys.D2) ? 1
        : input.Pressed(Keys.D3) ? 2
        : null;

    /// <summary>1 while either key is held.</summary>
    private float Axis(Keys first, Keys second) => _input.IsDown(first) || _input.IsDown(second) ? 1f : 0f;
}

/// <summary>
/// The machine aims at the pointer; the left button charges, the right one cancels the charge or,
/// if there is none, moves the shield, and the wheel changes machine. A and D move, because a mouse has nothing left for that.
/// </summary>
public sealed class MouseSiegeController : ISiegeController
{
    private readonly InputState _input;
    private readonly SiegeCamera _camera;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    /// <param name="camera">Converts the pointer into a world position.</param>
    public MouseSiegeController(InputState input, SiegeCamera camera)
    {
        _input = input;
        _camera = camera;
    }

    /// <inheritdoc />
    public SiegeCommand GetCommand(IBattleView battle, float seconds)
    {
        var from = battle.Selected.ReleasePoint(battle.Terrain);
        var pointer = _camera.ToWorld(_input.MousePosition);

        // Behind the machine there is nothing to aim at: only the height of the pointer counts.
        var angle = MathF.Atan2(pointer.Y - from.Y, MathF.Max(1f, pointer.X - from.X)) * 180f / MathF.PI;
        var move = (_input.IsDown(Keys.D) || _input.IsDown(Keys.Right) ? 1f : 0f)
            - (_input.IsDown(Keys.A) || _input.IsDown(Keys.Left) ? 1f : 0f);
        var charging = battle.Selected.IsCharging;
        var machine = new MachineCommand(
            move,
            angle,
            _input.LeftHeld,
            (_input.RightClicked && !charging) || _input.Pressed(Keys.E),
            _input.RightClicked && charging);
        return new SiegeCommand(
            machine,
            KeyboardSiegeController.NumberKey(_input),
            _input.ScrollDelta != 0 || _input.Pressed(Keys.Tab));
    }
}

/// <summary>
/// Left stick or D-pad moves and aims, the right stick aims, A or the right trigger charges,
/// B cancels the charge, X moves the shield and the shoulder buttons or Y change machine.
/// </summary>
public sealed class GamePadSiegeController : ISiegeController
{
    private const float DeadZone = 0.35f;

    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public GamePadSiegeController(InputState input)
    {
        _input = input;
    }

    /// <inheritdoc />
    public SiegeCommand GetCommand(IBattleView battle, float seconds)
    {
        var sticks = _input.Pad.ThumbSticks;
        var move = MathF.Abs(sticks.Left.X) > DeadZone ? sticks.Left.X : 0f;
        move += (_input.IsDown(Buttons.DPadRight) ? 1f : 0f) - (_input.IsDown(Buttons.DPadLeft) ? 1f : 0f);

        // The left stick aims only when it is clearly vertical, so moving does not spoil the aim.
        var aim = MathF.Abs(sticks.Right.Y) > DeadZone ? sticks.Right.Y
            : MathF.Abs(sticks.Left.Y) > 0.7f && MathF.Abs(sticks.Left.X) < DeadZone ? sticks.Left.Y
            : 0f;
        aim += (_input.IsDown(Buttons.DPadUp) ? 1f : 0f) - (_input.IsDown(Buttons.DPadDown) ? 1f : 0f);

        var machine = new MachineCommand(
            move,
            SiegeControllerFactory.AimTowards(aim),
            _input.IsDown(Buttons.A) || _input.RightTriggerHeld,
            _input.Pressed(Buttons.X),
            _input.Pressed(Buttons.B));
        return new SiegeCommand(
            machine,
            null,
            _input.Pressed(Buttons.RightShoulder) || _input.Pressed(Buttons.LeftShoulder) || _input.Pressed(Buttons.Y));
    }
}

/// <summary>Drags on the field and buttons below it. The gestures themselves are in <see cref="SiegeTouch"/>.</summary>
public sealed class TouchSiegeController : ISiegeController
{
    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public TouchSiegeController(InputState input)
    {
        _input = input;
    }

    /// <summary>The fingers; the scene lights up the buttons they hold.</summary>
    public SiegeTouch Touch { get; } = new();

    /// <inheritdoc />
    public SiegeCommand GetCommand(IBattleView battle, float seconds) =>
        Touch.Read(_input.Touches, battle.SelectedIndex, battle.Machines.Count, battle.Selected.Angle);
}
