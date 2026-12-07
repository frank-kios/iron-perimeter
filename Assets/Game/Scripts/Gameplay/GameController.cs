using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>
    /// Owns one running battle: fixed-step simulation loop, views, camera and the optional demo autopilot.
    /// Input and UI (M1d) talk to <see cref="Battle"/> through this object.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        public const float SimStep = 0.05f;
        public const int MaxStepsPerFrame = 12;
        private const float AutopilotInterval = 0.5f;

        private float _accumulator;
        private float _autopilotTimer;
        private GreedyBot _autopilot;

        public GameCatalog Catalog { get; private set; }

        public Battle Battle { get; private set; }

        public GridSpace Space { get; private set; }

        public PlaceholderArt Art { get; private set; }

        public BattleView BattleView { get; private set; }

        public OverlayView Overlay { get; private set; }

        public CameraRig CameraRig { get; private set; }

        public BuildSession Session { get; private set; }

        public bool Paused { get; set; }

        /// <summary>Simulation speed (1-3x). Applies to the sim clock only.</summary>
        public int SpeedMultiplier { get; set; } = 1;

        public bool AutopilotEnabled
        {
            get => _autopilot != null;
            set => _autopilot = value ? (_autopilot ?? GreedyBot.Default()) : null;
        }

        public int LevelIndex { get; private set; }

        public static GameController Create(Shader lit, Shader unlit, Camera camera, int levelIndex = 0)
        {
            var go = new GameObject("Game");
            var controller = go.AddComponent<GameController>();
            controller.Initialize(lit, unlit, camera, levelIndex);
            return controller;
        }

        public void Restart() => Initialize(null, null, null, LevelIndex);

        private MaterialLibrary _materials;
        private Camera _camera;

        private void Initialize(Shader lit, Shader unlit, Camera camera, int levelIndex)
        {
            if (_materials == null)
            {
                _materials = new MaterialLibrary(lit, unlit);
                _camera = camera;
                Catalog = GameCatalog.LoadOrDefault();
            }
            else
            {
                for (var i = transform.childCount - 1; i >= 0; i--)
                {
                    Destroy(transform.GetChild(i).gameObject);
                }
            }

            LevelIndex = Mathf.Clamp(levelIndex, 0, Catalog.levels.Length - 1);
            var level = Catalog.levels[LevelIndex].ToLevelDef();
            Battle = new Battle(level, Catalog.CreateBalance());
            Session = new BuildSession(Battle);
            Paused = false;
            SpeedMultiplier = 1;
            Space = new GridSpace(Battle.Map.Width, Battle.Map.Height);
            Art = new PlaceholderArt(_materials);
            _accumulator = 0f;
            _autopilotTimer = 0f;
            if (_autopilot != null)
            {
                _autopilot = GreedyBot.Default();
            }

            var mapGo = new GameObject("Map");
            mapGo.transform.SetParent(transform, false);
            mapGo.AddComponent<MapView>().Build(Battle.Map, Space, Art);

            var fxGo = new GameObject("Effects");
            fxGo.transform.SetParent(transform, false);
            var fx = fxGo.AddComponent<EffectsView>();
            fx.Build(Art);

            var overlayGo = new GameObject("Overlay");
            overlayGo.transform.SetParent(transform, false);
            Overlay = overlayGo.AddComponent<OverlayView>();
            Overlay.Build(Space, Art, Catalog);

            var battleGo = new GameObject("Battle");
            battleGo.transform.SetParent(transform, false);
            BattleView = battleGo.AddComponent<BattleView>();
            BattleView.Initialize(Battle, Space, Art, Catalog, fx, CameraRig.Pitch);

            if (CameraRig == null)
            {
                CameraRig = gameObject.AddComponent<CameraRig>();
                CameraRig.Initialize(_camera, Space);
            }
            else
            {
                CameraRig.ResetView();
            }
        }

        private void Update()
        {
            if (!Paused)
            {
                _accumulator += Time.deltaTime * SpeedMultiplier;
                var steps = 0;
                while (_accumulator >= SimStep && steps < MaxStepsPerFrame)
                {
                    _accumulator -= SimStep;
                    steps++;
                    RunAutopilot();
                    Battle.Tick(SimStep);
                }

                if (steps == MaxStepsPerFrame)
                {
                    _accumulator = 0f;
                }
            }

            BattleView.Sync(Time.deltaTime);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && Battle != null && Battle.Phase == BattlePhase.Playing)
            {
                Paused = true;
            }
        }

        private void RunAutopilot()
        {
            if (_autopilot == null)
            {
                return;
            }

            _autopilotTimer -= SimStep;
            if (_autopilotTimer <= 0f)
            {
                _autopilotTimer = AutopilotInterval;
                _autopilot.Step(Battle);
            }
        }
    }
}
