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
    /// Simple scripted player for headless balance checks. It builds towers from a fixed order on the free slot that
    /// covers the most enemy path, upgrades its weakest towers once every slot is taken, and calls waves as soon as
    /// it has spent its gold.
    /// </summary>
    public sealed class GreedyBot
    {
        private const float SampleStep = 0.5f;

        private readonly TowerKind[] _buildOrder;
        private readonly List<Vec2> _pathSamples = new List<Vec2>(256);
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

        public int Upgrades { get; private set; }

        /// <summary>One decision step: spend gold (build, then upgrade) and start the next wave when idle/ready.</summary>
        public void Step(Battle battle)
        {
            if (_pathSamples.Count == 0)
            {
                SamplePaths(battle);
            }

            while (SpendOnce(battle))
            {
            }

            var spentOut = !CanBuyMore(battle);
            if (battle.CanStartNextWave && (battle.Waves.State == WaveState.Idle || battle.Economy.Gold < 60 || spentOut))
            {
                battle.StartNextWave();
            }
        }

        private bool SpendOnce(Battle battle)
        {
            var freeSlot = AnyFreeSlot(battle);
            if (freeSlot && _next < _buildOrder.Length)
            {
                var kind = _buildOrder[_next];
                if (!battle.Economy.CanAfford(battle.Balance.Tower(kind).Cost))
                {
                    return false;
                }

                var slot = BestSlot(battle, kind);
                if (slot < 0 || battle.TryBuild(slot, kind) != ActionResult.Ok)
                {
                    return false;
                }

                _next++;
                TowersBuilt++;
                return true;
            }

            Tower weakest = null;
            for (var i = 0; i < battle.Towers.Count; i++)
            {
                var tower = battle.Towers[i];
                if (tower.Level >= battle.Balance.MaxLevel)
                {
                    continue;
                }

                if (weakest == null || tower.Level < weakest.Level)
                {
                    weakest = tower;
                }
            }

            if (weakest != null && battle.TryUpgrade(weakest.SlotIndex) == ActionResult.Ok)
            {
                Upgrades++;
                return true;
            }

            return false;
        }

        private bool CanBuyMore(Battle battle)
        {
            if (AnyFreeSlot(battle) && _next < _buildOrder.Length)
            {
                return true;
            }

            for (var i = 0; i < battle.Towers.Count; i++)
            {
                if (battle.Towers[i].Level < battle.Balance.MaxLevel)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool AnyFreeSlot(Battle battle)
        {
            for (var i = 0; i < battle.Slots.Count; i++)
            {
                if (battle.Slots[i].IsEmpty)
                {
                    return true;
                }
            }

            return false;
        }

        private void SamplePaths(Battle battle)
        {
            for (var p = 0; p < battle.Paths.Count; p++)
            {
                var path = battle.Paths[p];
                for (var d = 0f; d < path.Length; d += SampleStep)
                {
                    _pathSamples.Add(path.PositionAt(d));
                }
            }
        }

        private int BestSlot(Battle battle, TowerKind kind)
        {
            var stats = battle.Balance.Tower(kind);
            var rangeSq = stats.Range * stats.Range;
            var minSq = stats.MinRange * stats.MinRange;
            var best = -1;
            var bestCovered = -1;
            for (var s = 0; s < battle.Slots.Count; s++)
            {
                var slot = battle.Slots[s];
                if (!slot.IsEmpty)
                {
                    continue;
                }

                var covered = 0;
                for (var i = 0; i < _pathSamples.Count; i++)
                {
                    var dx = _pathSamples[i].X - slot.X;
                    var dy = _pathSamples[i].Y - slot.Y;
                    var distSq = dx * dx + dy * dy;
                    if (distSq <= rangeSq && distSq >= minSq)
                    {
                        covered++;
                    }
                }

                if (covered > bestCovered)
                {
                    bestCovered = covered;
                    best = s;
                }
            }

            return best;
        }
    }

    public static class HeadlessSim
    {
        public const float Step = 0.05f;

        public static SimResult Run(StageDef stage, BalanceData balance, GreedyBot bot, float maxSeconds = 1800f)
        {
            var battle = new Battle(stage, balance, recordEvents: false);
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
