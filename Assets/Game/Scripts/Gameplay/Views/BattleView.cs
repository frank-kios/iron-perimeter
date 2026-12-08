using System.Collections.Generic;
using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>
    /// Renders a <see cref="Battle"/>: syncs pooled enemy/tower views from simulation state each frame and turns
    /// simulation events into effects. Never mutates the simulation.
    /// </summary>
    public sealed class BattleView : MonoBehaviour
    {
        private sealed class TowerEntry
        {
            public GameObject Root;
            public Transform Turret;
            public Quaternion TurretBase;
            public float Yaw;
            public float TargetYaw;
            public int Stamp;
            public TowerKind Kind;
            public int Level;
            public float Splash;
            public Transform[] Pips;
        }

        private const float EnemyFollowRate = 30f;
        private const float TurnRate = 14f;

        private readonly Dictionary<int, EnemyView> _enemies = new Dictionary<int, EnemyView>(64);
        private readonly Dictionary<int, int> _enemyStamp = new Dictionary<int, int>(64);
        private readonly Dictionary<int, TowerEntry> _towers = new Dictionary<int, TowerEntry>(32);
        private readonly Stack<EnemyView>[] _enemyPools = new Stack<EnemyView>[3];
        private readonly Stack<TowerEntry>[] _towerPools = new Stack<TowerEntry>[3];
        private readonly List<int> _stale = new List<int>(16);

        private Battle _battle;
        private GridSpace _space;
        private PlaceholderArt _art;
        private GameCatalog _catalog;
        private EffectsView _fx;
        private Quaternion _billboard;
        private int _stamp;

        public void Initialize(Battle battle, GridSpace space, PlaceholderArt art, GameCatalog catalog, EffectsView fx, float cameraPitch)
        {
            _battle = battle;
            _space = space;
            _art = art;
            _catalog = catalog;
            _fx = fx;
            _billboard = Quaternion.Euler(cameraPitch, 0f, 0f);
            for (var i = 0; i < _enemyPools.Length; i++)
            {
                _enemyPools[i] = new Stack<EnemyView>();
            }

            for (var i = 0; i < _towerPools.Length; i++)
            {
                _towerPools[i] = new Stack<TowerEntry>();
            }
        }

        public int ActiveEnemyViews => _enemies.Count;

        public int ActiveTowerViews => _towers.Count;

        /// <summary>Call once per rendered frame after the simulation has been advanced.</summary>
        public void Sync(float deltaTime)
        {
            _stamp++;
            SyncTowers();
            ConsumeEvents();
            SyncEnemies(deltaTime);
            RotateTurrets(deltaTime);
        }

        private void SyncTowers()
        {
            var towers = _battle.Towers;
            for (var i = 0; i < towers.Count; i++)
            {
                var tower = towers[i];
                if (!_towers.TryGetValue(tower.Id, out var entry))
                {
                    entry = AcquireTower(tower);
                    _towers[tower.Id] = entry;
                }

                entry.Stamp = _stamp;
                if (entry.Level != tower.Level)
                {
                    ApplyLevel(entry, tower);
                }
            }

            _stale.Clear();
            foreach (var pair in _towers)
            {
                if (pair.Value.Stamp != _stamp)
                {
                    _stale.Add(pair.Key);
                }
            }

            for (var i = 0; i < _stale.Count; i++)
            {
                var entry = _towers[_stale[i]];
                entry.Root.SetActive(false);
                _towerPools[(int)entry.Kind].Push(entry);
                _towers.Remove(_stale[i]);
            }
        }

        private TowerEntry AcquireTower(Tower tower)
        {
            var kind = tower.Stats.Kind;
            var pool = _towerPools[(int)kind];
            var entry = pool.Count > 0 ? pool.Pop() : CreateTowerEntry(kind);
            entry.Root.transform.position = _space.ToWorld(tower.X, tower.Y);
            entry.Root.SetActive(true);
            ApplyLevel(entry, tower);
            entry.Yaw = entry.TargetYaw = 0f;
            if (entry.Turret != null)
            {
                entry.Turret.localRotation = entry.TurretBase;
            }

            return entry;
        }

        private TowerEntry CreateTowerEntry(TowerKind kind)
        {
            var data = _catalog.Tower(kind);
            var root = _art.CreateTower(kind, data != null ? data.color : Color.gray, out var turret);
            root.transform.SetParent(transform, false);
            return new TowerEntry
            {
                Root = root,
                Turret = turret,
                TurretBase = turret != null ? turret.localRotation : Quaternion.identity,
                Kind = kind,
                Pips = _art.AddLevelPips(root.transform),
            };
        }

        private static void ApplyLevel(TowerEntry entry, Tower tower)
        {
            entry.Level = tower.Level;
            entry.Splash = tower.Stats.SplashRadius;
            entry.Root.transform.localScale = Vector3.one * (1f + 0.1f * (tower.Level - 1));
            for (var i = 0; i < entry.Pips.Length; i++)
            {
                entry.Pips[i].gameObject.SetActive(i < tower.Level);
            }
        }

        private void SyncEnemies(float deltaTime)
        {
            var enemies = _battle.Enemies;
            var follow = 1f - Mathf.Exp(-EnemyFollowRate * deltaTime);
            for (var i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (!_enemies.TryGetValue(enemy.Id, out var view))
                {
                    view = AcquireEnemy(enemy);
                    _enemies[enemy.Id] = view;
                    _enemyStamp[enemy.Id] = _stamp;
                }

                _enemyStamp[enemy.Id] = _stamp;
                var dx = enemy.DirX;
                var dy = enemy.DirY;
                var side = ((enemy.Id * 37) % 100) / 100f - 0.5f;
                var lateral = new Vector3(dy, 0f, -dx) * (side * 0.3f);
                var goal = _space.ToWorld(enemy.X, enemy.Y) + lateral;
                var t = view.transform;
                t.position = Vector3.Lerp(t.position, goal, follow);
                if (dx != 0 || dy != 0)
                {
                    var look = Quaternion.LookRotation(new Vector3(dx, 0f, dy));
                    t.rotation = Quaternion.Slerp(t.rotation, look, 1f - Mathf.Exp(-12f * deltaTime));
                }

                view.SetHp(enemy.Hp / enemy.MaxHp);
                view.HpBarRotation(_billboard);
            }

            _stale.Clear();
            foreach (var pair in _enemyStamp)
            {
                if (pair.Value != _stamp)
                {
                    _stale.Add(pair.Key);
                }
            }

            for (var i = 0; i < _stale.Count; i++)
            {
                var id = _stale[i];
                var view = _enemies[id];
                view.gameObject.SetActive(false);
                _enemyPools[(int)view.Kind].Push(view);
                _enemies.Remove(id);
                _enemyStamp.Remove(id);
            }
        }

        private EnemyView AcquireEnemy(Enemy enemy)
        {
            var kind = enemy.Stats.Kind;
            var pool = _enemyPools[(int)kind];
            EnemyView view;
            if (pool.Count > 0)
            {
                view = pool.Pop();
            }
            else
            {
                var data = _catalog.Enemy(kind);
                var go = _art.CreateEnemy(kind, data != null ? data.color : Color.red, out _);
                go.transform.SetParent(transform, false);
                view = go.GetComponent<EnemyView>();
                view.Kind = kind;
            }

            view.EnemyId = enemy.Id;
            view.ResetState();
            view.transform.position = _space.ToWorld(enemy.X, enemy.Y);
            view.transform.rotation = enemy.DirX != 0 || enemy.DirY != 0
                ? Quaternion.LookRotation(new Vector3(enemy.DirX, 0f, enemy.DirY))
                : Quaternion.identity;
            view.gameObject.SetActive(true);
            return view;
        }

        private void RotateTurrets(float deltaTime)
        {
            var k = 1f - Mathf.Exp(-TurnRate * deltaTime);
            foreach (var pair in _towers)
            {
                var entry = pair.Value;
                if (entry.Turret == null)
                {
                    continue;
                }

                entry.Yaw = Mathf.LerpAngle(entry.Yaw, entry.TargetYaw, k);
                entry.Turret.localRotation = Quaternion.Euler(0f, entry.Yaw, 0f) * entry.TurretBase;
            }
        }

        private void ConsumeEvents()
        {
            var events = _battle.Events;
            for (var i = 0; i < events.Count; i++)
            {
                var e = events[i];
                switch (e.Type)
                {
                    case BattleEventType.TowerFired:
                        OnTowerFired(e);
                        break;
                    case BattleEventType.ShellLaunched:
                        if (_towers.TryGetValue(e.Id, out var shooter))
                        {
                            shooter.TargetYaw = Mathf.Atan2(e.X2 - e.X, e.Y2 - e.Y) * Mathf.Rad2Deg;
                            _fx.SpawnShell(MuzzlePosition(shooter, e.X, e.Y), _space.ToWorld(e.X2, e.Y2, 0.1f), e.Other / 1000f);
                        }

                        break;
                    case BattleEventType.ShellImpact:
                        var splash = _towers.TryGetValue(e.Id, out var mortar) && mortar.Splash > 0f ? mortar.Splash : 1.1f;
                        _fx.SpawnBurst(_space.ToWorld(e.X, e.Y, 0.15f), splash, 0.35f);
                        break;
                    case BattleEventType.TowerUpgraded:
                    case BattleEventType.TowerBuilt:
                        _fx.SpawnBurst(_space.ToWorld(e.X, e.Y, 0.2f), 0.7f, 0.3f);
                        break;
                    case BattleEventType.EnemyKilled:
                        _fx.SpawnBurst(_space.ToWorld(e.X, e.Y, 0.3f), 0.28f, 0.2f);
                        break;
                }
            }

            events.Clear();
        }

        private void OnTowerFired(BattleEvent e)
        {
            if (!_towers.TryGetValue(e.Id, out var entry))
            {
                return;
            }

            var dir = new Vector3(e.X2 - e.X, 0f, e.Y2 - e.Y);
            if (dir.sqrMagnitude > 0.0001f)
            {
                entry.TargetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            }

            if (entry.Kind == TowerKind.Mortar)
            {
                return;
            }

            var from = MuzzlePosition(entry, e.X, e.Y);
            var to = _space.ToWorld(e.X2, e.Y2, 0.3f);
            if (entry.Kind == TowerKind.Sniper)
            {
                _fx.SpawnTracer(from, to, 0.09f, 0.14f);
            }
            else
            {
                _fx.SpawnTracer(from, to, 0.05f, 0.05f);
            }
        }

        private Vector3 MuzzlePosition(TowerEntry entry, float cellX, float cellY)
        {
            var height = entry.Kind == TowerKind.Sniper ? 0.85f : entry.Kind == TowerKind.Mortar ? 0.6f : 0.48f;
            var forward = Quaternion.Euler(0f, entry.TargetYaw, 0f) * Vector3.forward;
            return _space.ToWorld(cellX, cellY, height) + forward * 0.5f;
        }
    }
}
