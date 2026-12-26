using System;
using System.Collections.Generic;
using TrebucketSiege.Core.Controllers;
using TrebucketSiege.Core.Units;
using TrebucketSiege.Rendering;
using Microsoft.Xna.Framework;

namespace TrebucketSiege.Input;

/// <summary>
/// Turns fingers into orders. A drag up or down anywhere on the field aims: it counts from where the
/// finger landed, so the hand never has to cover the target. Holding the fire button charges and
/// letting go fires; sliding the finger away from it cancels, because the thumb that charges is
/// the only one sure to be free. Apart from the devices, so it can be unit tested.
/// </summary>
public sealed class SiegeTouch
{
    /// <summary>Degrees per pixel of the drag: slow enough to correct by one degree.</summary>
    public const float DegreesPerPixel = 0.2f;

    /// <summary>A finger that landed trembles; the aim starts to follow it after this distance.</summary>
    public const float DragStart = 8f;

    private int? _aimFinger;
    private int? _moveFinger;
    private int? _fireFinger;
    private float _aimY;
    private float _aimAngle;
    private bool _aims;
    private float? _wanted;
    private int _selected;

    /// <summary>True while a finger holds the fire button.</summary>
    public bool IsFireHeld => _fireFinger is not null;

    /// <summary>Way the machine is being moved: -1, 0 or 1.</summary>
    public float Move { get; private set; }

    /// <summary>Reads the fingers of one frame.</summary>
    /// <param name="touches">Fingers currently on the screen.</param>
    /// <param name="selected">Index of the selected machine.</param>
    /// <param name="machines">How many machines there are.</param>
    /// <param name="angle">Angle of the selected machine, in degrees.</param>
    public SiegeCommand Read(IReadOnlyList<TouchPoint> touches, int selected, int machines, float angle)
    {
        if (selected != _selected)
        {
            // The angle asked from one machine is not an order for the next one.
            _selected = selected;
            _wanted = null;
            _aimFinger = null;
        }

        var aim = Find(touches, ref _aimFinger);
        var move = Find(touches, ref _moveFinger);
        var fire = Find(touches, ref _fireFinger);
        int? select = null;
        var shield = false;
        foreach (var touch in touches)
        {
            if (!touch.Started || TouchLayout.IsOnPause(touch.Position))
            {
                continue;
            }

            if (TouchLayout.CardAt(touch.Position, machines) is { } card)
            {
                select = card;
            }
            else if (TouchLayout.IsOnFire(touch.Position))
            {
                (_fireFinger, fire) = (touch.Id, touch.Position);
            }
            else if (TouchLayout.IsOnShield(touch.Position))
            {
                shield = true;
            }
            else if (TouchLayout.IsOnMove(touch.Position))
            {
                (_moveFinger, move) = (touch.Id, touch.Position);
            }
            else if (_aimFinger is null)
            {
                (_aimFinger, aim) = (touch.Id, touch.Position);
                (_aimY, _aimAngle, _aims) = (touch.Position.Y, _wanted ?? angle, false);
            }
        }

        Move = move is { } corner ? TouchLayout.MoveOf(corner) : 0f;
        Aim(aim, angle);

        var cancel = fire is { } thumb && Vector2.Distance(thumb, TouchLayout.Fire) > TouchLayout.CancelRadius;
        if (cancel)
        {
            _fireFinger = null;
        }

        return new SiegeCommand(new MachineCommand(Move, _wanted, fire is not null && !cancel, shield, cancel), select);
    }

    /// <summary>
    /// The machine turns slower than a finger moves, so the angle asked for stays after the finger
    /// leaves, until the machine gets there.
    /// </summary>
    private void Aim(Vector2? finger, float angle)
    {
        if (finger is not { } position)
        {
            _wanted = _wanted is { } wanted && MathF.Abs(wanted - angle) > 0.05f ? wanted : null;
            return;
        }

        if (!_aims && MathF.Abs(position.Y - _aimY) >= DragStart)
        {
            // Measured from the edge of the trembling zone, so a quick drag loses nothing.
            (_aims, _aimY) = (true, _aimY + MathF.Sign(position.Y - _aimY) * DragStart);
        }

        if (_aims)
        {
            // Past a limit the start of the drag follows the finger, so turning back answers at once.
            _wanted = Math.Clamp(_aimAngle + (_aimY - position.Y) * DegreesPerPixel, Trebuchet.MinAngle, Trebuchet.MaxAngle);
            _aimY = position.Y + (_wanted.Value - _aimAngle) / DegreesPerPixel;
        }
    }

    /// <summary>Position of a finger, which is forgotten when it leaves. The same number starting again is another finger.</summary>
    private static Vector2? Find(IReadOnlyList<TouchPoint> touches, ref int? finger)
    {
        foreach (var touch in touches)
        {
            if (touch.Id == finger && !touch.Started)
            {
                return touch.Position;
            }
        }

        finger = null;
        return null;
    }
}
