using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace TrebucketSiege.Core;

/// <summary>What a block is made of.</summary>
public enum Material
{
    /// <summary>Breaks with one good hit.</summary>
    Wood,

    /// <summary>Takes two or three good hits.</summary>
    Stone,
}

/// <summary>Numbers of a material.</summary>
/// <param name="Health">Damage a block takes before it breaks.</param>
/// <param name="CrashDamage">Damage a falling block deals to what it lands on.</param>
public sealed record MaterialSpec(float Health, float CrashDamage)
{
    private static readonly MaterialSpec Wood = new(75f, 20f);
    private static readonly MaterialSpec Stone = new(170f, 38f);

    /// <summary>Numbers of a material.</summary>
    /// <param name="material">Which material.</param>
    public static MaterialSpec Of(Material material) => material == Material.Wood ? Wood : Stone;
}

/// <summary>One standing block of the fortress, at a cell of its grid.</summary>
public sealed class Block
{
    /// <summary>Creates an intact block.</summary>
    /// <param name="column">Column, from the left.</param>
    /// <param name="row">Row, from the ground up.</param>
    /// <param name="material">What it is made of.</param>
    /// <param name="isKeep">True if it belongs to the main tower.</param>
    public Block(int column, int row, Material material, bool isKeep)
    {
        Column = column;
        Row = row;
        Material = material;
        IsKeep = isKeep;
        Health = MaterialSpec.Of(material).Health;
    }

    /// <summary>Column, from the left.</summary>
    public int Column { get; }

    /// <summary>Row, from the ground up.</summary>
    public int Row { get; }

    /// <summary>What it is made of.</summary>
    public Material Material { get; }

    /// <summary>True if it belongs to the main tower, whose fall wins the siege.</summary>
    public bool IsKeep { get; }

    /// <summary>Damage it can still take.</summary>
    public float Health { get; internal set; }

    /// <summary>Health from 0 to 1, used to draw the cracks.</summary>
    public float HealthRatio => Math.Clamp(Health / MaterialSpec.Of(Material).Health, 0f, 1f);
}

/// <summary>A block that lost its support and is on its way down.</summary>
public sealed class FallingBlock
{
    /// <summary>Creates a falling block.</summary>
    /// <param name="source">The block it was.</param>
    /// <param name="position">Center, in the world.</param>
    /// <param name="velocity">Initial velocity (part of the push of the hit).</param>
    /// <param name="spin">Rotation speed, in radians/s.</param>
    public FallingBlock(Block source, Vector2 position, Vector2 velocity, float spin)
    {
        Source = source;
        Position = position;
        Velocity = velocity;
        Spin = spin;
    }

    /// <summary>The block it was.</summary>
    public Block Source { get; }

    /// <summary>Center, in the world.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Current velocity.</summary>
    public Vector2 Velocity { get; internal set; }

    /// <summary>Current rotation, in radians.</summary>
    public float Rotation { get; internal set; }

    /// <summary>Rotation speed, in radians/s.</summary>
    public float Spin { get; }
}

/// <summary>
/// The enemy walls: a grid of blocks that must hold each other up. It answers the only question
/// this game asks of structural engineering: "can this still stand?" The main tower and the walls
/// are separate buildings: they touch, but do not hold each other.
/// </summary>
/// <remarks>
/// A real rigid-body engine would simulate contacts between every pair of blocks, and tall
/// stacks would shake and slide. A grid with a support rule is stable, repeatable and short
/// enough to read, and still gives the moment that matters: hit the base and the tower comes down.
/// </remarks>
public sealed class Fortress
{
    /// <summary>Side of a block, in world units.</summary>
    public const float CellSize = 36f;

    /// <summary>
    /// How many blocks may hang sideways from the last column that reaches the ground. Two is
    /// enough for gates and battlements, and still lets undermined walls collapse.
    /// </summary>
    public const int MaxOverhang = 2;

    /// <summary>
    /// How many blocks each block below can carry. It lets every tower survive the loss of some of
    /// its base, but not of most of it.
    /// </summary>
    public const int MaxLoad = 9;

    /// <summary>The keep falls when this share of its blocks (or less) is still standing.</summary>
    public const float KeepFallRatio = 0.35f;

    private const float TipSpeed = 25f;
    private const float TipSpeedPerRow = 16f;
    private const float TipSpin = 0.8f;

    private readonly Block?[,] _cells;
    private readonly List<FallingBlock> _falling = new();
    private readonly int _initialKeepBlocks;

    /// <summary>Builds a fortress.</summary>
    /// <param name="blocks">Every block.</param>
    /// <param name="columns">Width of the grid.</param>
    /// <param name="rows">Height of the grid.</param>
    /// <param name="left">World X of the left edge.</param>
    /// <param name="baseY">Height of the ground under it.</param>
    public Fortress(IEnumerable<Block> blocks, int columns, int rows, float left, float baseY)
    {
        Columns = columns;
        Rows = rows;
        Left = left;
        BaseY = baseY;
        _cells = new Block?[columns, rows];
        foreach (var block in blocks)
        {
            _cells[block.Column, block.Row] = block;
        }

        _initialKeepBlocks = Blocks.Count(block => block.IsKeep);
    }

    /// <summary>Width of the grid, in blocks.</summary>
    public int Columns { get; }

    /// <summary>Height of the grid, in blocks.</summary>
    public int Rows { get; }

    /// <summary>World X of the left edge.</summary>
    public float Left { get; }

    /// <summary>World X of the right edge.</summary>
    public float Right => Left + Columns * CellSize;

    /// <summary>Height of the ground under the fortress.</summary>
    public float BaseY { get; }

    /// <summary>Blocks still standing, column by column.</summary>
    public IEnumerable<Block> Blocks => _cells.Cast<Block?>().Where(block => block is not null).Select(block => block!);

    /// <summary>Blocks on their way down.</summary>
    public IReadOnlyList<FallingBlock> Falling => _falling;

    /// <summary>Share of the main tower still standing, from 0 to 1.</summary>
    public float KeepRatio => _initialKeepBlocks == 0 ? 0f : Blocks.Count(block => block.IsKeep) / (float)_initialKeepBlocks;

    /// <summary>True once too little of the main tower is left.</summary>
    public bool KeepHasFallen => KeepRatio <= KeepFallRatio;

    /// <summary>The block at a cell, or null if it is empty or outside the grid.</summary>
    /// <param name="column">Column, from the left.</param>
    /// <param name="row">Row, from the ground up.</param>
    public Block? At(int column, int row) =>
        column >= 0 && column < Columns && row >= 0 && row < Rows ? _cells[column, row] : null;

    /// <summary>World position of the center of a cell.</summary>
    /// <param name="column">Column, from the left.</param>
    /// <param name="row">Row, from the ground up.</param>
    public Vector2 CenterOf(int column, int row) =>
        new(Left + (column + 0.5f) * CellSize, BaseY + (row + 0.5f) * CellSize);

    /// <summary>Column under a world X (it may be outside the grid).</summary>
    /// <param name="x">World X.</param>
    public int ColumnAt(float x) => (int)MathF.Floor((x - Left) / CellSize);

    /// <summary>Row at a world Y (it may be outside the grid).</summary>
    /// <param name="y">World Y.</param>
    public int RowAt(float y) => (int)MathF.Floor((y - BaseY) / CellSize);

    /// <summary>The standing block closest to the center of a circle that touches it, or null.</summary>
    /// <param name="center">Center of the circle.</param>
    /// <param name="radius">Radius.</param>
    public Block? FindTouching(Vector2 center, float radius)
    {
        Block? closest = null;
        var closestDistance = radius * radius;

        // Only the cells around the circle can touch it, so the size of the fortress is irrelevant.
        for (var column = ColumnAt(center.X - radius); column <= ColumnAt(center.X + radius); column++)
        {
            for (var row = RowAt(center.Y - radius); row <= RowAt(center.Y + radius); row++)
            {
                if (At(column, row) is not { } block)
                {
                    continue;
                }

                var half = new Vector2(CellSize / 2f);
                var middle = CenterOf(column, row);
                var nearest = Vector2.Clamp(center, middle - half, middle + half);
                var distance = Vector2.DistanceSquared(center, nearest);
                if (distance <= closestDistance)
                {
                    closestDistance = distance;
                    closest = block;
                }
            }
        }

        return closest;
    }

    /// <summary>Damages a block and removes it if it breaks.</summary>
    /// <param name="block">A standing block.</param>
    /// <param name="damage">Damage to apply.</param>
    /// <returns>True if the block broke.</returns>
    public bool Damage(Block block, float damage)
    {
        block.Health -= damage;
        if (block.Health > 0f || At(block.Column, block.Row) != block)
        {
            return false;
        }

        _cells[block.Column, block.Row] = null;
        return true;
    }

    /// <summary>
    /// Finds everything that cannot stand any more and turns it into falling blocks. Call it
    /// after removing blocks.
    /// </summary>
    /// <param name="push">Velocity given to the falling blocks (part of the momentum of the hit).</param>
    /// <returns>The blocks that came loose.</returns>
    public IReadOnlyList<FallingBlock> DetachUnsupported(Vector2 push)
    {
        var loose = new List<FallingBlock>();
        int before;
        do
        {
            // Each fall may leave something else without support, so repeat until nothing changes.
            before = loose.Count;
            DetachHanging(push, loose);
            DetachUnbalanced(push, loose);
        }
        while (loose.Count > before);

        _falling.AddRange(loose);
        return loose;
    }

    /// <summary>Moves the falling blocks and reports the ones that crashed in this step.</summary>
    /// <param name="terrain">The ground.</param>
    /// <param name="seconds">Length of the step.</param>
    /// <returns>Each crashed block, with the standing block it landed on (null for the ground).</returns>
    public IReadOnlyList<(FallingBlock Block, Block? Landing)> UpdateFalling(Terrain terrain, float seconds)
    {
        var crashed = new List<(FallingBlock, Block?)>();
        foreach (var block in _falling)
        {
            var position = block.Position;
            var velocity = block.Velocity;
            Ballistics.Step(ref position, ref velocity, 0f, seconds);
            block.Position = position;
            block.Velocity = velocity;
            block.Rotation += block.Spin * seconds;

            var bottom = position - new Vector2(0f, CellSize / 2f);
            var landing = At(ColumnAt(bottom.X), RowAt(bottom.Y));
            if (landing is not null || bottom.Y <= terrain.HeightAt(bottom.X))
            {
                crashed.Add((block, landing));
            }
        }

        _falling.RemoveAll(block => crashed.Any(crash => crash.Item1 == block));
        return crashed;
    }

    /// <summary>First rule: a block needs a short enough path to the ground.</summary>
    private void DetachHanging(Vector2 push, List<FallingBlock> loose)
    {
        var overhang = ComputeOverhang();
        foreach (var block in Blocks.ToList())
        {
            if (overhang[block.Column, block.Row] > MaxOverhang)
            {
                Detach(block, push, Vector2.Zero, 0f, loose);
            }
        }
    }

    /// <summary>
    /// Second rule: whatever stands on a row needs balance and strength there. Cut the fortress
    /// above each row; every connected part over the cut rests on its feet, the blocks right below
    /// it. If its center of mass is not above them it tips over, and if they are too few for its
    /// weight they give way.
    /// </summary>
    private void DetachUnbalanced(Vector2 push, List<FallingBlock> loose)
    {
        for (var row = 0; row < Rows - 1; row++)
        {
            var visited = new HashSet<Block>();
            for (var column = 0; column < Columns; column++)
            {
                if (At(column, row + 1) is not { } start || !visited.Add(start))
                {
                    continue;
                }

                var part = CollectPart(start, row, visited);
                var feet = part
                    .Where(block => block.Row == row + 1 && At(block.Column, row) is { } foot && foot.IsKeep == block.IsKeep)
                    .Select(block => block.Column)
                    .ToList();
                if (feet.Count == 0)
                {
                    // Nothing below: the first rule takes care of it in the next pass.
                    continue;
                }

                // All blocks weigh the same, so the center of mass is an average. Exactly on the
                // edge counts as falling; the tolerance absorbs the rounding of the average.
                var center = part.Average(block => block.Column + 0.5f);
                var tip = center <= feet.Min() + 0.001f ? -1
                    : center >= feet.Max() + 0.999f ? 1
                    : 0;
                if (tip == 0 && part.Count <= MaxLoad * feet.Count)
                {
                    continue;
                }

                foreach (var block in part)
                {
                    // Like a falling tree: the higher a block is above the break, the faster it goes.
                    var speed = tip * (TipSpeed + (block.Row - row) * TipSpeedPerRow);
                    Detach(block, push, new Vector2(speed, 0f), tip * TipSpin, loose);
                }
            }
        }
    }

    /// <summary>Every block above a row that is connected to a starting one.</summary>
    private List<Block> CollectPart(Block start, int row, HashSet<Block> visited)
    {
        var part = new List<Block> { start };

        // The list doubles as the queue of the search: it grows while it is being read.
        for (var i = 0; i < part.Count; i++)
        {
            var (column, blockRow) = (part[i].Column, part[i].Row);
            Add(column - 1, blockRow);
            Add(column + 1, blockRow);
            Add(column, blockRow - 1);
            Add(column, blockRow + 1);
        }

        return part;

        void Add(int column, int blockRow)
        {
            if (blockRow > row && At(column, blockRow) is { } next && next.IsKeep == start.IsKeep && visited.Add(next))
            {
                part.Add(next);
            }
        }
    }

    /// <summary>Takes a block out of the grid and sets it in motion.</summary>
    private void Detach(Block block, Vector2 push, Vector2 tipVelocity, float tipSpin, List<FallingBlock> loose)
    {
        _cells[block.Column, block.Row] = null;

        // Higher blocks are pushed farther, so a falling tower leans instead of dropping straight.
        var lean = 0.3f + block.Row * 0.12f;
        var spin = push.X * 0.012f * (block.Column % 2 == 0 ? 1f : 0.6f) + tipSpin;
        loose.Add(new FallingBlock(block, CenterOf(block.Column, block.Row), push * lean + tipVelocity, spin));
    }

    /// <summary>
    /// For every block, the smallest number of sideways steps on a path to the ground. Going up
    /// from a supported block is free; going sideways costs one. It is a breadth-first search
    /// where the free steps go to the front of the queue (a "0-1 BFS").
    /// </summary>
    private int[,] ComputeOverhang()
    {
        var cost = new int[Columns, Rows];
        var queue = new LinkedList<(int Column, int Row)>();
        for (var column = 0; column < Columns; column++)
        {
            for (var row = 0; row < Rows; row++)
            {
                cost[column, row] = int.MaxValue;
            }

            if (_cells[column, 0] is not null)
            {
                cost[column, 0] = 0;
                queue.AddLast((column, 0));
            }
        }

        while (queue.First is { } first)
        {
            queue.RemoveFirst();
            var (column, row) = first.Value;
            var isKeep = _cells[column, row]!.IsKeep;
            Visit(column, row + 1, cost[column, row], free: true, isKeep);
            Visit(column - 1, row, cost[column, row] + 1, free: false, isKeep);
            Visit(column + 1, row, cost[column, row] + 1, free: false, isKeep);
        }

        return cost;

        void Visit(int column, int row, int newCost, bool free, bool isKeep)
        {
            if (At(column, row) is not { } block || block.IsKeep != isKeep || cost[column, row] <= newCost)
            {
                return;
            }

            cost[column, row] = newCost;
            if (free)
            {
                queue.AddFirst((column, row));
            }
            else
            {
                queue.AddLast((column, row));
            }
        }
    }
}
