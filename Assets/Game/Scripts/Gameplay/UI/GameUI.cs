using IronPerimeter.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IronPerimeter.Gameplay
{
    /// <summary>
    /// In-game HUD built from code. Portrait: top bar + bottom build panel. Landscape: top bar + right build panel.
    /// The 3D map camera is fitted into whatever space is left, so nothing overlaps the playfield.
    /// </summary>
    public sealed class GameUI : MonoBehaviour
    {
        private const float TopBarHeight = 120f;
        private const float PortraitPanelHeight = 400f;
        private const float LandscapePanelWidth = 420f;
        private const float Gap = 12f;
        private static readonly TowerKind[] BuildKinds = { TowerKind.MachineGun, TowerKind.Sniper, TowerKind.Mortar, TowerKind.Wall };

        private GameController _game;
        private GameInput _input;
        private Canvas _canvas;
        private RectTransform _safe;
        private RectTransform _topBar;
        private RectTransform _panel;
        private Text _goldText;
        private Text _livesText;
        private Text _waveText;
        private Text _statusText;
        private Button _speedButton;
        private Text _speedLabel;
        private Button _pauseButton;
        private Button[] _towerButtons;
        private Text[] _towerLabels;
        private Image[] _towerImages;
        private Button _primary;
        private Text _primaryLabel;
        private Image _primaryImage;
        private Button _secondaryA;
        private Text _secondaryALabel;
        private Button _secondaryB;
        private Text _secondaryBLabel;
        private RectTransform _modal;
        private Text _modalTitle;
        private Text _modalBody;
        private Button _modalPrimary;
        private Text _modalPrimaryLabel;
        private Button _modalSecondary;
        private Text _modalSecondaryLabel;

        private bool _landscape;
        private Vector2Int _lastScreen;
        private Rect _lastSafe;
        private int _lastGold = int.MinValue;
        private int _lastLives = int.MinValue;
        private string _modalKey = string.Empty;

        public void Initialize(GameController game, GameInput input)
        {
            _game = game;
            _input = input;
            EnsureEventSystem();
            BuildCanvas();
            BuildTopBar();
            BuildPanel();
            BuildModal();
            ApplyLayout();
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
            _speedButton = UiKit.MakeButton("Speed", _topBar, UiKit.ButtonColor, 38, out _speedLabel);
            _pauseButton = UiKit.MakeButton("Pause", _topBar, UiKit.ButtonColor, 34, out var pauseLabel);
            pauseLabel.text = "Pause";
            _speedButton.onClick.AddListener(() =>
            {
                _game.SpeedMultiplier = _game.SpeedMultiplier % 3 + 1;
            });
            _pauseButton.onClick.AddListener(() => _game.Paused = true);
        }

        private void BuildPanel()
        {
            _panel = UiKit.Box("BuildPanel", _safe, UiKit.PanelColor, true);
            _towerButtons = new Button[BuildKinds.Length];
            _towerLabels = new Text[BuildKinds.Length];
            _towerImages = new Image[BuildKinds.Length];
            for (var i = 0; i < BuildKinds.Length; i++)
            {
                var kind = BuildKinds[i];
                _towerButtons[i] = UiKit.MakeButton("Tower " + kind, _panel, UiKit.ButtonColor, 34, out _towerLabels[i]);
                _towerImages[i] = _towerButtons[i].GetComponent<Image>();
                _towerButtons[i].onClick.AddListener(() => _game.Session.BeginPlacing(kind));
            }

            _statusText = UiKit.Label("Status", _panel, 32, TextAnchor.MiddleCenter, UiKit.DimTextColor, true);
            _primary = UiKit.MakeButton("Primary", _panel, UiKit.PrimaryColor, 40, out _primaryLabel);
            _primaryImage = _primary.GetComponent<Image>();
            _secondaryA = UiKit.MakeButton("SecondaryA", _panel, UiKit.ButtonColor, 36, out _secondaryALabel);
            _secondaryB = UiKit.MakeButton("SecondaryB", _panel, UiKit.ButtonColor, 36, out _secondaryBLabel);
            _primary.onClick.AddListener(OnPrimary);
            _secondaryA.onClick.AddListener(OnSecondaryA);
            _secondaryB.onClick.AddListener(() => _game.Session.Cancel());
        }

        private void BuildModal()
        {
            _modal = UiKit.Box("Modal", _safe, new Color(0f, 0f, 0f, 0.7f), true);
            UiKit.Stretch(_modal);
            var card = UiKit.Box("Card", _modal, UiKit.PanelColor, true);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(760f, 560f);
            _modalTitle = UiKit.Label("Title", card, 64, TextAnchor.MiddleCenter, UiKit.TextColor, true);
            _modalBody = UiKit.Label("Body", card, 38, TextAnchor.MiddleCenter, UiKit.DimTextColor, true);
            _modalPrimary = UiKit.MakeButton("Primary", card, UiKit.PrimaryColor, 42, out _modalPrimaryLabel);
            _modalSecondary = UiKit.MakeButton("Secondary", card, UiKit.ButtonColor, 42, out _modalSecondaryLabel);
            UiKit.Place(_modalTitle.rectTransform, 30f, 420f, 700f, 110f);
            UiKit.Place(_modalBody.rectTransform, 30f, 260f, 700f, 150f);
            UiKit.Place(_modalPrimary.GetComponent<RectTransform>(), 30f, 140f, 700f, 100f);
            UiKit.Place(_modalSecondary.GetComponent<RectTransform>(), 30f, 20f, 700f, 100f);
            _modal.gameObject.SetActive(false);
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
            LayoutPanel();

            var mapRect = _landscape
                ? new Rect(safe.xMin, safe.yMin, safe.width - panelW * scale, safe.height - TopBarHeight * scale)
                : new Rect(safe.xMin, safe.yMin + panelH * scale, safe.width, safe.height - (TopBarHeight + panelH) * scale);
            _game.CameraRig.SetViewport(new Rect(
                mapRect.x / screen.x,
                mapRect.y / screen.y,
                mapRect.width / screen.x,
                mapRect.height / screen.y));
        }

        private Vector2 _panelSize;

        private void LayoutTopBar(float w)
        {
            var pad = 16f;
            var h = TopBarHeight - 2f * 10f;
            var buttonW = Mathf.Min(190f, w * 0.17f);
            UiKit.Place(_pauseButton.GetComponent<RectTransform>(), w - pad - buttonW * 1.1f, 10f, buttonW * 1.1f, h);
            UiKit.Place(_speedButton.GetComponent<RectTransform>(), w - pad - buttonW * 1.1f - Gap - buttonW * 0.8f, 10f, buttonW * 0.8f, h);
            var textArea = w - pad * 2f - buttonW * 1.9f - Gap * 2f;
            UiKit.Place(_goldText.rectTransform, pad, 10f, textArea * 0.34f, h);
            UiKit.Place(_livesText.rectTransform, pad + textArea * 0.34f, 10f, textArea * 0.30f, h);
            UiKit.Place(_waveText.rectTransform, pad + textArea * 0.64f, 10f, textArea * 0.36f, h);
        }

        private void LayoutPanel()
        {
            var w = _panelSize.x;
            var h = _panelSize.y;
            var primaryRect = _primary.GetComponent<RectTransform>();
            var aRect = _secondaryA.GetComponent<RectTransform>();
            var bRect = _secondaryB.GetComponent<RectTransform>();

            if (_landscape)
            {
                var bw = (w - 3f * Gap) / 2f;
                const float towerH = 150f;
                for (var i = 0; i < _towerButtons.Length; i++)
                {
                    var col = i % 2;
                    var row = i / 2;
                    UiKit.Place(_towerButtons[i].GetComponent<RectTransform>(), Gap + col * (bw + Gap), h - Gap - towerH - row * (towerH + Gap), bw, towerH);
                }

                const float slotH = 100f;
                var slotW = w - 2f * Gap;
                UiKit.Place(primaryRect, Gap, Gap, slotW, slotH);
                UiKit.Place(aRect, Gap, Gap + slotH + Gap, slotW, slotH);
                UiKit.Place(bRect, Gap, Gap + 2f * (slotH + Gap), slotW, slotH);
                var statusBottom = Gap + 3f * (slotH + Gap);
                var statusTop = h - Gap - 2f * towerH - Gap - Gap;
                UiKit.Place(_statusText.rectTransform, Gap, statusBottom, slotW, Mathf.Max(60f, statusTop - statusBottom));
            }
            else
            {
                var bw = (w - 5f * Gap) / 4f;
                const float towerH = 150f;
                for (var i = 0; i < _towerButtons.Length; i++)
                {
                    UiKit.Place(_towerButtons[i].GetComponent<RectTransform>(), Gap + i * (bw + Gap), h - Gap - towerH, bw, towerH);
                }

                const float slotH = 100f;
                var slotW = (w - 4f * Gap) / 3f;
                UiKit.Place(aRect, Gap, Gap, slotW, slotH);
                UiKit.Place(bRect, Gap + slotW + Gap, Gap, slotW, slotH);
                UiKit.Place(primaryRect, Gap + 2f * (slotW + Gap), Gap, slotW, slotH);
                UiKit.Place(_statusText.rectTransform, Gap, Gap + slotH + Gap, w - 2f * Gap, h - towerH - 4f * Gap - slotH);
            }
        }

        // ------------------------------------------------------------------ per-frame

        private void Update()
        {
            if (Screen.width != _lastScreen.x || Screen.height != _lastScreen.y || Screen.safeArea != _lastSafe)
            {
                ApplyLayout();
            }

            var battle = _game.Battle;
            var session = _game.Session;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                OnBack(session, battle);
            }

            RefreshTopBar(battle);
            RefreshTowerButtons(battle, session);
            RefreshActions(battle, session);
            RefreshModal(battle);
        }

        private void OnBack(BuildSession session, Battle battle)
        {
            if (battle.Phase != BattlePhase.Playing)
            {
                return;
            }

            if (session.Mode != SessionMode.Idle)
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
            UiKit.SetText(_speedLabel, _game.SpeedMultiplier + "x");
        }

        private void RefreshTowerButtons(Battle battle, BuildSession session)
        {
            for (var i = 0; i < BuildKinds.Length; i++)
            {
                var kind = BuildKinds[i];
                var data = _game.Catalog.Tower(kind);
                var cost = battle.Balance.Tower(kind).Cost;
                var label = (data != null ? data.displayName : kind.ToString()) + "\n$" + cost;
                UiKit.SetText(_towerLabels[i], label);
                _towerLabels[i].color = battle.Economy.CanAfford(cost) ? UiKit.TextColor : new Color(1f, 0.55f, 0.5f);
                var selected = session.Mode == SessionMode.Placing && session.PlacingKind == kind;
                _towerImages[i].color = selected ? UiKit.SelectedColor : UiKit.ButtonColor;
            }
        }

        private void RefreshActions(Battle battle, BuildSession session)
        {
            var primaryRect = _primary.GetComponent<RectTransform>();
            switch (session.Mode)
            {
                case SessionMode.Placing:
                    SetPrimary(session.HasGhost ? "Build\n$" + battle.Balance.Tower(session.PlacingKind).Cost : "Build", session.CanConfirm, UiKit.PrimaryColor);
                    _secondaryA.gameObject.SetActive(true);
                    _secondaryB.gameObject.SetActive(false);
                    UiKit.SetText(_secondaryALabel, "Cancel");
                    UiKit.SetText(_statusText, PlacingStatus(battle, session));
                    break;
                case SessionMode.TowerSelected:
                    var tower = session.SelectedTower;
                    var shooter = tower != null && tower.Stats.CanShoot;
                    SetPrimary(tower != null ? "Sell\n+$" + battle.Balance.SellValue(tower.Invested) : "Sell", tower != null, UiKit.DangerColor);
                    _secondaryA.gameObject.SetActive(true);
                    _secondaryB.gameObject.SetActive(shooter);
                    if (shooter)
                    {
                        UiKit.SetText(_secondaryALabel, tower.Mode == TargetMode.Strongest ? "Target:\nStrongest" : "Target:\nFirst");
                        UiKit.SetText(_secondaryBLabel, "Close");
                    }
                    else
                    {
                        UiKit.SetText(_secondaryALabel, "Close");
                    }

                    UiKit.SetText(_statusText, SelectedStatus(tower));
                    break;
                default:
                    _secondaryA.gameObject.SetActive(false);
                    _secondaryB.gameObject.SetActive(false);
                    var waves = battle.Waves;
                    var canStart = battle.CanStartNextWave;
                    var text = "Start wave " + (waves.WavesStarted + 1);
                    if (canStart && waves.State == WaveState.Countdown)
                    {
                        text += "\n+$" + Mathf.CeilToInt(waves.CountdownRemaining * Battle.EarlyCallGoldPerSecond);
                    }

                    SetPrimary(canStart ? text : "Wave " + Mathf.Min(waves.WavesStarted, waves.WaveCount) + " incoming", canStart, UiKit.PrimaryColor);
                    UiKit.SetText(_statusText, IdleStatus(battle));
                    break;
            }

            // Idle: the single wave button uses the full panel width in portrait.
            if (session.Mode == SessionMode.Idle && !_landscape)
            {
                UiKit.Place(primaryRect, Gap, Gap, _panelSize.x - 2f * Gap, 100f);
            }
            else if (!_landscape)
            {
                var slotW = (_panelSize.x - 4f * Gap) / 3f;
                UiKit.Place(primaryRect, Gap + 2f * (slotW + Gap), Gap, slotW, 100f);
            }

        }

        private void SetPrimary(string label, bool interactable, Color color)
        {
            UiKit.SetText(_primaryLabel, label);
            _primary.interactable = interactable;
            _primaryImage.color = color;
        }

        private void OnPrimary()
        {
            var session = _game.Session;
            switch (session.Mode)
            {
                case SessionMode.Placing:
                    session.Confirm();
                    break;
                case SessionMode.TowerSelected:
                    session.SellSelected();
                    break;
                default:
                    _game.Battle.StartNextWave();
                    break;
            }
        }

        private void OnSecondaryA()
        {
            var tower = _game.Session.SelectedTower;
            if (_game.Session.Mode == SessionMode.TowerSelected && tower != null && tower.Stats.CanShoot)
            {
                _game.Session.CycleTargetMode();
            }
            else
            {
                _game.Session.Cancel();
            }
        }

        private static string IdleStatus(Battle battle)
        {
            var waves = battle.Waves;
            switch (waves.State)
            {
                case WaveState.Countdown:
                    return "Next wave in " + Mathf.CeilToInt(waves.CountdownRemaining) + "s. Build your maze!";
                case WaveState.Spawning:
                case WaveState.WaitingClear:
                    return "Wave in progress. Enemies left: " + battle.Enemies.Count;
                default:
                    return "Pick a tower, tap the map, then Build. Towers and walls shape the enemy path.";
            }
        }

        private string PlacingStatus(Battle battle, BuildSession session)
        {
            var data = _game.Catalog.Tower(session.PlacingKind);
            var name = data != null ? data.displayName : session.PlacingKind.ToString();
            if (!session.HasGhost)
            {
                return "Tap or drag on the map to place " + name + ".";
            }

            switch (session.GhostValidity)
            {
                case PlacementResult.Ok:
                    var s = battle.Balance.Tower(session.PlacingKind);
                    return s.CanShoot ? name + ": dmg " + s.Damage + ", range " + s.Range : name + ": blocks the path, forces enemies to detour";
                case PlacementResult.BlocksPath:
                    return "Blocked! Enemies need a path to your base.";
                case PlacementResult.TrapsEnemy:
                    return "Would trap an enemy on the field.";
                case PlacementResult.EnemyInCell:
                    return "An enemy is in that cell.";
                case PlacementResult.NotEnoughGold:
                    return "Not enough gold.";
                case PlacementResult.GameOver:
                    return string.Empty;
                default:
                    return "Can't build there.";
            }
        }

        private string SelectedStatus(Tower tower)
        {
            if (tower == null)
            {
                return string.Empty;
            }

            var data = _game.Catalog.Tower(tower.Stats.Kind);
            var name = data != null ? data.displayName : tower.Stats.Kind.ToString();
            return tower.Stats.CanShoot
                ? name + ": dmg " + tower.Stats.Damage + ", range " + tower.Stats.Range + ", " + (tower.Mode == TargetMode.First ? "targets first" : "targets strongest")
                : name + ": blocks enemies";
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
            _modalPrimary.onClick.RemoveAllListeners();
            _modalSecondary.onClick.RemoveAllListeners();
            switch (key)
            {
                case "paused":
                    _modalTitle.text = "Paused";
                    _modalBody.text = "Wave " + battle.Waves.WavesStarted + " of " + battle.Waves.WaveCount;
                    _modalPrimaryLabel.text = "Resume";
                    _modalSecondaryLabel.text = "Restart";
                    _modalPrimary.onClick.AddListener(() => _game.Paused = false);
                    _modalSecondary.onClick.AddListener(() => _game.Restart());
                    _modalSecondary.gameObject.SetActive(true);
                    break;
                case "won":
                    _modalTitle.text = "Victory!";
                    _modalBody.text = "Stars: " + battle.Stars + " / 3\nKills: " + battle.Kills + "   Leaks: " + battle.Leaks + "   Lives left: " + battle.Economy.Lives;
                    _modalPrimaryLabel.text = "Play again";
                    _modalPrimary.onClick.AddListener(() => _game.Restart());
                    _modalSecondary.gameObject.SetActive(false);
                    break;
                case "lost":
                    _modalTitle.text = "Base overrun";
                    _modalBody.text = "Reached wave " + battle.Waves.WavesStarted + " of " + battle.Waves.WaveCount + "\nKills: " + battle.Kills;
                    _modalPrimaryLabel.text = "Try again";
                    _modalPrimary.onClick.AddListener(() => _game.Restart());
                    _modalSecondary.gameObject.SetActive(false);
                    break;
            }
        }
    }
}
