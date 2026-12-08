using IronPerimeter.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IronPerimeter.Gameplay
{
    /// <summary>
    /// All screens, built from code. Stage select (scrollable cards with stars and locks) and the in-battle HUD:
    /// portrait = top bar + bottom action panel, landscape = top bar + right action panel. The 3D map camera is fitted
    /// into whatever space is left, so nothing overlaps the playfield. The action panel changes with the slot session:
    /// start wave, build menu, tower menu (upgrade / change type / sell) and the change-type menu.
    /// </summary>
    public sealed class GameUI : MonoBehaviour
    {
        private enum ActionId
        {
            None,
            StartWave,
            Build,
            Upgrade,
            OpenSwap,
            Swap,
            SwapBack,
            Sell,
            Target,
            Close,
        }

        private struct ActionSpec
        {
            public ActionId Id;
            public int Arg;
            public string Label;
            public bool Enabled;
            public Color Color;
            public bool FullRow;
        }

        private sealed class StageCard
        {
            public Button Button;
            public Image Background;
            public Text Number;
            public Text Name;
            public Text Info;
            public Image[] Stars;
        }

        private const float TopBarHeight = 120f;
        private const float PortraitPanelHeight = 470f;
        private const float LandscapePanelWidth = 460f;
        private const float Gap = 12f;
        private const int MaxActions = 6;
        private const float MenuHeaderHeight = 250f;

        private static readonly TowerKind[] Kinds = { TowerKind.MachineGun, TowerKind.Sniper, TowerKind.Mortar };
        private static readonly Color MenuColor = new Color(0.06f, 0.08f, 0.06f, 1f);
        private static readonly Color StarOn = new Color(1f, 0.82f, 0.2f, 1f);
        private static readonly Color StarOff = new Color(0.25f, 0.28f, 0.24f, 1f);
        private static readonly Color Unaffordable = new Color(1f, 0.55f, 0.5f);

        private GameController _game;
        private GameInput _input;
        private Canvas _canvas;
        private RectTransform _safe;

        // Battle HUD
        private RectTransform _topBar;
        private RectTransform _panel;
        private Text _goldText;
        private Text _livesText;
        private Text _waveText;
        private Text _stageText;
        private Text _statusText;
        private Button _speedButton;
        private Text _speedLabel;
        private Button _pauseButton;
        private readonly Button[] _actionButtons = new Button[MaxActions];
        private readonly Text[] _actionLabels = new Text[MaxActions];
        private readonly Image[] _actionImages = new Image[MaxActions];
        private readonly ActionSpec[] _actions = new ActionSpec[MaxActions];
        private int _actionCount;
        private int _panelKey = int.MinValue;

        // Modal
        private RectTransform _modal;
        private Text _modalTitle;
        private Text _modalBody;
        private readonly Button[] _modalButtons = new Button[3];
        private readonly Text[] _modalLabels = new Text[3];
        private string _modalKey = string.Empty;

        // Stage select
        private RectTransform _menu;
        private RectTransform _menuHeader;
        private Text _menuTitle;
        private Text _menuSubtitle;
        private RectTransform _menuScroll;
        private GridLayoutGroup _menuGrid;
        private StageCard[] _cards;

        private bool _landscape;
        private bool _wasInBattle;
        private Vector2Int _lastScreen;
        private Rect _lastSafe;
        private Vector2 _panelSize;
        private int _lastGold = int.MinValue;
        private int _lastLives = int.MinValue;

        public void Initialize(GameController game, GameInput input)
        {
            _game = game;
            _input = input;
            EnsureEventSystem();
            BuildCanvas();
            BuildStageSelect();
            BuildTopBar();
            BuildPanel();
            BuildModal();
            ApplyLayout();
            ShowScreen(_game.InBattle);
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            DontDestroyOnLoad(go);
        }

        // ------------------------------------------------------------------ construction

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("GameCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            _safe = UiKit.Rect("SafeArea", canvasGo.transform);
        }

        private void BuildTopBar()
        {
            _topBar = UiKit.Box("TopBar", _safe, UiKit.PanelColor, true);
            _goldText = UiKit.Label("Gold", _topBar, 44, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.35f), true);
            _livesText = UiKit.Label("Lives", _topBar, 44, TextAnchor.MiddleLeft, new Color(0.95f, 0.5f, 0.45f), true);
            _waveText = UiKit.Label("Wave", _topBar, 40, TextAnchor.MiddleLeft, UiKit.TextColor, true);
            _stageText = UiKit.Label("Stage", _topBar, 28, TextAnchor.UpperLeft, UiKit.DimTextColor, true);
            _speedButton = UiKit.MakeButton("Speed", _topBar, UiKit.ButtonColor, 38, out _speedLabel);
            _pauseButton = UiKit.MakeButton("Pause", _topBar, UiKit.ButtonColor, 34, out var pauseLabel);
            pauseLabel.text = "Pause";
            _speedButton.onClick.AddListener(() => _game.SpeedMultiplier = _game.SpeedMultiplier % 3 + 1);
            _pauseButton.onClick.AddListener(() => _game.Paused = true);
        }

        private void BuildPanel()
        {
            _panel = UiKit.Box("ActionPanel", _safe, UiKit.PanelColor, true);
            _statusText = UiKit.Label("Status", _panel, 32, TextAnchor.UpperLeft, UiKit.DimTextColor, true);
            for (var i = 0; i < MaxActions; i++)
            {
                var index = i;
                _actionButtons[i] = UiKit.MakeButton("Action " + i, _panel, UiKit.ButtonColor, 34, out _actionLabels[i]);
                _actionImages[i] = _actionButtons[i].GetComponent<Image>();
                _actionButtons[i].onClick.AddListener(() => OnAction(index));
                _actionButtons[i].gameObject.SetActive(false);
            }
        }

        private void BuildModal()
        {
            _modal = UiKit.Box("Modal", _safe, new Color(0f, 0f, 0f, 0.7f), true);
            UiKit.Stretch(_modal);
            var card = UiKit.Box("Card", _modal, UiKit.PanelColor, true);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(760f, 760f);
            _modalTitle = UiKit.Label("Title", card, 64, TextAnchor.MiddleCenter, UiKit.TextColor, true);
            _modalBody = UiKit.Label("Body", card, 38, TextAnchor.MiddleCenter, UiKit.DimTextColor, true);
            UiKit.Place(_modalTitle.rectTransform, 30f, 620f, 700f, 120f);
            UiKit.Place(_modalBody.rectTransform, 30f, 400f, 700f, 200f);
            for (var i = 0; i < _modalButtons.Length; i++)
            {
                _modalButtons[i] = UiKit.MakeButton("Button " + i, card, i == 0 ? UiKit.PrimaryColor : UiKit.ButtonColor, 42, out _modalLabels[i]);
                UiKit.Place(_modalButtons[i].GetComponent<RectTransform>(), 30f, 270f - i * 125f, 700f, 105f);
            }

            _modal.gameObject.SetActive(false);
        }

        private void BuildStageSelect()
        {
            _menu = UiKit.Box("StageSelect", _safe, MenuColor, true);
            _menuHeader = UiKit.Rect("Header", _menu);
            _menuTitle = UiKit.Label("Title", _menuHeader, 88, TextAnchor.LowerCenter, UiKit.TextColor, true);
            _menuTitle.text = "IRON PERIMETER";
            _menuSubtitle = UiKit.Label("Subtitle", _menuHeader, 38, TextAnchor.UpperCenter, UiKit.DimTextColor, true);

            _menuScroll = UiKit.Rect("Scroll", _menu);
            var scroll = _menuScroll.gameObject.AddComponent<ScrollRect>();
            var viewport = UiKit.Rect("Viewport", _menuScroll);
            UiKit.Stretch(viewport);
            var catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = new Color(0f, 0f, 0f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = UiKit.Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            _menuGrid = content.gameObject.AddComponent<GridLayoutGroup>();
            _menuGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            _menuGrid.constraintCount = 2;
            _menuGrid.childAlignment = TextAnchor.UpperCenter;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 60f;

            var stages = _game.Stages;
            _cards = new StageCard[stages.Length];
            for (var i = 0; i < stages.Length; i++)
            {
                _cards[i] = BuildCard(content, i);
            }
        }

        private StageCard BuildCard(RectTransform parent, int index)
        {
            var card = new StageCard();
            card.Button = UiKit.MakeButton("Stage " + (index + 1), parent, UiKit.ButtonColor, 30, out var unusedLabel);
            Destroy(unusedLabel.gameObject);
            card.Background = card.Button.GetComponent<Image>();
            var root = card.Button.GetComponent<RectTransform>();

            card.Number = UiKit.Label("Number", root, 96, TextAnchor.MiddleCenter, UiKit.TextColor, true);
            Anchor(card.Number.rectTransform, 0f, 0f, 0.22f, 1f, 6f, 6f);
            card.Name = UiKit.Label("Name", root, 44, TextAnchor.MiddleLeft, UiKit.TextColor, true);
            Anchor(card.Name.rectTransform, 0.24f, 0.56f, 0.98f, 0.96f, 0f, 0f);
            card.Info = UiKit.Label("Info", root, 28, TextAnchor.MiddleLeft, UiKit.DimTextColor, true);
            Anchor(card.Info.rectTransform, 0.24f, 0.30f, 0.98f, 0.58f, 0f, 0f);

            card.Stars = new Image[3];
            for (var s = 0; s < 3; s++)
            {
                var star = UiKit.Box("Star " + s, root, StarOff, false);
                star.anchorMin = star.anchorMax = new Vector2(0.24f, 0.17f);
                star.pivot = new Vector2(0.5f, 0.5f);
                star.sizeDelta = new Vector2(34f, 34f);
                star.anchoredPosition = new Vector2(20f + s * 56f, 0f);
                star.localRotation = Quaternion.Euler(0f, 0f, 45f);
                card.Stars[s] = star.GetComponent<Image>();
            }

            var captured = index;
            card.Button.onClick.AddListener(() => _game.StartStage(captured));
            return card;
        }

        private static void Anchor(RectTransform rect, float x0, float y0, float x1, float y1, float insetX, float insetY)
        {
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = new Vector2(insetX, insetY);
            rect.offsetMax = new Vector2(-insetX, -insetY);
        }

        // ------------------------------------------------------------------ layout

        private float CanvasScale()
        {
            var w = Mathf.Max(1, Screen.width) / 1080f;
            var h = Mathf.Max(1, Screen.height) / 1920f;
            return Mathf.Sqrt(w * h);
        }

        private void ApplyLayout()
        {
            var screen = new Vector2Int(Screen.width, Screen.height);
            var safe = Screen.safeArea;
            _lastScreen = screen;
            _lastSafe = safe;
            _landscape = screen.x > screen.y;

            _safe.anchorMin = new Vector2(safe.xMin / screen.x, safe.yMin / screen.y);
            _safe.anchorMax = new Vector2(safe.xMax / screen.x, safe.yMax / screen.y);
            _safe.offsetMin = _safe.offsetMax = Vector2.zero;

            var scale = CanvasScale();
            var w = safe.width / scale;
            var h = safe.height / scale;

            UiKit.Stretch(_menu);
            LayoutMenu(w, h);

            _topBar.anchorMin = new Vector2(0f, 1f);
            _topBar.anchorMax = new Vector2(1f, 1f);
            _topBar.pivot = new Vector2(0.5f, 1f);
            _topBar.offsetMin = new Vector2(0f, -TopBarHeight);
            _topBar.offsetMax = Vector2.zero;
            LayoutTopBar(w);

            float panelW;
            float panelH;
            if (_landscape)
            {
                panelW = LandscapePanelWidth;
                panelH = h - TopBarHeight;
                UiKit.Place(_panel, w - panelW, 0f, panelW, panelH);
            }
            else
            {
                panelW = w;
                panelH = PortraitPanelHeight;
                UiKit.Place(_panel, 0f, 0f, panelW, panelH);
            }

            _panelSize = new Vector2(panelW, panelH);
            _panelKey = int.MinValue;

            var mapRect = _landscape
                ? new Rect(safe.xMin, safe.yMin, safe.width - panelW * scale, safe.height - TopBarHeight * scale)
                : new Rect(safe.xMin, safe.yMin + panelH * scale, safe.width, safe.height - (TopBarHeight + panelH) * scale);
            _game.CameraRig.SetViewport(new Rect(
                mapRect.x / screen.x,
                mapRect.y / screen.y,
                mapRect.width / screen.x,
                mapRect.height / screen.y));
        }

        private void LayoutMenu(float w, float h)
        {
            var headerH = _landscape ? 190f : MenuHeaderHeight;
            UiKit.Place(_menuHeader, 0f, h - headerH, w, headerH);
            UiKit.Place(_menuTitle.rectTransform, 0f, headerH * 0.4f, w, headerH * 0.6f);
            UiKit.Place(_menuSubtitle.rectTransform, 0f, 0f, w, headerH * 0.4f);
            UiKit.Place(_menuScroll, 0f, 0f, w, h - headerH);

            var columns = _landscape ? 3 : 2;
            const float pad = 40f;
            var cellW = (w - 2f * pad - (columns - 1) * 24f) / columns;
            _menuGrid.constraintCount = columns;
            _menuGrid.cellSize = new Vector2(Mathf.Min(cellW, 720f), _landscape ? 210f : 240f);
            _menuGrid.spacing = new Vector2(24f, 24f);
            _menuGrid.padding = new RectOffset((int)pad, (int)pad, 10, 60);
        }

        private void LayoutTopBar(float w)
        {
            var pad = 16f;
            var h = TopBarHeight - 2f * 10f;
            var buttonW = Mathf.Min(190f, w * 0.17f);
            UiKit.Place(_pauseButton.GetComponent<RectTransform>(), w - pad - buttonW * 1.1f, 10f, buttonW * 1.1f, h);
            UiKit.Place(_speedButton.GetComponent<RectTransform>(), w - pad - buttonW * 1.1f - Gap - buttonW * 0.8f, 10f, buttonW * 0.8f, h);
            var textArea = w - pad * 2f - buttonW * 1.9f - Gap * 2f;
            UiKit.Place(_goldText.rectTransform, pad, 10f, textArea * 0.30f, h * 0.7f);
            UiKit.Place(_livesText.rectTransform, pad + textArea * 0.30f, 10f, textArea * 0.30f, h * 0.7f);
            UiKit.Place(_waveText.rectTransform, pad + textArea * 0.60f, 10f, textArea * 0.40f, h * 0.7f);
            UiKit.Place(_stageText.rectTransform, pad, 10f + h * 0.68f, textArea, h * 0.32f);
        }

        private void LayoutActions()
        {
            var columns = _landscape ? 2 : 3;
            var rowH = _landscape ? 120f : 140f;
            var w = _panelSize.x;
            var h = _panelSize.y;
            var cellW = (w - (columns + 1) * Gap) / columns;

            var rows = 0;
            var col = 0;
            for (var i = 0; i < _actionCount; i++)
            {
                if (_actions[i].FullRow && col != 0)
                {
                    rows++;
                    col = 0;
                }

                if (_actions[i].FullRow || col + 1 >= columns)
                {
                    rows++;
                    col = 0;
                }
                else
                {
                    col++;
                }
            }

            if (col != 0)
            {
                rows++;
            }

            rows = Mathf.Max(rows, 1);
            var row = 0;
            col = 0;
            for (var i = 0; i < _actionCount; i++)
            {
                if (_actions[i].FullRow && col != 0)
                {
                    row++;
                    col = 0;
                }

                var y = Gap + (rows - 1 - row) * (rowH + Gap);
                var rect = _actionButtons[i].GetComponent<RectTransform>();
                if (_actions[i].FullRow)
                {
                    UiKit.Place(rect, Gap, y, w - 2f * Gap, rowH);
                    row++;
                    col = 0;
                }
                else
                {
                    UiKit.Place(rect, Gap + col * (cellW + Gap), y, cellW, rowH);
                    col++;
                    if (col >= columns)
                    {
                        row++;
                        col = 0;
                    }
                }
            }

            var statusBottom = Gap + rows * (rowH + Gap);
            UiKit.Place(_statusText.rectTransform, Gap + 6f, statusBottom, w - 2f * Gap - 12f, Mathf.Max(60f, h - statusBottom - Gap));
        }

        // ------------------------------------------------------------------ per-frame

        private void Update()
        {
            if (Screen.width != _lastScreen.x || Screen.height != _lastScreen.y || Screen.safeArea != _lastSafe)
            {
                ApplyLayout();
            }

            var inBattle = _game.InBattle;
            if (inBattle != _wasInBattle)
            {
                ShowScreen(inBattle);
            }

            if (!inBattle)
            {
                _input.Blocked = true;
                if (_modalKey.Length > 0)
                {
                    _modalKey = string.Empty;
                    _modal.gameObject.SetActive(false);
                }

                return;
            }

            var battle = _game.Battle;
            var session = _game.Session;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                OnBack(session, battle);
            }

            RefreshTopBar(battle);
            RefreshActions(battle, session);
            RefreshModal(battle);
        }

        private void ShowScreen(bool inBattle)
        {
            _wasInBattle = inBattle;
            _menu.gameObject.SetActive(!inBattle);
            _topBar.gameObject.SetActive(inBattle);
            _panel.gameObject.SetActive(inBattle);
            _panelKey = int.MinValue;
            _lastGold = int.MinValue;
            _lastLives = int.MinValue;
            if (!inBattle)
            {
                RefreshStageSelect();
            }
        }

        private void RefreshStageSelect()
        {
            var progress = _game.Progress;
            var stages = _game.Stages;
            UiKit.SetText(_menuSubtitle, "Campaign   Stars " + progress.TotalStars + " / " + stages.Length * 3);
            var next = progress.NextStageToPlay;
            for (var i = 0; i < _cards.Length; i++)
            {
                var card = _cards[i];
                var stage = stages[i];
                var unlocked = progress.IsUnlocked(i);
                var stars = progress.BestStars(i);
                card.Button.interactable = unlocked;
                card.Background.color = !unlocked ? new Color(0.14f, 0.16f, 0.14f, 1f) : i == next && stars == 0 ? UiKit.PrimaryColor : UiKit.ButtonColor;
                card.Number.text = (i + 1).ToString();
                card.Number.color = unlocked ? UiKit.TextColor : UiKit.DimTextColor;
                card.Name.text = unlocked ? stage.Name : "Locked";
                card.Name.color = unlocked ? UiKit.TextColor : UiKit.DimTextColor;
                card.Info.text = unlocked
                    ? stage.Waves.Length + " waves   " + stage.Slots.Length + " pads   " + stage.Paths.Length + (stage.Paths.Length == 1 ? " road" : " roads")
                    : "Clear stage " + i + " to unlock";
                for (var s = 0; s < 3; s++)
                {
                    card.Stars[s].gameObject.SetActive(unlocked);
                    card.Stars[s].color = s < stars ? StarOn : StarOff;
                }
            }
        }

        private void OnBack(SlotSession session, Battle battle)
        {
            if (battle.Phase != BattlePhase.Playing)
            {
                return;
            }

            if (session.Mode == SessionMode.SwapMenu)
            {
                session.CloseSwapMenu();
            }
            else if (session.Mode != SessionMode.Idle)
            {
                session.Cancel();
            }
            else
            {
                _game.Paused = !_game.Paused;
            }
        }

        private void RefreshTopBar(Battle battle)
        {
            if (battle.Economy.Gold != _lastGold)
            {
                _lastGold = battle.Economy.Gold;
                _goldText.text = "$ " + _lastGold;
            }

            if (battle.Economy.Lives != _lastLives)
            {
                _lastLives = battle.Economy.Lives;
                _livesText.text = "Lives " + _lastLives;
            }

            var waves = battle.Waves;
            var shown = Mathf.Min(waves.WavesStarted, waves.WaveCount);
            UiKit.SetText(_waveText, "Wave " + shown + "/" + waves.WaveCount);
            UiKit.SetText(_stageText, "Stage " + (_game.StageIndex + 1) + "  " + battle.Stage.Name);
            UiKit.SetText(_speedLabel, _game.SpeedMultiplier + "x");
        }

        // ------------------------------------------------------------------ action panel

        private void RefreshActions(Battle battle, SlotSession session)
        {
            var tower = session.SelectedTower;
            var waves = battle.Waves;
            var key = (int)session.Mode;
            key = key * 31 + session.Slot;
            key = key * 31 + battle.Economy.Gold;
            key = key * 31 + (tower != null ? tower.Level * 8 + (int)tower.Kind * 2 + (int)tower.Mode : -1);
            key = key * 31 + (int)waves.State;
            key = key * 31 + Mathf.CeilToInt(waves.CountdownRemaining);
            key = key * 31 + waves.WavesStarted;
            key = key * 31 + (waves.State == WaveState.Spawning || waves.State == WaveState.WaitingClear ? battle.Enemies.Count : 0);
            key = key * 31 + (int)session.LastResult;
            if (key == _panelKey)
            {
                return;
            }

            _panelKey = key;
            _actionCount = 0;
            string status;
            switch (session.Mode)
            {
                case SessionMode.SlotSelected:
                    status = BuildMenu(battle);
                    break;
                case SessionMode.TowerSelected:
                    status = TowerMenu(battle, session, tower);
                    break;
                case SessionMode.SwapMenu:
                    status = SwapMenu(battle, session, tower);
                    break;
                default:
                    status = WaveMenu(battle);
                    break;
            }

            UiKit.SetText(_statusText, status);
            for (var i = 0; i < MaxActions; i++)
            {
                var active = i < _actionCount;
                _actionButtons[i].gameObject.SetActive(active);
                if (!active)
                {
                    continue;
                }

                var spec = _actions[i];
                UiKit.SetText(_actionLabels[i], spec.Label);
                _actionButtons[i].interactable = spec.Enabled;
                _actionImages[i].color = spec.Color;
            }

            LayoutActions();
        }

        private void Add(ActionId id, int arg, string label, bool enabled, Color color, bool fullRow = false)
        {
            _actions[_actionCount++] = new ActionSpec { Id = id, Arg = arg, Label = label, Enabled = enabled, Color = color, FullRow = fullRow };
        }

        private string WaveMenu(Battle battle)
        {
            var waves = battle.Waves;
            var canStart = battle.CanStartNextWave;
            var text = "Start wave " + (waves.WavesStarted + 1);
            if (canStart && waves.State == WaveState.Countdown)
            {
                text += "   +$" + Mathf.CeilToInt(waves.CountdownRemaining * Battle.EarlyCallGoldPerSecond);
            }

            Add(
                ActionId.StartWave,
                0,
                canStart ? text : "Wave " + Mathf.Min(waves.WavesStarted, waves.WaveCount) + " incoming",
                canStart,
                UiKit.PrimaryColor,
                true);

            switch (waves.State)
            {
                case WaveState.Countdown:
                    return "Next wave in " + Mathf.CeilToInt(waves.CountdownRemaining) + "s. Tap a pad to build a tower.";
                case WaveState.Spawning:
                case WaveState.WaitingClear:
                    return "Wave in progress. Enemies left: " + battle.Enemies.Count + ". Tap a tower to upgrade it.";
                default:
                    return "Tap a pad on the map to build a tower, then start the wave. Enemies follow the road.";
            }
        }

        private string BuildMenu(Battle battle)
        {
            foreach (var kind in Kinds)
            {
                var stats = battle.Balance.Tower(kind);
                var affordable = battle.Economy.CanAfford(stats.Cost);
                Add(ActionId.Build, (int)kind, GameCatalog.DisplayName(kind) + "\n$" + stats.Cost, affordable, UiKit.ButtonColor);
            }

            Add(ActionId.Close, 0, "Close", true, UiKit.ButtonColor);
            return "Build on this pad.\nMachine Gun: fast, good vs infantry.\nSniper: long range, pierces armor.\nMortar: splash damage, min range.";
        }

        private string TowerMenu(Battle battle, SlotSession session, Tower tower)
        {
            if (tower == null)
            {
                return string.Empty;
            }

            var balance = battle.Balance;
            var upgradeCost = balance.UpgradeCost(tower.Kind, tower.Level);
            if (upgradeCost < 0)
            {
                Add(ActionId.Upgrade, 0, "Max level", false, UiKit.ButtonColor);
            }
            else
            {
                Add(ActionId.Upgrade, 0, "Upgrade to L" + (tower.Level + 1) + "\n$" + upgradeCost, battle.Economy.CanAfford(upgradeCost), UiKit.PrimaryColor);
            }

            Add(ActionId.OpenSwap, 0, "Change type\n+$" + battle.RefundFor(tower.SlotIndex) + " refund", true, UiKit.ButtonColor);
            Add(ActionId.Sell, 0, "Sell\n+$" + battle.RefundFor(tower.SlotIndex), true, UiKit.DangerColor);
            if (tower.Stats.CanShoot)
            {
                Add(ActionId.Target, 0, tower.Mode == TargetMode.Strongest ? "Target:\nStrongest" : "Target:\nFirst", true, UiKit.ButtonColor);
            }

            Add(ActionId.Close, 0, "Close", true, UiKit.ButtonColor);

            var s = tower.Stats;
            var text = GameCatalog.DisplayName(tower.Kind) + "   Level " + tower.Level + "/" + balance.MaxLevel
                + "\nDamage " + s.Damage + "   Range " + s.Range + "   DPS " + s.DamagePerSecond.ToString("0");
            if (upgradeCost >= 0)
            {
                var n = balance.Tower(tower.Kind, tower.Level + 1);
                text += "\nNext: damage " + n.Damage + ", range " + n.Range + ", DPS " + n.DamagePerSecond.ToString("0");
            }

            return text;
        }

        private string SwapMenu(Battle battle, SlotSession session, Tower tower)
        {
            if (tower == null)
            {
                return string.Empty;
            }

            foreach (var kind in Kinds)
            {
                if (kind == tower.Kind)
                {
                    Add(ActionId.Swap, (int)kind, GameCatalog.DisplayName(kind) + "\ncurrent", false, UiKit.ButtonColor);
                    continue;
                }

                var net = battle.SwapNetCost(tower.SlotIndex, kind);
                var label = GameCatalog.DisplayName(kind) + "\n" + (net > 0 ? "pay $" + net : "get $" + (-net));
                Add(ActionId.Swap, (int)kind, label, battle.EvaluateSwap(tower.SlotIndex, kind) == ActionResult.Ok, UiKit.ButtonColor);
            }

            Add(ActionId.SwapBack, 0, "Back", true, UiKit.ButtonColor);
            return "Change type: the old tower is sold for $" + battle.RefundFor(tower.SlotIndex)
                + " (" + Mathf.RoundToInt(battle.Balance.SellRefundRate * 100f) + "% of invested), the new one starts at level 1.";
        }

        private void OnAction(int index)
        {
            if (!_game.InBattle || index >= _actionCount)
            {
                return;
            }

            var spec = _actions[index];
            var session = _game.Session;
            switch (spec.Id)
            {
                case ActionId.StartWave:
                    _game.Battle.StartNextWave();
                    break;
                case ActionId.Build:
                    session.Build((TowerKind)spec.Arg);
                    break;
                case ActionId.Upgrade:
                    session.Upgrade();
                    break;
                case ActionId.OpenSwap:
                    session.OpenSwapMenu();
                    break;
                case ActionId.Swap:
                    session.Swap((TowerKind)spec.Arg);
                    break;
                case ActionId.SwapBack:
                    session.CloseSwapMenu();
                    break;
                case ActionId.Sell:
                    session.Sell();
                    break;
                case ActionId.Target:
                    session.CycleTargetMode();
                    break;
                case ActionId.Close:
                    session.Cancel();
                    break;
            }

            _panelKey = int.MinValue;
        }

        // ------------------------------------------------------------------ modal (pause / win / lose)

        private void RefreshModal(Battle battle)
        {
            string key;
            if (battle.Phase == BattlePhase.Won)
            {
                key = "won";
            }
            else if (battle.Phase == BattlePhase.Lost)
            {
                key = "lost";
            }
            else if (_game.Paused)
            {
                key = "paused";
            }
            else
            {
                key = string.Empty;
            }

            _input.Blocked = key.Length > 0;
            if (key == _modalKey)
            {
                return;
            }

            _modalKey = key;
            _modal.gameObject.SetActive(key.Length > 0);
            for (var i = 0; i < _modalButtons.Length; i++)
            {
                _modalButtons[i].onClick.RemoveAllListeners();
                _modalButtons[i].gameObject.SetActive(false);
            }

            var slot = 0;
            switch (key)
            {
                case "paused":
                    _modalTitle.text = "Paused";
                    _modalBody.text = "Stage " + (_game.StageIndex + 1) + ": " + battle.Stage.Name + "\nWave " + battle.Waves.WavesStarted + " of " + battle.Waves.WaveCount;
                    SetModalButton(slot++, "Resume", () => _game.Paused = false);
                    SetModalButton(slot++, "Restart stage", () => _game.Restart());
                    SetModalButton(slot, "Stage select", () => _game.ExitToMenu());
                    break;
                case "won":
                    _modalTitle.text = "Stage cleared!";
                    _modalBody.text = "Stars: " + battle.Stars + " / 3   (best " + _game.Progress.BestStars(_game.StageIndex) + ")"
                        + "\nKills " + battle.Kills + "   Leaks " + battle.Leaks + "   Lives left " + battle.Economy.Lives
                        + (_game.UnlockedNextStage ? "\nNew stage unlocked!" : string.Empty);
                    if (_game.HasNextStage)
                    {
                        SetModalButton(slot++, "Next stage", () => _game.StartNextStage());
                    }

                    SetModalButton(slot++, "Play again", () => _game.Restart());
                    SetModalButton(slot, "Stage select", () => _game.ExitToMenu());
                    break;
                case "lost":
                    _modalTitle.text = "Base overrun";
                    _modalBody.text = "Reached wave " + battle.Waves.WavesStarted + " of " + battle.Waves.WaveCount + "\nKills " + battle.Kills
                        + "\nTip: upgrade towers and change their type to counter armor.";
                    SetModalButton(slot++, "Try again", () => _game.Restart());
                    SetModalButton(slot, "Stage select", () => _game.ExitToMenu());
                    break;
            }
        }

        private void SetModalButton(int index, string label, UnityEngine.Events.UnityAction action)
        {
            _modalButtons[index].gameObject.SetActive(true);
            _modalButtons[index].onClick.AddListener(action);
            _modalLabels[index].text = label;
        }
    }
}
