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
        private GameController _game;
        private GestureRecognizer _recognizer;
        private bool _ignorePress;
        private bool _hadPointer;
        private float _pickRadius = 60f;

        /// <summary>Set while a modal screen (pause, win, lose) is open.</summary>
        public bool Blocked { get; set; }

        public void Initialize(GameController game)
        {
            _game = game;
            Input.simulateMouseWithTouches = false;
            Input.multiTouchEnabled = true;
            var dpi = Screen.dpi > 0f ? Screen.dpi : 160f;
            _recognizer = new GestureRecognizer(Mathf.Max(14f, dpi * 0.07f));
            _pickRadius = Mathf.Max(56f, dpi * 0.32f);
        }

        private void Update()
        {
            if (!_game.InBattle)
            {
                _hadPointer = false;
                _ignorePress = false;
                return;
            }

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
            if (!_game.InBattle)
            {
                return;
            }

            var session = _game.Session;
            session.Validate();
            var overlay = _game.Overlay;
            if (session.Mode == SessionMode.Idle || session.Slot < 0)
            {
                overlay.HideSelection();
                overlay.HideRange();
                return;
            }

            var slot = _game.Battle.Slots[session.Slot];
            overlay.ShowSelection(slot.X, slot.Y);
            var tower = session.SelectedTower;
            if (tower != null && tower.Stats.CanShoot)
            {
                overlay.ShowRange(tower.X, tower.Y, tower.Stats.Range, tower.Stats.MinRange);
            }
            else
            {
                overlay.HideRange();
            }
        }

        private void Handle(Gesture gesture)
        {
            var rig = _game.CameraRig;
            var session = _game.Session;
            switch (gesture.Type)
            {
                case GestureType.Tap:
                    session.TapSlot(PickSlot(new Vector2(gesture.X, gesture.Y)));
                    break;
                case GestureType.Drag:
                    PanByScreen(gesture.DX, gesture.DY);
                    break;
                case GestureType.Pinch:
                    rig.ZoomBy(gesture.Scale);
                    PanByScreen(gesture.DX, gesture.DY);
                    break;
            }
        }

        /// <summary>Nearest build slot to a screen position within a finger-sized radius, or -1.</summary>
        private int PickSlot(Vector2 screen)
        {
            var rig = _game.CameraRig;
            if (!rig.Camera.pixelRect.Contains(screen))
            {
                return -1;
            }

            var best = -1;
            var bestDistance = _pickRadius;
            var slots = _game.Battle.Slots;
            for (var i = 0; i < slots.Count; i++)
            {
                var distance = Vector2.Distance(screen, rig.MapToScreen(new Vec2(slots[i].X, slots[i].Y)));
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }

            return best;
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
