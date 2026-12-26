using System;
using TrebucketSiege.Core.Controllers;
using TrebucketSiege.Core.Units;
using TrebucketSiege.Input;
using TrebucketSiege.Rendering;
using Microsoft.Xna.Framework;
using Xunit;

namespace TrebucketSiege.Tests;

public class SiegeTouchTests
{
    private static readonly Vector2 Field = new(500f, 400f);

    private readonly SiegeTouch _touch = new();
    private float _angle = 45f;

    private SiegeCommand Read(Vector2 position, bool started = false, int id = 1) =>
        _touch.Read(new[] { new TouchPoint(id, started, position) }, 0, 3, _angle);

    private SiegeCommand Lift() => _touch.Read(Array.Empty<TouchPoint>(), 0, 3, _angle);

    [Fact]
    public void A_drag_up_aims_higher_and_the_order_stays_until_the_machine_gets_there()
    {
        Assert.Null(Read(Field, started: true).Machine.AimAngle);
        Assert.Null(Read(Field - new Vector2(0f, 5f)).Machine.AimAngle);
        Read(Field - new Vector2(0f, SiegeTouch.DragStart));

        var wanted = Read(Field - new Vector2(0f, SiegeTouch.DragStart + 50f)).Machine.AimAngle;
        Assert.Equal(55f, wanted!.Value, 2);
        Assert.Equal(55f, Lift().Machine.AimAngle!.Value, 2);

        _angle = 55f;
        Assert.Null(Lift().Machine.AimAngle);
    }

    [Fact]
    public void Past_the_limit_turning_back_answers_at_once()
    {
        Read(Field, started: true);
        Read(Field - new Vector2(0f, SiegeTouch.DragStart));
        Assert.Equal(Trebuchet.MaxAngle, Read(Field - new Vector2(0f, 390f)).Machine.AimAngle);

        Assert.Equal(Trebuchet.MaxAngle - 2f, Read(Field - new Vector2(0f, 380f)).Machine.AimAngle!.Value, 2);
    }

    [Fact]
    public void Holding_the_stone_charges_and_letting_go_does_not_cancel()
    {
        Assert.True(Read(TouchLayout.Fire, started: true).Machine.Charge);
        Assert.True(Read(TouchLayout.Fire + new Vector2(-60f, -60f)).Machine.Charge);

        Assert.Equal(default, Lift());
    }

    [Fact]
    public void Sliding_away_from_the_stone_cancels_once_and_needs_a_new_press()
    {
        Read(TouchLayout.Fire, started: true);
        var away = TouchLayout.Fire - new Vector2(TouchLayout.CancelRadius + 5f, 0f);

        Assert.Equal(new MachineCommand(CancelCharge: true), Read(away).Machine);
        Assert.Equal(default, Read(TouchLayout.Fire));
    }

    [Fact]
    public void One_hand_aims_while_the_other_charges()
    {
        _touch.Read(new[] { new TouchPoint(1, true, TouchLayout.Fire), new TouchPoint(2, true, Field) }, 0, 3, _angle);
        _touch.Read(new[] { new TouchPoint(1, false, TouchLayout.Fire), new TouchPoint(2, false, Field + new Vector2(0f, 8f)) }, 0, 3, _angle);

        var command = _touch.Read(new[] { new TouchPoint(1, false, TouchLayout.Fire), new TouchPoint(2, false, Field + new Vector2(0f, 33f)) }, 0, 3, _angle);

        Assert.True(command.Machine.Charge);
        Assert.Equal(40f, command.Machine.AimAngle!.Value, 2);
    }

    [Fact]
    public void The_thumb_can_slide_between_the_two_arrows()
    {
        Assert.Equal(-1f, Read(TouchLayout.MoveLeft, started: true).Machine.Move);
        Assert.Equal(1f, Read(TouchLayout.MoveRight).Machine.Move);
        Assert.Equal(default, Lift());
    }

    [Fact]
    public void Cards_select_and_the_shield_toggles_once()
    {
        Assert.Equal(1, Read(new Vector2(250f, 40f), started: true).Select);
        Assert.Null(Read(new Vector2(250f, 40f)).Select);
        Assert.Null(TouchLayout.CardAt(new Vector2(250f, 40f), 1));

        Assert.True(Read(TouchLayout.Shield, started: true, id: 2).Machine.ToggleShield);
        Assert.Equal(default, Read(TouchLayout.Shield, id: 2));
    }

    [Fact]
    public void The_angle_asked_from_one_machine_is_not_for_the_next_one()
    {
        Read(Field, started: true);
        Read(Field - new Vector2(0f, SiegeTouch.DragStart));
        Read(Field - new Vector2(0f, 60f));

        Assert.Null(_touch.Read(Array.Empty<TouchPoint>(), 1, 3, _angle).Machine.AimAngle);
    }

    [Fact]
    public void Buttons_do_not_overlap()
    {
        Assert.False(TouchLayout.IsOnShield(TouchLayout.Fire));
        Assert.False(TouchLayout.IsOnFire(TouchLayout.Shield));
        Assert.False(TouchLayout.IsOnPause(TouchLayout.Fire));
        Assert.False(TouchLayout.IsOnMove(TouchLayout.Shield));
    }
}

public class TouchMenuButtonTests
{
    /// <summary>The widest menus go from here to 1280 minus here.</summary>
    private const float RowsStart = 210f;

    [Theory]
    [InlineData(0f, -60f, MenuButton.Up)]
    [InlineData(20f, 60f, MenuButton.Down)]
    [InlineData(-90f, 10f, MenuButton.Left)]
    [InlineData(40f, -30f, MenuButton.Right)]
    public void The_side_of_the_pad_gives_the_direction(float x, float y, MenuButton expected) =>
        Assert.Equal(expected, TouchLayout.MenuButtonAt(TouchLayout.MenuPad + new Vector2(x, y)));

    [Fact]
    public void The_middle_of_the_pad_and_the_rows_are_not_buttons()
    {
        Assert.Null(TouchLayout.MenuButtonAt(TouchLayout.MenuPad));
        for (var y = 0f; y < 720f; y += 4f)
        {
            Assert.Null(TouchLayout.MenuButtonAt(new Vector2(RowsStart, y)));
            Assert.Null(TouchLayout.MenuButtonAt(new Vector2(1280f - RowsStart, y)));
        }
    }

    [Fact]
    public void A_button_counts_once_per_press()
    {
        Assert.Equal(MenuButton.Confirm, TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, true, TouchLayout.MenuConfirm) }));
        Assert.Equal(MenuButton.Back, TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, true, TouchLayout.MenuBack) }));
        Assert.Null(TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, false, TouchLayout.MenuConfirm) }));
    }

    [Fact]
    public void Lowered_buttons_are_pressed_where_they_are_drawn()
    {
        var lowered = new[] { new TouchPoint(1, true, TouchLayout.MenuPad + new Vector2(0f, 60f + TouchLayout.LowMenuShift)) };

        Assert.Equal(MenuButton.Down, TouchLayout.PressedMenuButton(lowered, TouchLayout.LowMenuShift));
        Assert.True(TouchLayout.MenuPad.Y + TouchLayout.LowMenuShift + TouchLayout.MenuPadRadius <= 720f);
        Assert.True(TouchLayout.MenuConfirm.Y + TouchLayout.LowMenuShift + TouchLayout.MenuConfirmRadius <= 720f);
    }
}
