using System;

namespace IronPerimeter.Core
{
    /// <summary>
    /// Builds a <see cref="GridMap"/> from ASCII rows (first row = top of the screen = highest y).
    /// '.' empty, '#' rock, 'S' spawn, 'B' base, 'T' tower, 'W' wall.
    /// </summary>
    public static class GridMapParser
    {
        public static GridMap Parse(string[] rows)
        {
            if (rows == null || rows.Length == 0)
            {
                throw new ArgumentException("Map needs at least one row.", nameof(rows));
            }

            var height = rows.Length;
            var width = rows[0].Length;
            var map = new GridMap(width, height);
            for (var row = 0; row < height; row++)
            {
                if (rows[row].Length != width)
                {
                    throw new ArgumentException("Row " + row + " has length " + rows[row].Length + ", expected " + width + ".");
                }

                var y = height - 1 - row;
                for (var x = 0; x < width; x++)
                {
                    var coord = new GridCoord(x, y);
                    switch (rows[row][x])
                    {
                        case '.':
                            break;
                        case '#':
                            map.Set(coord, CellType.Rock);
                            break;
                        case 'T':
                            map.Set(coord, CellType.Tower);
                            break;
                        case 'W':
                            map.Set(coord, CellType.Wall);
                            break;
                        case 'S':
                            map.AddSpawn(coord);
                            break;
                        case 'B':
                            map.SetBase(coord);
                            break;
                        default:
                            throw new ArgumentException("Unknown map character '" + rows[row][x] + "' at " + coord + ".");
                    }
                }
            }

            return map;
        }
    }
}
