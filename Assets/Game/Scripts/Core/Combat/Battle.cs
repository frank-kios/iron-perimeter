using System;
using System.Collections.Generic;

namespace IronPerimeter.Core
{
    public enum BattlePhase
    {
        Playing = 0,
        Won = 1,
        Lost = 2,
    }

    /// <summary>
    /// Complete headless tower-defense simulation: grid + maze rules, waves, enemies, towers, shells, economy.
    /// Views (Gameplay assembly) only read this state and the <see cref="Events"/> list.
    /// </summary>
    public sealed class Battle
    {
        public const float EarlyCallGoldPerSecond = 1f;
        private const float ArriveEpsilon = 1e-4f;

        private readonly LevelDef _level;
        private readonly FlowField _flow;
        private readonly PathValidator _validator;
        private readonly WaveController _waves;
        private readonly List<SpawnRequest> _spawnBuffer = new List<SpawnRequest>(16);
        private readonly List<GridCoord> _enemyCells = new List<GridCoord>(64);
        private readonly Stack<Enemy> _enemyPool = new Stack<Enemy>();
        private readonly List<Shell> _shells = new List<Shell>(32);
        private readonly int[] _aliveByWave;
        private readonly bool[] _clearPaid;
        private readonly Tower[] _towerAt;
        private int _nextEnemyId = 1;
        private int _nextTowerId = 1;

        public Battle(LevelDef level, BalanceData balance, bool recordEvents = true)
        {
            _level = level;
            Balance = balance;
            RecordEvents = recordEvents;
            Map = GridMapParser.Parse(level.Rows);
            _flow = new FlowField(Map);
            _validator = new PathValidator(Map);
            _waves = new WaveController(level.Waves, level.InterWaveDelay);
            Economy = new Economy(level.StartGold, level.StartLives);
            _aliveByWave = new int[level.Waves.Length];
            _clearPaid = new bool[level.Waves.Length];
            _towerAt = new Tower[Map.CellCount];
            _flow.Compute(Map);
            if (Map.Spawns.Count == 0 || !Map.HasBase)
            {
                throw new ArgumentException("Level needs at least one spawn (S) and a base (B).");
            }

            for (var i = 0; i < Map.Spawns.Count; i++)
            {
                if (!_flow.IsReachable(Map.Spawns[i]))
                {
                    throw new ArgumentException("Level '" + level.Name + "': spawn " + Map.Spawns[i] + " cannot reach the base.");
                }
            }
        }

        public GridMap Map { get; }

        public BalanceData Balance { get; }

        public Economy Economy { get; }

        public FlowField Flow => _flow;

        public WaveController Waves => _waves;

        public BattlePhase Phase { get; private set; } = BattlePhase.Playing;

        public bool RecordEvents { get; set; }

        public float Time { get; private set; }

        public List<Enemy> Enemies { get; } = new List<Enemy>(64);

        public List<Tower> Towers { get; } = new List<Tower>(32);

        public List<BattleEvent> Events { get; } = new List<BattleEvent>(64);

        public int Kills { get; private set; }

        public int Leaks { get; private set; }

        /// <summary>1-3 stars based on lives left; 0 unless won.</summary>
        public int Stars
        {
            get
            {
                if (Phase != BattlePhase.Won)
                {
                    return 0;
                }

                var ratio = (float)Economy.Lives / Economy.StartLives;
                return ratio >= 0.9f ? 3 : ratio >= 0.5f ? 2 : 1;
            }
        }

        public Tower TowerAt(GridCoord c) => Map.InBounds(c) ? _towerAt[Map.IndexOf(c)] : null;

        // ---------------------------------------------------------------- player actions

        /// <summary>Validation only: what would happen if the player tried to build here now.</summary>
        public PlacementResult EvaluatePlacement(TowerKind kind, GridCoord cell)
        {
            if (Phase != BattlePhase.Playing)
            {
                return PlacementResult.GameOver;
            }

            FillEnemyCells();
            var result = _validator.CanBuild(Map, cell, _enemyCells);
            if (result != PlacementResult.Ok)
            {
                return result;
            }

            return Economy.CanAfford(Balance.Tower(kind).Cost) ? PlacementResult.Ok : PlacementResult.NotEnoughGold;
        }

        public PlacementResult TryPlace(TowerKind kind, GridCoord cell)
        {
            var result = EvaluatePlacement(kind, cell);
            if (result != PlacementResult.Ok)
            {
                return result;
            }

            var stats = Balance.Tower(kind);
            Economy.TrySpend(stats.Cost);
            var tower = new Tower
            {
                Id = _nextTowerId++,
                Stats = stats,
                Cell = cell,
                Cooldown = 0f,
                Mode = TargetMode.First,
                Invested = stats.Cost,
            };
            Map.Set(cell, kind == TowerKind.Wall ? CellType.Wall : CellType.Tower);
            _towerAt[Map.IndexOf(cell)] = tower;
            Towers.Add(tower);
            RefreshFlow();
            Emit(BattleEventType.TowerBuilt, tower.Id, (int)kind, cell.X, cell.Y);
            return PlacementResult.Ok;
        }

        /// <summary>Sells the building on a cell for the refund rate. Opening a cell can never break connectivity.</summary>
        public bool Sell(GridCoord cell)
        {
            var tower = TowerAt(cell);
            if (tower == null || Phase != BattlePhase.Playing)
            {
                return false;
            }

            Economy.Earn(Balance.SellValue(tower.Invested));
            _towerAt[Map.IndexOf(cell)] = null;
            Towers.Remove(tower);
            Map.Set(cell, CellType.Empty);
            RefreshFlow();
            Emit(BattleEventType.TowerSold, tower.Id, (int)tower.Stats.Kind, cell.X, cell.Y);
            return true;
        }

        public bool CanStartNextWave => Phase == BattlePhase.Playing && _waves.CanStartNext;

        /// <summary>Starts the next wave; during the inter-wave countdown this is an early call that pays a gold bonus.</summary>
        public bool StartNextWave()
        {
            if (!CanStartNextWave)
            {
                return false;
            }

            var bonus = _waves.State == WaveState.Countdown
                ? (int)Math.Ceiling(_waves.CountdownRemaining * EarlyCallGoldPerSecond)
                : 0;
            var index = _waves.WavesStarted;
            _waves.StartNext();
            Economy.Earn(bonus);
            Emit(BattleEventType.WaveStarted, index, bonus, 0f, 0f);
            return true;
        }

        public void SetTargetMode(GridCoord cell, TargetMode mode)
        {
            var tower = TowerAt(cell);
            if (tower != null)
            {
                tower.Mode = mode;
            }
        }

        /// <summary>
        /// Route from a spawn to the base if <paramref name="hypotheticalBlock"/> were built (use (-1,-1) for none).
        /// Returns step count or -1 when sealed. Appends cells to <paramref name="output"/>.
        /// </summary>
        public int PreviewRoute(int spawnIndex, GridCoord hypotheticalBlock, List<GridCoord> output)
        {
            return _validator.PreviewPath(Map, hypotheticalBlock, Map.Spawns[spawnIndex], output);
        }

        // ---------------------------------------------------------------- simulation

        public void Tick(float dt)
        {
            if (Phase != BattlePhase.Playing)
            {
                return;
            }

            Time += dt;
            _spawnBuffer.Clear();
            _waves.Tick(dt, Enemies.Count, _spawnBuffer);
            for (var i = 0; i < _spawnBuffer.Count; i++)
            {
                SpawnEnemy(_spawnBuffer[i]);
            }

            RefreshFlow();
            MoveEnemies(dt);
            FireTowers(dt);
            AdvanceShells(dt);
            PayClearBonuses();
            CheckEnd();
        }

        private void SpawnEnemy(SpawnRequest request)
        {
            var spawn = Map.Spawns[Math.Min(request.SpawnIndex, Map.Spawns.Count - 1)];
            var enemy = _enemyPool.Count > 0 ? _enemyPool.Pop() : new Enemy();
            var stats = Balance.Enemy(request.Kind);
            enemy.Id = _nextEnemyId++;
            enemy.WaveIndex = request.WaveIndex;
            enemy.Stats = stats;
            enemy.Hp = stats.MaxHp;
            enemy.X = spawn.X;
            enemy.Y = spawn.Y;
            enemy.Cell = spawn;
            enemy.Target = _flow.TryGetNext(spawn, out var next) ? next : spawn;
            enemy.Alive = true;
            Enemies.Add(enemy);
            _aliveByWave[request.WaveIndex]++;
            Emit(BattleEventType.EnemySpawned, enemy.Id, (int)request.Kind, enemy.X, enemy.Y);
        }

        private void RefreshFlow()
        {
            if (_flow.ComputedVersion != Map.Version)
            {
                _flow.Compute(Map);
            }
        }

        private void MoveEnemies(float dt)
        {
            for (var i = Enemies.Count - 1; i >= 0; i--)
            {
                var enemy = Enemies[i];
                var budget = enemy.Stats.Speed * dt;
                while (budget > 0f)
                {
                    if (enemy.Cell == Map.Base && enemy.Target == enemy.Cell)
                    {
                        break;
                    }

                    var dx = enemy.Target.X - enemy.X;
                    var dy = enemy.Target.Y - enemy.Y;
                    var distance = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (distance > budget)
                    {
                        enemy.X += dx / distance * budget;
                        enemy.Y += dy / distance * budget;
                        budget = 0f;
                        break;
                    }

                    enemy.X = enemy.Target.X;
                    enemy.Y = enemy.Target.Y;
                    enemy.Cell = enemy.Target;
                    budget -= distance;
                    if (enemy.Cell == Map.Base)
                    {
                        break;
                    }

                    if (_flow.TryGetNext(enemy.Cell, out var next))
                    {
                        enemy.Target = next;
                    }
                    else
                    {
                        budget = 0f;
                    }
                }

                if (enemy.Cell == Map.Base && enemy.Target == enemy.Cell)
                {
                    Leak(i, enemy);
                }
            }
        }

        private void Leak(int index, Enemy enemy)
        {
            Economy.LoseLives(enemy.Stats.LeakDamage);
            Leaks++;
            Emit(BattleEventType.EnemyLeaked, enemy.Id, enemy.Stats.LeakDamage, enemy.X, enemy.Y);
            RemoveEnemy(index, enemy);
        }

        private void RemoveEnemy(int index, Enemy enemy)
        {
            enemy.Alive = false;
            _aliveByWave[enemy.WaveIndex]--;
            var last = Enemies.Count - 1;
            Enemies[index] = Enemies[last];
            Enemies.RemoveAt(last);
            _enemyPool.Push(enemy);
        }

        private void FireTowers(float dt)
        {
            for (var i = 0; i < Towers.Count; i++)
            {
                var tower = Towers[i];
                if (!tower.Stats.CanShoot)
                {
                    continue;
                }

                tower.Cooldown -= dt;
                if (tower.Cooldown > 0f)
                {
                    continue;
                }

                var target = FindTarget(tower);
                if (target == null)
                {
                    tower.Cooldown = 0f;
                    continue;
                }

                tower.Cooldown += tower.Stats.FireInterval;
                if (tower.Cooldown < 0f)
                {
                    tower.Cooldown = 0f;
                }

                Fire(tower, target);
            }
        }

        private Enemy FindTarget(Tower tower)
        {
            Enemy best = null;
            var bestScore = float.MinValue;
            var range = tower.Stats.Range;
            var rangeSq = range * range;
            var minSq = tower.Stats.MinRange * tower.Stats.MinRange;
            for (var i = 0; i < Enemies.Count; i++)
            {
                var enemy = Enemies[i];
                var dx = enemy.X - tower.Cell.X;
                var dy = enemy.Y - tower.Cell.Y;
                var distSq = dx * dx + dy * dy;
                if (distSq > rangeSq || distSq < minSq)
                {
                    continue;
                }

                float score;
                if (tower.Mode == TargetMode.Strongest)
                {
                    score = enemy.Hp;
                }
                else
                {
                    var remaining = _flow.Distance(enemy.Target);
                    var tx = enemy.Target.X - enemy.X;
                    var ty = enemy.Target.Y - enemy.Y;
                    score = -(remaining + (float)Math.Sqrt(tx * tx + ty * ty));
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    best = enemy;
                }
            }

            return best;
        }

        private void Fire(Tower tower, Enemy target)
        {
            var stats = tower.Stats;
            if (!stats.IsLobbed)
            {
                Emit(BattleEventType.TowerFired, tower.Id, target.Id, tower.Cell.X, tower.Cell.Y, target.X, target.Y);
                ApplyDamage(target, stats.Damage, stats.DamageType);
                return;
            }

            var dx = target.X - tower.Cell.X;
            var dy = target.Y - tower.Cell.Y;
            var flight = (float)Math.Sqrt(dx * dx + dy * dy) / stats.ProjectileSpeed;
            PredictPosition(target, flight, out var ix, out var iy);
            _shells.Add(new Shell
            {
                TowerId = tower.Id,
                ImpactX = ix,
                ImpactY = iy,
                TimeLeft = flight,
                Damage = stats.Damage,
                DamageType = stats.DamageType,
                Splash = stats.SplashRadius,
            });
            Emit(BattleEventType.ShellLaunched, tower.Id, (int)(flight * 1000f), tower.Cell.X, tower.Cell.Y, ix, iy);
            Emit(BattleEventType.TowerFired, tower.Id, target.Id, tower.Cell.X, tower.Cell.Y, ix, iy);
        }

        private void PredictPosition(Enemy enemy, float seconds, out float x, out float y)
        {
            var dx = enemy.Target.X - enemy.X;
            var dy = enemy.Target.Y - enemy.Y;
            var distance = (float)Math.Sqrt(dx * dx + dy * dy);
            if (distance < ArriveEpsilon)
            {
                x = enemy.X;
                y = enemy.Y;
                return;
            }

            var travel = Math.Min(distance, enemy.Stats.Speed * seconds);
            x = enemy.X + dx / distance * travel;
            y = enemy.Y + dy / distance * travel;
        }

        private void AdvanceShells(float dt)
        {
            for (var i = _shells.Count - 1; i >= 0; i--)
            {
                var shell = _shells[i];
                shell.TimeLeft -= dt;
                if (shell.TimeLeft > 0f)
                {
                    _shells[i] = shell;
                    continue;
                }

                _shells.RemoveAt(i);
                Emit(BattleEventType.ShellImpact, shell.TowerId, 0, shell.ImpactX, shell.ImpactY);
                var radiusSq = shell.Splash * shell.Splash;
                for (var e = Enemies.Count - 1; e >= 0; e--)
                {
                    var enemy = Enemies[e];
                    var dx = enemy.X - shell.ImpactX;
                    var dy = enemy.Y - shell.ImpactY;
                    if (dx * dx + dy * dy <= radiusSq)
                    {
                        ApplyDamage(enemy, shell.Damage, shell.DamageType);
                    }
                }
            }
        }

        private void ApplyDamage(Enemy enemy, float damage, DamageType type)
        {
            if (!enemy.Alive)
            {
                return;
            }

            enemy.Hp -= damage * DamageTable.Multiplier(type, enemy.Stats.Armor);
            if (enemy.Hp > 0f)
            {
                return;
            }

            Economy.Earn(enemy.Stats.Reward);
            Kills++;
            Emit(BattleEventType.EnemyKilled, enemy.Id, enemy.Stats.Reward, enemy.X, enemy.Y);
            var index = Enemies.IndexOf(enemy);
            RemoveEnemy(index, enemy);
        }

        private void PayClearBonuses()
        {
            for (var w = 0; w < _waves.WavesStarted; w++)
            {
                if (_clearPaid[w] || !_waves.IsSpawningDone(w) || _aliveByWave[w] > 0)
                {
                    continue;
                }

                _clearPaid[w] = true;
                var bonus = _level.Waves[w].ClearBonus;
                Economy.Earn(bonus);
                Emit(BattleEventType.WaveCleared, w, bonus, 0f, 0f);
            }
        }

        private void CheckEnd()
        {
            if (Economy.Lives <= 0)
            {
                Phase = BattlePhase.Lost;
                Emit(BattleEventType.Lost, 0, 0, 0f, 0f);
            }
            else if (_waves.State == WaveState.Completed)
            {
                Phase = BattlePhase.Won;
                Emit(BattleEventType.Won, 0, Stars, 0f, 0f);
            }
        }

        private void FillEnemyCells()
        {
            _enemyCells.Clear();
            for (var i = 0; i < Enemies.Count; i++)
            {
                var enemy = Enemies[i];
                _enemyCells.Add(enemy.Cell);
                if (enemy.Target != enemy.Cell)
                {
                    _enemyCells.Add(enemy.Target);
                }
            }
        }

        private void Emit(BattleEventType type, int id, int other, float x, float y, float x2 = 0f, float y2 = 0f)
        {
            if (!RecordEvents)
            {
                return;
            }

            Events.Add(new BattleEvent { Type = type, Id = id, Other = other, X = x, Y = y, X2 = x2, Y2 = y2 });
        }
    }
}
