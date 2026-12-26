using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TrebucketSiege.Input;

namespace TrebucketSiege.Rendering;

/// <summary>Buttons that menus show on the screen for fingers, like the ones of an arcade cabinet.</summary>
public enum MenuButton
{
    /// <summary>Previous row.</summary>
    Up,

    /// <summary>Next row.</summary>
    Down,

    /// <summary>Previous value of the row.</summary>
    Left,

    /// <summary>Next value of the row.</summary>
    Right,

    /// <summary>Choose the row.</summary>
    Confirm,

    /// <summary>Leave the screen.</summary>
    Back,
}

/// <summary>
/// Where the on-screen buttons of the touch controls sit, on the 1280x720 virtual screen.
/// Shared by the drawing and the input, so what is seen is what is touched.
/// </summary>
public static class TouchLayout
{
    /// <summary>Center of the pause button: under the bar, on the sky.</summary>
    public static readonly Vector2 Pause = new(1238f, 114f);

    /// <summary>Drawn radius of the pause button.</summary>
    public const float PauseRadius = 27f;

    /// <summary>Center of the button that moves back. Every button of the battle is below the ground line.</summary>
    public static readonly Vector2 MoveLeft = new(68f, 656f);

    /// <summary>Center of the button that moves forward.</summary>
    public static readonly Vector2 MoveRight = new(200f, 656f);

    /// <summary>Drawn radius of the two buttons that move.</summary>
    public const float MoveRadius = 50f;

    /// <summary>Center of the button that charges and fires.</summary>
    public static readonly Vector2 Fire = new(1204f, 646f);

    /// <summary>Drawn radius of the fire button.</summary>
    public const float FireRadius = 62f;

    /// <summary>A finger that slides this far from the fire button cancels the charge.</summary>
    public const float CancelRadius = 135f;

    /// <summary>Center of the shield button.</summary>
    public static readonly Vector2 Shield = new(1064f, 658f);

    /// <summary>Drawn radius of the shield button.</summary>
    public const float ShieldRadius = 42f;

    /// <summary>Left edge of the first machine card on the bar.</summary>
    public const float CardLeft = 10f;

    /// <summary>Distance between two machine cards.</summary>
    public const float CardStep = 176f;

    /// <summary>The cards are touched a little below the bar too.</summary>
    private const float CardBottom = 92f;

    /// <summary>Center of the directional pad of the menus: under the left thumb, beside the rows.</summary>
    public static readonly Vector2 MenuPad = new(106f, 420f);

    /// <summary>Drawn radius of the directional pad.</summary>
    public const float MenuPadRadius = 96f;

    /// <summary>Center of the button that chooses the row: under the right thumb.</summary>
    public static readonly Vector2 MenuConfirm = new(1174f, 450f);

    /// <summary>Drawn radius of the button that chooses the row.</summary>
    public const float MenuConfirmRadius = 70f;

    /// <summary>Center of the button that leaves the screen: above the other one, and smaller.</summary>
    public static readonly Vector2 MenuBack = new(1174f, 290f);

    /// <summary>Drawn radius of the button that leaves the screen.</summary>
    public const float MenuBackRadius = 46f;

    /// <summary>How far down the menu buttons go on screens with something to read above a menu at the bottom.</summary>
    public const float LowMenuShift = 176f;

    /// <summary>The middle of the pad has no direction, so an indecisive tap does nothing.</summary>
    private const float MenuPadDeadZone = 18f;

    /// <summary>Fingers are imprecise: buttons react a little outside their drawing.</summary>
    private const float Margin = 22f;

    /// <summary>True if a point touches the buttons that move, which share the corner on the left.</summary>
    /// <param name="point">Position on the virtual screen.</param>
    public static bool IsOnMove(Vector2 point) => point.X < 275f && point.Y > 592f;

    /// <summary>Way to move with a finger on the corner: the side of the middle between the two buttons.</summary>
    /// <param name="point">Position on the virtual screen.</param>
    public static float MoveOf(Vector2 point) => point.X < (MoveLeft.X + MoveRight.X) / 2f ? -1f : 1f;

    /// <summary>True if a point touches the fire button.</summary>
    /// <param name="point">Position on the virtual screen.</param>
    public static bool IsOnFire(Vector2 point) => Vector2.Distance(point, Fire) <= FireRadius + 26f;

    /// <summary>True if a point touches the shield button.</summary>
    /// <param name="point">Position on the virtual screen.</param>
    public static bool IsOnShield(Vector2 point) => !IsOnFire(point) && Vector2.Distance(point, Shield) <= ShieldRadius + 16f;

    /// <summary>Index of the machine whose card is touched, or null.</summary>
    /// <param name="point">Position on the virtual screen.</param>
    /// <param name="machines">How many cards there are.</param>
    public static int? CardAt(Vector2 point, int machines)
    {
        var index = (int)MathF.Floor((point.X - CardLeft) / CardStep);
        return point.Y <= CardBottom && index >= 0 && index < machines ? index : null;
    }

    /// <summary>True if a point touches the pause button.</summary>
    /// <param name="point">Position on the virtual screen.</param>
    public static bool IsOnPause(Vector2 point) => Vector2.Distance(point, Pause) <= PauseRadius + Margin;

    /// <summary>The menu button that a finger has just pressed, or null.</summary>
    /// <param name="touches">Fingers currently on the screen.</param>
    /// <param name="shift">How far down the buttons are drawn (0 or <see cref="LowMenuShift"/>).</param>
    public static MenuButton? PressedMenuButton(IReadOnlyList<TouchPoint> touches, float shift = 0f)
    {
        foreach (var touch in touches)
        {
            if (touch.Started && MenuButtonAt(touch.Position - new Vector2(0f, shift)) is { } button)
            {
                return button;
            }
        }

        return null;
    }

    /// <summary>
    /// The menu button at a point, or null. The pad is one large circle: the direction is the
    /// side of its center that was touched, so there are no gaps between the arrows.
    /// </summary>
    /// <param name="point">Position on the virtual screen, for buttons that are not shifted.</param>
    public static MenuButton? MenuButtonAt(Vector2 point)
    {
        if (Vector2.Distance(point, MenuConfirm) <= MenuConfirmRadius + Margin)
        {
            return MenuButton.Confirm;
        }

        if (Vector2.Distance(point, MenuBack) <= MenuBackRadius + Margin)
        {
            return MenuButton.Back;
        }

        var side = point - MenuPad;
        if (side.Length() is < MenuPadDeadZone or > MenuPadRadius)
        {
            return null;
        }

        return MathF.Abs(side.X) > MathF.Abs(side.Y)
            ? side.X < 0f ? MenuButton.Left : MenuButton.Right
            : side.Y < 0f ? MenuButton.Up : MenuButton.Down;
    }
}
