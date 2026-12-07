using System.Collections.Generic;

namespace IronPerimeter.Core
{
    public enum PlacementResult
    {
        Ok = 0,
        OutOfBounds,
        NotBuildable,
        EnemyInCell,
        BlocksPath,
        TrapsEnemy,
        NotEnoughGold,
        GameOver,
    }

    /// <summary>
    /// Pure placement validation for the maze rules: a build is rejected if it would leave any spawn without
    /// a route to the base, or strand a ground enemy that is already on the field. Reuses scratch buffers.
    /// </summary>
    public sealed class PathValidator
    {
        private readonly FlowField _scratch;

        public PathValidator(GridMap map)
        {
            _scratch = new FlowField(map);
        }

        /// <param name="groundEnemyCells">Cells occupied (or about to be entered) by ground enemies; may be null.</param>
        public PlacementResult CanBuild(GridMap map, GridCoord target, IReadOnlyList<GridCoord> groundEnemyCells)
        {
            if (!map.InBounds(target))
            {
                return PlacementResult.OutOfBounds;
            }

            if (!map.IsBuildable(target))
            {
                return PlacementResult.NotBuildable;
            }

            if (groundEnemyCells != null)
            {
                for (var i = 0; i < groundEnemyCells.Count; i++)
                {
                    if (groundEnemyCells[i] == target)
                    {
                        return PlacementResult.EnemyInCell;
                    }
                }
            }

            _scratch.Compute(map, map.IndexOf(target));
            var spawns = map.Spawns;
            for (var i = 0; i < spawns.Count; i++)
            {
                if (!_scratch.IsReachable(spawns[i]))
                {
                    return PlacementResult.BlocksPath;
                }
            }

            if (groundEnemyCells != null)
            {
                for (var i = 0; i < groundEnemyCells.Count; i++)
                {
                    if (!_scratch.IsReachable(groundEnemyCells[i]))
                    {
                        return PlacementResult.TrapsEnemy;
                    }
                }
            }

            return PlacementResult.Ok;
        }

        /// <summary>
        /// Route from <paramref name="start"/> to the base if <paramref name="hypotheticalBlock"/> were built
        /// (pass an out-of-bounds coord such as (-1,-1) for the current map). Returns the number of steps,
        /// or -1 when there is no route. Cells (including start and base) are appended to <paramref name="output"/>.
        /// </summary>
        public int PreviewPath(GridMap map, GridCoord hypotheticalBlock, GridCoord start, List<GridCoord> output)
        {
            var blockedIndex = map.InBounds(hypotheticalBlock) ? map.IndexOf(hypotheticalBlock) : -1;
            _scratch.Compute(map, blockedIndex);
            return PathTracer.Trace(_scratch, start, output);
        }
    }

    public static class PathTracer
    {
        /// <summary>Appends the route from start to base; returns steps (cells - 1) or -1 if unreachable.</summary>
        public static int Trace(FlowField field, GridCoord start, List<GridCoord> output)
        {
            if (!field.IsReachable(start))
            {
                return -1;
            }

            var current = start;
            output.Add(current);
            var steps = 0;
            while (field.TryGetNext(current, out var next))
            {
                output.Add(next);
                current = next;
                steps++;
            }

            return steps;
        }
    }
}
