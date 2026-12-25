using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace TrebucketSiege.Core.Units;

/// <summary>
/// The enemy leader, who lives on the main tower and whose defeat wins the siege. He walks, runs
/// from stones and falls when his floor breaks, but never jumps from one place to another: the
/// player must always be able to follow the target with the eyes.
/// </summary>
public sealed class Leader
{
    /// <summary>Speed of the patrol, in units/s.</summary>
    public const float WalkSpeed = 24f;

    /// <summary>Speed when a stone is coming.</summary>
    public const float RunSpeed = 85f;

    /// <summary>Seconds on the floor after a hit. New hits do not count meanwhile, so one stone never counts twice.</summary>
    public const float DownSeconds = 2f;

    /// <summary>A stone that passes this close to his body hits him.</summary>
    public const float HitRadius = Stone.Radius + 16f;

    /// <summary>A stone that lands this close to his body hits him too.</summary>
    public const float SplashRadius = 52f;

    /// <summary>Height of the middle of his body above the feet.</summary>
    public const float BodyHeight = 18f;

    // Distance from a landing point that he considers safe, and room he keeps to the edge of a floor.
    private const float SafeDistance = 80f;
    private const float EdgeMargin = 9f;

    private readonly float _dodgeSeconds;
    private readonly float _minX;
    private readonly float _maxX;
    private float _fallStart;

    /// <summary>Creates a leader on the middle of the main tower.</summary>
    /// <param name="fortress">The fortress he defends.</param>
    /// <param name="armor">Points of armor.</param>
    /// <param name="dodgeSeconds">How long before the impact he reacts to a stone; zero never does.</param>
    public Leader(Fortress fortress, int armor, float dodgeSeconds)
    {
        var columns = fortress.Blocks.Where(block => block.IsKeep).Select(block => block.Column).Distinct().Order().ToList();
        var column = columns[columns.Count / 2];
        var top = fortress.Blocks.Where(block => block.IsKeep && block.Column == column).Max(block => block.Row);

        _minX = fortress.CenterOf(columns[0], 0).X - Fortress.CellSize / 2f + EdgeMargin;
        _maxX = fortress.CenterOf(columns[^1], 0).X + Fortress.CellSize / 2f - EdgeMargin;
        _dodgeSeconds = dodgeSeconds;
        Position = fortress.CenterOf(column, top) + new Vector2(0f, Fortress.CellSize / 2f);
        _fallStart = Position.Y;
        Armor = armor;
        MaxArmor = armor;
    }

    /// <summary>Position of the feet.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Middle of the body.</summary>
    public Vector2 Body => Position + new Vector2(0f, BodyHeight);

    /// <summary>Points of armor left.</summary>
    public int Armor { get; private set; }

    /// <summary>Points of armor at the start.</summary>
    public int MaxArmor { get; }

    /// <summary>True while he has armor.</summary>
    public bool IsAlive => Armor > 0;

    /// <summary>Seconds until he gets up.</summary>
    public float DownRemaining { get; private set; }

    /// <summary>True while he lies on the floor.</summary>
    public bool IsDown => DownRemaining > 0f;

    /// <summary>Vertical speed while falling (negative is down).</summary>
    public float FallSpeed { get; private set; }

    /// <summary>True while he runs from a stone.</summary>
    public bool IsRunning { get; private set; }

    /// <summary>-1 while he faces left, 1 while he faces right.</summary>
    public int Facing { get; private set; } = -1;

    /// <summary>Moves him one step.</summary>
    /// <param name="fortress">What he stands on.</param>
    /// <param name="terrain">The ground.</param>
    /// <param name="stones">Stones in flight.</param>
    /// <param name="seconds">Length of the step.</param>
    /// <returns>Armor lost by landing after a fall.</returns>
    public int Update(Fortress fortress, Terrain terrain, IReadOnlyList<Stone> stones, float seconds)
    {
        // Gravity still works after his defeat; nothing else does.
        if (!HasFloor(fortress, terrain, Position))
        {
            return Fall(fortress, terrain, seconds);
        }

        _fallStart = Position.Y;
        if (!IsAlive)
        {
            return 0;
        }

        DownRemaining = MathF.Max(0f, DownRemaining - seconds);
        if (!IsDown)
        {
            var danger = FindDanger(stones);
            IsRunning = danger is not null;
            if (danger is { } x)
            {
                Facing = Position.X >= x ? 1 : -1;
            }

            Walk(fortress, terrain, (IsRunning ? RunSpeed : WalkSpeed) * seconds);
        }

        return 0;
    }

    /// <summary>A stone hits him: he loses a point and falls down. It does nothing while he is already down.</summary>
    /// <returns>True if the hit counted.</returns>
    public bool TakeHit()
    {
        if (!IsAlive || IsDown)
        {
            return false;
        }

        LoseArmor(1);
        return true;
    }

    /// <summary>Armor lost in a fall: one block is safe, and each block after it costs a point.</summary>
    /// <param name="height">Height of the fall, in units.</param>
    public static int FallDamage(float height) =>
        Math.Max(0, (int)MathF.Round(height / Fortress.CellSize) - 1);

    /// <summary>Takes armor away and knocks him down.</summary>
    private void LoseArmor(int points)
    {
        Armor = Math.Max(0, Armor - points);
        DownRemaining = DownSeconds;
        IsRunning = false;
    }

    /// <summary>One step of a fall; landing hurts according to the height.</summary>
    private int Fall(Fortress fortress, Terrain terrain, float seconds)
    {
        FallSpeed -= Ballistics.Gravity * seconds;
        var feet = Position + new Vector2(0f, FallSpeed * seconds);
        if (!HasFloor(fortress, terrain, feet))
        {
            Position = feet;
            return 0;
        }

        // He sank a bit into the floor during the step: put him exactly on top of it. Every floor,
        // the ground included, is at a whole number of blocks.
        var floor = MathF.Round((feet.Y - fortress.BaseY) / Fortress.CellSize);
        Position = new Vector2(feet.X, fortress.BaseY + floor * Fortress.CellSize);
        FallSpeed = 0f;

        var damage = Math.Min(Armor, FallDamage(_fallStart - Position.Y));
        if (damage > 0)
        {
            LoseArmor(damage);
        }

        return damage;
    }

    /// <summary>Walks ahead, or turns around at an edge, a wall or the limit of the tower.</summary>
    private void Walk(Fortress fortress, Terrain terrain, float distance)
    {
        var next = Position + new Vector2(Facing * distance, 0f);
        var edge = next + new Vector2(Facing * EdgeMargin, 0f);
        var blocked = fortress.At(fortress.ColumnAt(edge.X), fortress.RowAt(edge.Y + 1f)) is not null;
        if (next.X < _minX || next.X > _maxX || blocked || !HasFloor(fortress, terrain, edge))
        {
            // Running into a dead end, he stays there facing it: turning would take him to the stone.
            if (!IsRunning)
            {
                Facing = -Facing;
            }

            return;
        }

        Position = next;
    }

    /// <summary>Where the next stone will land at his height, if it is soon and close; otherwise null.</summary>
    private float? FindDanger(IReadOnlyList<Stone> stones)
    {
        foreach (var stone in stones)
        {
            // The same parabola as the stone, without the wind: he is a leader, not an engineer.
            var drop = stone.Position.Y - Body.Y;
            var root = stone.Velocity.Y * stone.Velocity.Y + 2f * Ballistics.Gravity * drop;
            if (!stone.FromPlayer || root < 0f)
            {
                continue;
            }

            var time = (stone.Velocity.Y + MathF.Sqrt(root)) / Ballistics.Gravity;
            var landing = stone.Position.X + stone.Velocity.X * time;
            if (time > 0f && time <= _dodgeSeconds && MathF.Abs(landing - Position.X) < SafeDistance)
            {
                return landing;
            }
        }

        return null;
    }

    /// <summary>True if there is a block or the ground right under a pair of feet.</summary>
    private static bool HasFloor(Fortress fortress, Terrain terrain, Vector2 feet) =>
        feet.Y <= terrain.HeightAt(feet.X) + 0.5f
        || fortress.At(fortress.ColumnAt(feet.X), fortress.RowAt(feet.Y - 1f)) is not null;
}
