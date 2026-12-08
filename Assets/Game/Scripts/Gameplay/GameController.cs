using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>
    /// Owns the campaign flow and the running battle: stage select vs. battle, fixed-step simulation loop, views,
    /// camera, progress saving and the optional demo autopilot. Input and UI talk to <see cref="Battle"/> through this object.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        public const float SimStep = 0.05f;
        public const int MaxStepsPerFrame = 12;
        private const float AutopilotInterval = 0.5f;

        private float _accumulator;
        private float _autopilotTimer;
        private GreedyBot _autopilot;
        private MaterialLibrary _materials;
        private Camera _camera;
        private bool _resultRecorded;

        public GameCatalog Catalog { get; private set; }

        public StageDef[] Stages { get; private set; }

        public CampaignProgress Progress { get; private set; }

        public Battle Battle { get; private set; }

        public GridSpace Space { get; private set; }

        public PlaceholderArt Art { get; private set; }

        public BattleView BattleView { get; private set; }

        public OverlayView Overlay { get; private set; }

        public CameraRig CameraRig { get; private set; }

        public SlotSession Session { get; private set; }

        /// <summary>True while a stage is being played; false on the stage-select screen.</summary>
        public bool InBattle => Battle != null;

        public int StageIndex { get; private set; } = -1;

        /// <summary>The finished battle unlocked the following stage for the first time.</summary>
        public bool UnlockedNextStage { get; private set; }

        public bool Paused { get; set; }

        /// <summary>Simulation speed (1-3x). Applies to the sim clock only.</summary>
        public int SpeedMultiplier { get; set; } = 1;

        public bool AutopilotEnabled
        {
            get => _autopilot != null;
            set => _autopilot = value ? (_autopilot ?? GreedyBot.Default()) : null;
        }

        public static GameController Create(Shader lit, Shader unlit, Camera camera)
        {
            var go = new GameObject("Game");
            var controller = go.AddComponent<GameController>();
            controller.Initialize(lit, unlit, camera);
            return controller;
        }

        private void Initialize(Shader lit, Shader unlit, Camera camera)
        {
            _materials = new MaterialLibrary(lit, unlit);
            _camera = camera;
            Catalog = GameCatalog.LoadOrDefault();
            Stages = Catalog.CreateStageDefs();
            Progress = ProgressStore.Load(Stages.Length);
            CameraRig = gameObject.AddComponent<CameraRig>();
            CameraRig.Initialize(_camera, new GridSpace(10f, 12f));
            ShowMenu();
        }

        /// <summary>Starts a stage if it is unlocked. Returns false for locked or unknown stages.</summary>
        public bool StartStage(int index)
        {
            if (index < 0 || index >= Stages.Length || !Progress.IsUnlocked(index))
            {
                return false;
            }

            ClearScene();
            StageIndex = index;
            var stage = Stages[index];
            Battle = new Battle(stage, Catalog.CreateBalance());
            Session = new SlotSession(Battle);
            Paused = false;
            SpeedMultiplier = 1;
            _resultRecorded = false;
            UnlockedNextStage = false;
            _accumulator = 0f;
            _autopilotTimer = 0f;
            if (_autopilot != null)
            {
                _autopilot = GreedyBot.Default();
            }

            Space = new GridSpace(stage.Width, stage.Height);
            Art = new PlaceholderArt(_materials);

            var mapGo = new GameObject("Map");
            mapGo.transform.SetParent(transform, false);
            mapGo.AddComponent<MapView>().Build(Battle, Space, Art);

            var fxGo = new GameObject("Effects");
            fxGo.transform.SetParent(transform, false);
            var fx = fxGo.AddComponent<EffectsView>();
            fx.Build(Art);

            var overlayGo = new GameObject("Overlay");
            overlayGo.transform.SetParent(transform, false);
            Overlay = overlayGo.AddComponent<OverlayView>();
            Overlay.Build(Space, Art);

            var battleGo = new GameObject("Battle");
            battleGo.transform.SetParent(transform, false);
            BattleView = battleGo.AddComponent<BattleView>();
            BattleView.Initialize(Battle, Space, Art, Catalog, fx, CameraRig.Pitch);

            CameraRig.SetSpace(Space);
            return true;
        }

        public void Restart()
        {
            if (StageIndex >= 0)
            {
                StartStage(StageIndex);
            }
        }

        public bool HasNextStage => StageIndex >= 0 && Progress.HasNextStage(StageIndex) && Progress.IsUnlocked(StageIndex + 1);

        public void StartNextStage()
        {
            if (HasNextStage)
            {
                StartStage(StageIndex + 1);
            }
        }

        public void ExitToMenu()
        {
            ShowMenu();
        }

        private void ShowMenu()
        {
            ClearScene();
            StageIndex = -1;
            Paused = false;
        }

        private void ClearScene()
        {
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.GetComponent<CameraRig>() != null || child.name == "Background Camera")
                {
                    continue;
                }

                Destroy(child.gameObject);
            }

            Battle = null;
            Session = null;
            BattleView = null;
            Overlay = null;
        }

        private void Update()
        {
            if (Battle == null)
            {
                return;
            }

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
            RecordResult();
        }

        private void RecordResult()
        {
            if (_resultRecorded || Battle.Phase == BattlePhase.Playing)
            {
                return;
            }

            _resultRecorded = true;
            UnlockedNextStage = Progress.RecordResult(StageIndex, Battle.Phase == BattlePhase.Won, Battle.Stars);
            ProgressStore.Save(Progress);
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
