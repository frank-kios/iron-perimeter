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
    /// Complete headless tower-defense simulation: fixed enemy paths, fixed build slots, waves, enemies, towers,
    /// shells and economy. Views (Gameplay assembly) only read this state and the <see cref="Events"/> list.
    /// </summary>
    public sealed class Battle
    {
        public const float EarlyCallGoldPerSecond = 1f;

        private readonly StageDef _stage;
        private readonly WaveController _waves;
        private readonly EnemyPath[] _paths;
        private readonly BuildSlot[] _slots;
        private readonly List<SpawnRequest> _spawnBuffer = new List<SpawnRequest>(16);
        private readonly Stack<Enemy> _enemyPool = new Stack<Enemy>();
        private readonly List<Shell> _shells = new List<Shell>(32);
        private readonly int[] _aliveByWave;
        private readonly bool[] _clearPaid;
        private int _nextEnemyId = 1;
        private int _nextTowerId = 1;

        public Battle(StageDef stage, BalanceData balance, bool recordEvents = true)
        {
            var problems = stage.Validate();
            if (problems.Count > 0)
            {
                throw new ArgumentException("Stage '" + stage.Name + "' is invalid: " + string.Join("; ", problems));
            }

            _stage = stage;
            Balance = balance;
            RecordEvents = recordEvents;
            _waves = new WaveController(stage.Waves, stage.InterWaveDelay);
            Economy = new Economy(stage.StartGold, stage.StartLives);
            _aliveByWave = new int[stage.Waves.Length];
            _clearPaid = new bool[stage.Waves.Length];
            _paths = new EnemyPath[stage.Paths.Length];
            for (var i = 0; i < _paths.Length; i++)
            {
                _paths[i] = new EnemyPath(stage.Paths[i]);
            }

            _slots = new BuildSlot[stage.Slots.Length];
            for (var i = 0; i < _slots.Length; i++)
            {
                _slots[i] = new BuildSlot { Index = i, X = stage.Slots[i].X, Y = stage.Slots[i].Y };
            }
        }

        public StageDef Stage => _stage;

        public BalanceData Balance { get; }

        public Economy Economy { get; }

        public WaveController Waves => _waves;

        public IReadOnlyList<EnemyPath> Paths => _paths;

        public IReadOnlyList<BuildSlot> Slots => _slots;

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

        public Tower TowerInSlot(int slot) => slot >= 0 && slot < _slots.Length ? _slots[slot].Tower : null;

        // ---------------------------------------------------------------- player actions

        public ActionResult EvaluateBuild(int slot, TowerKind kind)
        {
            if (Phase != BattlePhase.Playing)
            {
                return ActionResult.GameOver;
            }

            if (slot < 0 || slot >= _slots.Length)
            {
                return ActionResult.InvalidSlot;
            }

            if (_slots[slot].Tower != null)
            {
                return ActionResult.SlotOccupied;
            }

            return Economy.CanAfford(Balance.Tower(kind).Cost) ? ActionResult.Ok : ActionResult.NotEnoughGold;
        }

        public ActionResult TryBuild(int slot, TowerKind kind)
        {
            var result = EvaluateBuild(slot, kind);
            if (result != ActionResult.Ok)
            {
                return result;
            }

            var stats = Balance.Tower(kind);
            Economy.TrySpend(stats.Cost);
            PlaceTower(_slots[slot], stats);
            return ActionResult.Ok;
        }

        public ActionResult EvaluateUpgrade(int slot)
        {
            if (Phase != BattlePhase.Playing)
            {
                return ActionResult.GameOver;
            }

            if (slot < 0 || slot >= _slots.Length)
            {
                return ActionResult.InvalidSlot;
            }

            var tower = _slots[slot].Tower;
            if (tower == null)
            {
                return ActionResult.SlotEmpty;
            }

            if (tower.Level >= Balance.MaxLevel)
            {
                return ActionResult.MaxLevel;
            }

            return Economy.CanAfford(Balance.UpgradeCost(tower.Kind, tower.Level)) ? ActionResult.Ok : ActionResult.NotEnoughGold;
        }

        public ActionResult TryUpgrade(int slot)
        {
            var result = EvaluateUpgrade(slot);
            if (result != ActionResult.Ok)
            {
                return result;
            }

            var tower = _slots[slot].Tower;
            var next = Balance.Tower(tower.Kind, tower.Level + 1);
            Economy.TrySpend(next.Cost);
            tower.Stats = next;
            tower.Invested += next.Cost;
            Emit(BattleEventType.TowerUpgraded, tower.Id, tower.Level, tower.X, tower.Y);
            return ActionResult.Ok;
        }

        /// <summary>Gold the player gets back for a tower in this slot (sell or swap), or 0 if the slot is empty.</summary>
        public int RefundFor(int slot)
        {
            var tower = TowerInSlot(slot);
            return tower == null ? 0 : Balance.SellValue(tower.Invested);
        }

        /// <summary>Validation for swapping the tower in a slot to another type: refund first, then pay for a fresh level-1 tower.</summary>
        public ActionResult EvaluateSwap(int slot, TowerKind kind)
        {
            if (Phase != BattlePhase.Playing)
            {
                return ActionResult.GameOver;
            }

            if (slot < 0 || slot >= _slots.Length)
            {
                return ActionResult.InvalidSlot;
            }

            var tower = _slots[slot].Tower;
            if (tower == null)
            {
                return ActionResult.SlotEmpty;
            }

            if (tower.Kind == kind)
            {
                return ActionResult.SameKind;
            }

            return Economy.Gold + Balance.SellValue(tower.Invested) >= Balance.Tower(kind).Cost
                ? ActionResult.Ok
                : ActionResult.NotEnoughGold;
        }

        /// <summary>Net gold change of a swap (negative = the player pays). Use only on occupied slots.</summary>
        public int SwapNetCost(int slot, TowerKind kind) => Balance.Tower(kind).Cost - RefundFor(slot);

        public ActionResult TrySwap(int slot, TowerKind kind)
        {
            var result = EvaluateSwap(slot, kind);
            if (result != ActionResult.Ok)
            {
                return result;
            }

            var target = _slots[slot];
            RemoveTower(target, true);
            Economy.TrySpend(Balance.Tower(kind).Cost);
            PlaceTower(target, Balance.Tower(kind));
            return ActionResult.Ok;
        }

        public ActionResult Sell(int slot)
        {
            if (Phase != BattlePhase.Playing)
            {
                return ActionResult.GameOver;
            }

            if (slot < 0 || slot >= _slots.Length)
            {
                return ActionResult.InvalidSlot;
            }

            if (_slots[slot].Tower == null)
            {
                return ActionResult.SlotEmpty;
            }

            RemoveTower(_slots[slot], true);
            return ActionResult.Ok;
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

        public void SetTargetMode(int slot, TargetMode mode)
        {
            var tower = TowerInSlot(slot);
            if (tower != null)
            {
                tower.Mode = mode;
            }
        }

        private void PlaceTower(BuildSlot slot, TowerStats stats)
        {
            var tower = new Tower
            {
                Id = _nextTowerId++,
                SlotIndex = slot.Index,
                Stats = stats,
                X = slot.X,
                Y = slot.Y,
                Cooldown = 0f,
                Mode = TargetMode.First,
                Invested = stats.Cost,
            };
            slot.Tower = tower;
            Towers.Add(tower);
            Emit(BattleEventType.TowerBuilt, tower.Id, (int)stats.Kind, tower.X, tower.Y);
        }

        private void RemoveTower(BuildSlot slot, bool refund)
        {
            var tower = slot.Tower;
            if (refund)
            {
                Economy.Earn(Balance.SellValue(tower.Invested));
            }

            slot.Tower = null;
            Towers.Remove(tower);
            Emit(BattleEventType.TowerSold, tower.Id, (int)tower.Kind, tower.X, tower.Y);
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

            MoveEnemies(dt);
            FireTowers(dt);
            AdvanceShells(dt);
            PayClearBonuses();
            CheckEnd();
        }

        private void SpawnEnemy(SpawnRequest request)
        {
            var pathIndex = Math.Min(request.SpawnIndex, _paths.Length - 1);
            var enemy = _enemyPool.Count > 0 ? _enemyPool.Pop() : new Enemy();
            var stats = Balance.Enemy(request.Kind);
            enemy.Id = _nextEnemyId++;
            enemy.WaveIndex = request.WaveIndex;
            enemy.PathIndex = pathIndex;
            enemy.Stats = stats;
            enemy.MaxHp = stats.MaxHp * _stage.EnemyHpScale;
            enemy.Hp = enemy.MaxHp;
            enemy.Distance = 0f;
            _paths[pathIndex].Sample(0f, out enemy.X, out enemy.Y, out enemy.DirX, out enemy.DirY);
            enemy.Alive = true;
            Enemies.Add(enemy);
            _aliveByWave[request.WaveIndex]++;
            Emit(BattleEventType.EnemySpawned, enemy.Id, (int)request.Kind, enemy.X, enemy.Y);
        }

        private void MoveEnemies(float dt)
        {
            for (var i = Enemies.Count - 1; i >= 0; i--)
            {
                var enemy = Enemies[i];
                var path = _paths[enemy.PathIndex];
                enemy.Distance += enemy.Stats.Speed * dt;
                if (enemy.Distance >= path.Length)
                {
                    path.Sample(path.Length, out enemy.X, out enemy.Y, out enemy.DirX, out enemy.DirY);
                    Leak(i, enemy);
                    continue;
                }

                path.Sample(enemy.Distance, out enemy.X, out enemy.Y, out enemy.DirX, out enemy.DirY);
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
                var dx = enemy.X - tower.X;
                var dy = enemy.Y - tower.Y;
                var distSq = dx * dx + dy * dy;
                if (distSq > rangeSq || distSq < minSq)
                {
                    continue;
                }

                var score = tower.Mode == TargetMode.Strongest ? enemy.Hp : enemy.Distance;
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
                Emit(BattleEventType.TowerFired, tower.Id, target.Id, tower.X, tower.Y, target.X, target.Y);
                ApplyDamage(target, stats.Damage, stats.DamageType);
                return;
            }

            var dx = target.X - tower.X;
            var dy = target.Y - tower.Y;
            var flight = (float)Math.Sqrt(dx * dx + dy * dy) / stats.ProjectileSpeed;
            var predicted = _paths[target.PathIndex].PositionAt(target.Distance + target.Stats.Speed * flight);
            _shells.Add(new Shell
            {
                TowerId = tower.Id,
                ImpactX = predicted.X,
                ImpactY = predicted.Y,
                TimeLeft = flight,
                Damage = stats.Damage,
                DamageType = stats.DamageType,
                Splash = stats.SplashRadius,
            });
            Emit(BattleEventType.ShellLaunched, tower.Id, (int)(flight * 1000f), tower.X, tower.Y, predicted.X, predicted.Y);
            Emit(BattleEventType.TowerFired, tower.Id, target.Id, tower.X, tower.Y, predicted.X, predicted.Y);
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
                var bonus = _stage.Waves[w].ClearBonus;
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
