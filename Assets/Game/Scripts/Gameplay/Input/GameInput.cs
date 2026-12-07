using System.Collections.Generic;
using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>
    /// World input: reads touches (mouse in the editor), runs the pure <see cref="GestureRecognizer"/>, and turns
    /// gestures into build-session actions and camera moves. Presses that start outside the map viewport (on UI
    /// panels) are ignored, so UI and world input never overlap.
    /// </summary>
    public sealed class GameInput : MonoBehaviour
    {
        private readonly List<Gesture> _gestures = new List<Gesture>(8);
        private readonly List<GridCoord> _route = new List<GridCoord>(64);
        private GameController _game;
        private GestureRecognizer _recognizer;
        private bool _ignorePress;
        private bool _hadPointer;
        private bool _draggingGhost;
        private GridCoord _routeCell = new GridCoord(-2, -2);
        private int _routeMapVersion = -1;
        private bool _routeShown;

        /// <summary>Set while a modal screen (pause, win, lose) is open.</summary>
        public bool Blocked { get; set; }

        public void Initialize(GameController game)
        {
            _game = game;
            Input.simulateMouseWithTouches = false;
            Input.multiTouchEnabled = true;
            var dpi = Screen.dpi > 0f ? Screen.dpi : 160f;
            _recognizer = new GestureRecognizer(Mathf.Max(14f, dpi * 0.07f));
        }

        private void Update()
        {
            var rig = _game.CameraRig;
            var count = Sample(out var p0, out var p1);

            if (count == 0)
            {
                _ignorePress = false;
                _hadPointer = false;
            }
            else if (!_hadPointer)
            {
                _hadPointer = true;
                _ignorePress = Blocked || !rig.Camera.pixelRect.Contains(p0);
            }

            _gestures.Clear();
            _recognizer.Update(Time.unscaledTime, _ignorePress ? 0 : count, p0.x, p0.y, p1.x, p1.y, _gestures);
            for (var i = 0; i < _gestures.Count; i++)
            {
                Handle(_gestures[i]);
            }

            if (!Blocked && !Input.touchSupported)
            {
                var wheel = Input.mouseScrollDelta.y;
                if (wheel != 0f && rig.Camera.pixelRect.Contains(Input.mousePosition))
                {
                    rig.ZoomBy(1f + wheel * 0.12f);
                }
            }
        }

        private void LateUpdate()
        {
            var session = _game.Session;
            session.Validate();
            var overlay = _game.Overlay;
            var battle = _game.Battle;

            switch (session.Mode)
            {
                case SessionMode.Placing:
                    if (!session.HasGhost)
                    {
                        overlay.HideGhost();
                        overlay.HideRange();
                        HideRoute();
                        break;
                    }

                    var validity = session.GhostValidity;
                    var stats = battle.Balance.Tower(session.PlacingKind);
                    overlay.ShowGhost(session.PlacingKind, session.Cell, validity == PlacementResult.Ok);
                    if (stats.CanShoot)
                    {
                        overlay.ShowRange(session.Cell, stats.Range, stats.MinRange);
                    }
                    else
                    {
                        overlay.HideRange();
                    }

                    UpdateRoute(session.Cell, validity != PlacementResult.BlocksPath && validity != PlacementResult.NotBuildable);
                    break;
                case SessionMode.TowerSelected:
                    overlay.HideGhost();
                    HideRoute();
                    var tower = session.SelectedTower;
                    if (tower != null && tower.Stats.CanShoot)
                    {
                        overlay.ShowRange(tower.Cell, tower.Stats.Range, tower.Stats.MinRange);
                    }
                    else
                    {
                        overlay.HideRange();
                    }

                    break;
                default:
                    overlay.HideGhost();
                    overlay.HideRange();
                    HideRoute();
                    break;
            }
        }

        private void UpdateRoute(GridCoord cell, bool show)
        {
            if (!show)
            {
                HideRoute();
                return;
            }

            var version = _game.Battle.Map.Version;
            if (_routeShown && cell == _routeCell && version == _routeMapVersion)
            {
                return;
            }

            _routeCell = cell;
            _routeMapVersion = version;
            _route.Clear();
            _game.Battle.PreviewRoute(0, cell, _route);
            _game.Overlay.ShowRoute(_route);
            _routeShown = true;
        }

        private void HideRoute()
        {
            if (_routeShown)
            {
                _game.Overlay.HideRoute();
                _routeShown = false;
            }
        }

        private void Handle(Gesture gesture)
        {
            var rig = _game.CameraRig;
            var session = _game.Session;
            switch (gesture.Type)
            {
                case GestureType.Tap:
                    if (rig.TryScreenToCell(new Vector2(gesture.X, gesture.Y), out var cell))
                    {
                        session.TapCell(cell);
                    }
                    else if (session.Mode == SessionMode.TowerSelected)
                    {
                        session.Cancel();
                    }

                    break;
                case GestureType.DragStart:
                    _draggingGhost = session.Mode == SessionMode.Placing;
                    break;
                case GestureType.Drag:
                    if (_draggingGhost)
                    {
                        MoveGhostTo(new Vector2(gesture.X, gesture.Y));
                    }
                    else
                    {
                        PanByScreen(gesture.DX, gesture.DY);
                    }

                    break;
                case GestureType.DragEnd:
                    _draggingGhost = false;
                    break;
                case GestureType.Pinch:
                    rig.ZoomBy(gesture.Scale);
                    PanByScreen(gesture.DX, gesture.DY);
                    break;
            }
        }

        private void MoveGhostTo(Vector2 finger)
        {
            // The ghost sits above the fingertip so the finger never hides the target cell.
            var dpi = Screen.dpi > 0f ? Screen.dpi : 160f;
            var offset = new Vector2(0f, dpi * 0.45f);
            if (_game.CameraRig.TryScreenToCell(finger + offset, out var cell))
            {
                _game.Session.SetGhost(cell);
            }
        }

        private void PanByScreen(float dx, float dy)
        {
            var rig = _game.CameraRig;
            var unitsPerPixel = rig.GroundUnitsPerPixel();
            var depthScale = 1f / Mathf.Sin(CameraRig.Pitch * Mathf.Deg2Rad);
            rig.PanBy(new Vector2(-dx * unitsPerPixel, -dy * unitsPerPixel * depthScale));
        }

        private static int Sample(out Vector2 p0, out Vector2 p1)
        {
            p0 = default;
            p1 = default;
            var touches = Input.touchCount;
            if (touches > 0)
            {
                p0 = Input.GetTouch(0).position;
                if (touches > 1)
                {
                    p1 = Input.GetTouch(1).position;
                    return 2;
                }

                return 1;
            }

            if (Input.GetMouseButton(0))
            {
                p0 = Input.mousePosition;
                return 1;
            }

            return 0;
        }
    }
}
