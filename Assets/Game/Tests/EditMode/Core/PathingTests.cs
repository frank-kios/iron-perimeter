using System.Collections.Generic;
using IronPerimeter.Core;
using NUnit.Framework;

namespace IronPerimeter.Tests
{
    public class PathingTests
    {
        private static GridCoord C(int x, int y) => new GridCoord(x, y);

        [Test]
        public void ParserPlacesSpawnBaseAndTerrainWithTopRowAsHighestY()
        {
            var map = GridMapParser.Parse(new[]
            {
                "S..",
                ".#.",
                "..B",
            });

            Assert.AreEqual(3, map.Width);
            Assert.AreEqual(3, map.Height);
            Assert.AreEqual(1, map.Spawns.Count);
            Assert.AreEqual(C(0, 2), map.Spawns[0]);
            Assert.AreEqual(C(2, 0), map.Base);
            Assert.AreEqual(CellType.Rock, map.Get(C(1, 1)));
            Assert.IsFalse(map.IsBuildable(C(0, 2)), "spawn is not buildable");
            Assert.IsFalse(map.IsBuildable(C(2, 0)), "base is not buildable");
            Assert.IsTrue(map.IsBuildable(C(1, 2)));
        }

        [Test]
        public void FlowFieldDistancesAreManhattanOnOpenGrid()
        {
            var map = GridMapParser.Parse(new[]
            {
                "S...",
                "....",
                "...B",
            });
            var field = new FlowField(map);
            field.Compute(map);

            Assert.AreEqual(0, field.Distance(map.Base));
            Assert.AreEqual(5, field.Distance(map.Spawns[0]));
            Assert.AreEqual(1, field.Distance(C(2, 0)));
        }

        [Test]
        public void FlowFieldMarksWalledOffCellsUnreachable()
        {
            var map = GridMapParser.Parse(new[]
            {
                "S.#.",
                "..#.",
                "..#B",
            });
            var field = new FlowField(map);
            field.Compute(map);

            Assert.IsFalse(field.IsReachable(map.Spawns[0]));
            Assert.AreEqual(FlowField.Unreachable, field.Distance(C(0, 0)));
        }

        [Test]
        public void DiagonalGapsAreNotWalkable()
        {
            // Only a diagonal connection between the left and right halves: 4-directional BFS must not squeeze through.
            var map = GridMapParser.Parse(new[]
            {
                "S#..",
                "#.#.",
                "..#B",
            });
            var field = new FlowField(map);
            field.Compute(map);

            Assert.IsFalse(field.IsReachable(map.Spawns[0]));
        }

        [Test]
        public void TryGetNextWalksShortestRouteToBase()
        {
            var map = GridMapParser.Parse(new[]
            {
                "S.",
                "#.",
                "B.",
            });
            var field = new FlowField(map);
            field.Compute(map);

            var path = new List<GridCoord>();
            var steps = PathTracer.Trace(field, map.Spawns[0], path);

            Assert.AreEqual(4, steps);
            Assert.AreEqual(map.Spawns[0], path[0]);
            Assert.AreEqual(map.Base, path[path.Count - 1]);
            for (var i = 1; i < path.Count; i++)
            {
                var dx = System.Math.Abs(path[i].X - path[i - 1].X);
                var dy = System.Math.Abs(path[i].Y - path[i - 1].Y);
                Assert.AreEqual(1, dx + dy, "each step moves exactly one cell");
            }
        }

        [Test]
        public void ComputeIsReusableAndTracksMapVersion()
        {
            var map = GridMapParser.Parse(new[] { "S.B" });
            var field = new FlowField(map);
            field.Compute(map);
            var version = field.ComputedVersion;

            map.Set(C(1, 0), CellType.Wall);
            Assert.AreNotEqual(version, map.Version);
            field.Compute(map);

            Assert.AreEqual(map.Version, field.ComputedVersion);
            Assert.IsFalse(field.IsReachable(map.Spawns[0]));
        }

        [Test]
        public void ValidatorAcceptsHarmlessBuild()
        {
            var map = GridMapParser.Parse(new[]
            {
                "S..",
                "...",
                "..B",
            });
            var validator = new PathValidator(map);

            Assert.AreEqual(PlacementResult.Ok, validator.CanBuild(map, C(1, 1), null));
        }

        [Test]
        public void ValidatorRejectsOutOfBoundsAndNonBuildableCells()
        {
            var map = GridMapParser.Parse(new[]
            {
                "S#.",
                "...",
                "T.B",
            });
            var validator = new PathValidator(map);

            Assert.AreEqual(PlacementResult.OutOfBounds, validator.CanBuild(map, C(-1, 0), null));
            Assert.AreEqual(PlacementResult.OutOfBounds, validator.CanBuild(map, C(3, 0), null));
            Assert.AreEqual(PlacementResult.NotBuildable, validator.CanBuild(map, C(1, 2), null), "rock");
            Assert.AreEqual(PlacementResult.NotBuildable, validator.CanBuild(map, C(0, 0), null), "existing tower");
            Assert.AreEqual(PlacementResult.NotBuildable, validator.CanBuild(map, C(0, 2), null), "spawn");
            Assert.AreEqual(PlacementResult.NotBuildable, validator.CanBuild(map, C(2, 0), null), "base");
        }

        [Test]
        public void ValidatorRejectsBuildThatSealsTheOnlyCorridor()
        {
            var map = GridMapParser.Parse(new[]
            {
                "S#B",
                ".#.",
                "...",
            });
            // Route: down the left column, along the bottom, up the right column. Cell (1,0) is the bottleneck.
            var validator = new PathValidator(map);

            Assert.AreEqual(PlacementResult.BlocksPath, validator.CanBuild(map, C(1, 0), null));
            Assert.AreEqual(PlacementResult.BlocksPath, validator.CanBuild(map, C(0, 0), null));
            Assert.AreEqual(PlacementResult.BlocksPath, validator.CanBuild(map, C(0, 1), null));
        }

        [Test]
        public void ValidatorAllowsBuildThatOnlyLengthensTheRoute()
        {
            var map = GridMapParser.Parse(new[]
            {
                "S..",
                "...",
                "..B",
            });
            var validator = new PathValidator(map);
            var before = new List<GridCoord>();
            var after = new List<GridCoord>();

            validator.PreviewPath(map, C(-1, -1), map.Spawns[0], before);
            Assert.AreEqual(PlacementResult.Ok, validator.CanBuild(map, C(1, 2), null));
            validator.PreviewPath(map, C(1, 2), map.Spawns[0], after);

            Assert.AreEqual(4, before.Count - 1);
            Assert.AreEqual(4, after.Count - 1, "an alternative route of equal length exists");
        }

        [Test]
        public void ValidatorRequiresEverySpawnToKeepARoute()
        {
            var map = GridMapParser.Parse(new[]
            {
                "S.#.S",
                "..#..",
                "..B..",
            });
            var validator = new PathValidator(map);

            // Both spawns reach B via the bottom row. Blocking (1,0) cuts the left spawn only.
            Assert.AreEqual(PlacementResult.BlocksPath, validator.CanBuild(map, C(1, 0), null));
            Assert.AreEqual(PlacementResult.BlocksPath, validator.CanBuild(map, C(3, 0), null));
            Assert.AreEqual(PlacementResult.Ok, validator.CanBuild(map, C(0, 0), null));
        }

        [Test]
        public void ValidatorRejectsBuildOnEnemyCell()
        {
            var map = GridMapParser.Parse(new[]
            {
                "S..",
                "...",
                "..B",
            });
            var validator = new PathValidator(map);
            var enemies = new List<GridCoord> { C(1, 1) };

            Assert.AreEqual(PlacementResult.EnemyInCell, validator.CanBuild(map, C(1, 1), enemies));
        }

        [Test]
        public void ValidatorRejectsBuildThatStrandsAnEnemyInADeadEnd()
        {
            // The enemy stands at the bottom of a dead-end pocket below the main route. Walling the pocket
            // entrance keeps spawn->base open but traps it, so the build must be rejected.
            var map = GridMapParser.Parse(new[]
            {
                "S...B",
                "##.##",
                "##.##",
            });
            var validator = new PathValidator(map);
            var enemies = new List<GridCoord> { C(2, 0) };

            Assert.AreEqual(PlacementResult.Ok, validator.CanBuild(map, C(2, 1), null));
            Assert.AreEqual(PlacementResult.TrapsEnemy, validator.CanBuild(map, C(2, 1), enemies));
        }

        [Test]
        public void ValidatorDoesNotMutateTheMap()
        {
            var map = GridMapParser.Parse(new[]
            {
                "S..",
                "...",
                "..B",
            });
            var validator = new PathValidator(map);
            var version = map.Version;

            validator.CanBuild(map, C(1, 1), null);
            validator.PreviewPath(map, C(1, 1), map.Spawns[0], new List<GridCoord>());

            Assert.AreEqual(version, map.Version);
            Assert.AreEqual(CellType.Empty, map.Get(C(1, 1)));
        }

        [Test]
        public void PreviewPathReturnsMinusOneWhenHypotheticalBlockWouldSealRoute()
        {
            var map = GridMapParser.Parse(new[] { "S.B" });
            var validator = new PathValidator(map);

            Assert.AreEqual(-1, validator.PreviewPath(map, C(1, 0), map.Spawns[0], new List<GridCoord>()));
            Assert.AreEqual(2, validator.PreviewPath(map, C(-1, -1), map.Spawns[0], new List<GridCoord>()));
        }

        [Test]
        public void ValidatorVerdictMatchesRealBuildOnRandomMaps()
        {
            var random = new System.Random(12345);
            var enemies = new List<GridCoord>();
            for (var round = 0; round < 200; round++)
            {
                var map = new GridMap(7, 8);
                map.AddSpawn(C(random.Next(7), 7));
                map.SetBase(C(random.Next(7), 0));
                for (var i = 0; i < 14; i++)
                {
                    var c = C(random.Next(7), random.Next(1, 7));
                    map.Set(c, random.Next(2) == 0 ? CellType.Rock : CellType.Wall);
                }

                var validator = new PathValidator(map);
                var field = new FlowField(map);
                field.Compute(map);
                if (!field.IsReachable(map.Spawns[0]))
                {
                    continue;
                }

                enemies.Clear();
                enemies.Add(C(random.Next(7), random.Next(1, 7)));
                if (!field.IsReachable(enemies[0]))
                {
                    continue;
                }

                var target = C(random.Next(7), random.Next(8));
                var verdict = validator.CanBuild(map, target, enemies);
                if (verdict == PlacementResult.OutOfBounds || verdict == PlacementResult.NotBuildable || verdict == PlacementResult.EnemyInCell)
                {
                    continue;
                }

                map.Set(target, CellType.Tower);
                field.Compute(map);
                var everyoneStillRoutes = field.IsReachable(map.Spawns[0]) && field.IsReachable(enemies[0]);
                Assert.AreEqual(verdict == PlacementResult.Ok, everyoneStillRoutes, "round " + round + " verdict " + verdict);
            }
        }
    }
}
