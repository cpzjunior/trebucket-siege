using System;
using System.Collections.Generic;
using System.Numerics;

namespace TrebucketSiege.Core.Campaign;

/// <summary>
/// A fortress read from a text map, so designing one is typing it. The last line is the ground
/// floor. Legend:
/// <list type="bullet">
/// <item><c>w</c> wooden block, <c>s</c> stone block;</item>
/// <item><c>W</c> and <c>S</c> the same materials, but part of the main tower;</item>
/// <item><c>a</c> an archer, standing on the block below;</item>
/// <item><c>r</c> the center of a rival trebuchet (only on the ground floor);</item>
/// <item><c>.</c> empty.</item>
/// </list>
/// </summary>
/// <param name="Fortress">The walls.</param>
/// <param name="ArcherPositions">Feet of each archer.</param>
/// <param name="RivalPositions">World X of each rival trebuchet.</param>
public sealed record FortressLayout(
    Fortress Fortress,
    IReadOnlyList<Vector2> ArcherPositions,
    IReadOnlyList<float> RivalPositions)
{
    /// <summary>Builds a fortress from a map.</summary>
    /// <param name="map">Lines of the map, from the top down, all of the same length.</param>
    /// <param name="terrain">The ground it stands on.</param>
    public static FortressLayout Parse(IReadOnlyList<string> map, Terrain terrain)
    {
        var rows = map.Count;
        var columns = map[0].Length;
        var left = Battlefield.FortressLeft;
        var baseY = terrain.HeightAt(left);
        var blocks = new List<Block>();
        var archers = new List<Vector2>();
        var rivals = new List<float>();

        for (var line = 0; line < rows; line++)
        {
            if (map[line].Length != columns)
            {
                throw new ArgumentException($"Line {line} of the map has {map[line].Length} columns instead of {columns}.", nameof(map));
            }

            var row = rows - 1 - line;
            for (var column = 0; column < columns; column++)
            {
                var x = left + (column + 0.5f) * Fortress.CellSize;
                switch (map[line][column])
                {
                    case 'w':
                        blocks.Add(new Block(column, row, Material.Wood, isKeep: false));
                        break;
                    case 's':
                        blocks.Add(new Block(column, row, Material.Stone, isKeep: false));
                        break;
                    case 'W':
                        blocks.Add(new Block(column, row, Material.Wood, isKeep: true));
                        break;
                    case 'S':
                        blocks.Add(new Block(column, row, Material.Stone, isKeep: true));
                        break;
                    case 'a':
                        archers.Add(new Vector2(x, baseY + row * Fortress.CellSize));
                        break;
                    case 'r':
                        rivals.Add(x);
                        break;
                    case '.':
                        break;
                    default:
                        throw new ArgumentException($"Unknown symbol '{map[line][column]}' in the map.", nameof(map));
                }
            }
        }

        return new FortressLayout(new Fortress(blocks, columns, rows, left, baseY), archers, rivals);
    }
}
