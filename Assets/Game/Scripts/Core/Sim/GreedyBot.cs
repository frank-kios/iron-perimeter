using System.Collections.Generic;

namespace IronPerimeter.Core
{
    public readonly struct SimResult
    {
        public readonly bool Won;
        public readonly int LivesLeft;
        public readonly int Kills;
        public readonly int Leaks;
        public readonly float SecondsElapsed;
        public readonly int TowersBuilt;
        public readonly int Stars;

        public SimResult(bool won, int livesLeft, int kills, int leaks, float secondsElapsed, int towersBuilt, int stars)
        {
            Won = won;
            LivesLeft = livesLeft;
            Kills = kills;
            Leaks = leaks;
            SecondsElapsed = secondsElapsed;
            TowersBuilt = towersBuilt;
            Stars = stars;
        }
    }

    /// <summary>
    /// Simple scripted player for headless balance checks: builds towers from a fixed order on the cells that cover the
    /// most of the current enemy route, then calls waves as soon as it has spent its gold.
    /// </summary>
    public sealed class GreedyBot
    {
        private readonly TowerKind[] _buildOrder;
        private readonly List<GridCoord> _route = new List<GridCoord>(64);
        private int _next;

        public GreedyBot(params TowerKind[] buildOrder)
        {
            _buildOrder = buildOrder;
        }

        public static GreedyBot Default() => new GreedyBot(
            TowerKind.MachineGun, TowerKind.MachineGun, TowerKind.Sniper, TowerKind.Mortar, TowerKind.MachineGun,
            TowerKind.Sniper, TowerKind.Mortar, TowerKind.MachineGun, TowerKind.Sniper, TowerKind.Mortar,
            TowerKind.MachineGun, TowerKind.Sniper, TowerKind.Mortar, TowerKind.MachineGun);

        public int TowersBuilt { get; private set; }

        /// <summary>One decision step: build whatever is next and affordable, and start the next wave when idle/ready.</summary>
        public void Step(Battle battle)
        {
            while (_next < _buildOrder.Length)
            {
                var kind = _buildOrder[_next];
                if (!battle.Economy.CanAfford(battle.Balance.Tower(kind).Cost))
                {
                    break;
                }

                if (!TryBuildBest(battle, kind))
                {
                    break;
                }

                _next++;
                TowersBuilt++;
            }

            if (battle.CanStartNextWave && (battle.Waves.State == WaveState.Idle || battle.Economy.Gold < 60 || _next >= _buildOrder.Length))
            {
                battle.StartNextWave();
            }
        }

        private bool TryBuildBest(Battle battle, TowerKind kind)
        {
            var stats = battle.Balance.Tower(kind);
            var map = battle.Map;
            var bestScore = -1f;
            var best = new GridCoord(-1, -1);
            var rangeSq = stats.Range * stats.Range;
            var minSq = stats.MinRange * stats.MinRange;
            for (var index = 0; index < map.CellCount; index++)
            {
                var cell = map.CoordOf(index);
                if (battle.EvaluatePlacement(kind, cell) != PlacementResult.Ok)
                {
                    continue;
                }

                _route.Clear();
                var steps = battle.PreviewRoute(0, cell, _route);
                if (steps < 0)
                {
                    continue;
                }

                var covered = 0;
                for (var r = 0; r < _route.Count; r++)
                {
                    var dx = _route[r].X - cell.X;
                    var dy = _route[r].Y - cell.Y;
                    var distSq = dx * dx + dy * dy;
                    if (distSq <= rangeSq && distSq >= minSq)
                    {
                        covered++;
                    }
                }

                var score = covered + steps * 0.05f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = cell;
                }
            }

            if (bestScore < 0f)
            {
                return false;
            }

            return battle.TryPlace(kind, best) == PlacementResult.Ok;
        }
    }

    public static class HeadlessSim
    {
        public const float Step = 0.05f;

        public static SimResult Run(LevelDef level, BalanceData balance, GreedyBot bot, float maxSeconds = 1800f)
        {
            var battle = new Battle(level, balance, recordEvents: false);
            var decisionTimer = 0f;
            while (battle.Phase == BattlePhase.Playing && battle.Time < maxSeconds)
            {
                decisionTimer -= Step;
                if (decisionTimer <= 0f)
                {
                    bot?.Step(battle);
                    decisionTimer = 0.5f;
                }

                battle.Tick(Step);
            }

            return new SimResult(
                battle.Phase == BattlePhase.Won,
                battle.Economy.Lives,
                battle.Kills,
                battle.Leaks,
                battle.Time,
                bot?.TowersBuilt ?? 0,
                battle.Stars);
        }
    }
}
