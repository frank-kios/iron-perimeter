using System;
using System.Collections.Generic;

namespace IronPerimeter.Core
{
    public enum GestureType
    {
        Tap = 0,
        DragStart = 1,
        Drag = 2,
        DragEnd = 3,
        Pinch = 4,
    }

    /// <summary>
    /// Pure gesture output. Tap/DragStart/DragEnd carry the pointer position in X,Y. Drag carries the current position
    /// plus the movement since the previous sample in DX,DY. Pinch carries the touch centre, its movement, and the
    /// distance ratio against the previous sample in Scale (&gt; 1 = fingers moving apart).
    /// </summary>
    public struct Gesture
    {
        public GestureType Type;
        public float X;
        public float Y;
        public float DX;
        public float DY;
        public float Scale;
    }

    /// <summary>
    /// Turns raw pointer samples (screen pixels, any engine) into taps, one-finger drags and two-finger pinch/pan.
    /// Feed it once per frame; it never allocates after construction.
    /// </summary>
    public sealed class GestureRecognizer
    {
        private enum Mode
        {
            None,
            Pending,
            Dragging,
            Pinching,
            Ignoring,
        }

        private readonly float _slop;
        private readonly float _tapMaxSeconds;
        private Mode _mode;
        private float _startX;
        private float _startY;
        private float _startTime;
        private float _lastX;
        private float _lastY;
        private float _lastDistance;
        private float _lastCenterX;
        private float _lastCenterY;

        /// <param name="slopPixels">Movement before a press turns from a tap candidate into a drag.</param>
        /// <param name="tapMaxSeconds">Longest press that still counts as a tap.</param>
        public GestureRecognizer(float slopPixels, float tapMaxSeconds = 0.6f)
        {
            _slop = slopPixels;
            _tapMaxSeconds = tapMaxSeconds;
        }

        public bool IsDragging => _mode == Mode.Dragging;

        public bool IsPinching => _mode == Mode.Pinching;

        /// <summary>Forget any press in progress (e.g. when a modal screen opens).</summary>
        public void Reset() => _mode = Mode.None;

        public void Update(float time, int pointerCount, float x0, float y0, float x1, float y1, List<Gesture> output)
        {
            if (pointerCount <= 0)
            {
                Release(output);
                return;
            }

            if (pointerCount == 1)
            {
                SingleUpdate(time, x0, y0, output);
                return;
            }

            PinchUpdate(x0, y0, x1, y1, output);
        }

        private void Release(List<Gesture> output)
        {
            if (_mode == Mode.Pending)
            {
                Add(output, GestureType.Tap, _startX, _startY, 0f, 0f, 1f);
            }
            else if (_mode == Mode.Dragging)
            {
                Add(output, GestureType.DragEnd, _lastX, _lastY, 0f, 0f, 1f);
            }

            _mode = Mode.None;
        }

        private void SingleUpdate(float time, float x, float y, List<Gesture> output)
        {
            switch (_mode)
            {
                case Mode.None:
                    _mode = Mode.Pending;
                    _startX = _lastX = x;
                    _startY = _lastY = y;
                    _startTime = time;
                    break;
                case Mode.Pending:
                    var dx = x - _startX;
                    var dy = y - _startY;
                    if (dx * dx + dy * dy > _slop * _slop)
                    {
                        _mode = Mode.Dragging;
                        Add(output, GestureType.DragStart, _startX, _startY, 0f, 0f, 1f);
                        Add(output, GestureType.Drag, x, y, x - _startX, y - _startY, 1f);
                        _lastX = x;
                        _lastY = y;
                    }
                    else if (time - _startTime > _tapMaxSeconds)
                    {
                        _mode = Mode.Ignoring;
                    }

                    break;
                case Mode.Dragging:
                    if (x != _lastX || y != _lastY)
                    {
                        Add(output, GestureType.Drag, x, y, x - _lastX, y - _lastY, 1f);
                        _lastX = x;
                        _lastY = y;
                    }

                    break;
                case Mode.Pinching:
                    _mode = Mode.Ignoring;
                    break;
            }
        }

        private void PinchUpdate(float x0, float y0, float x1, float y1, List<Gesture> output)
        {
            var cx = (x0 + x1) * 0.5f;
            var cy = (y0 + y1) * 0.5f;
            var dist = (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
            if (_mode == Mode.Ignoring)
            {
                return;
            }

            if (_mode != Mode.Pinching)
            {
                if (_mode == Mode.Dragging)
                {
                    Add(output, GestureType.DragEnd, _lastX, _lastY, 0f, 0f, 1f);
                }

                _mode = Mode.Pinching;
                _lastDistance = dist;
                _lastCenterX = cx;
                _lastCenterY = cy;
                return;
            }

            var scale = _lastDistance > 1f && dist > 1f ? dist / _lastDistance : 1f;
            if (scale != 1f || cx != _lastCenterX || cy != _lastCenterY)
            {
                Add(output, GestureType.Pinch, cx, cy, cx - _lastCenterX, cy - _lastCenterY, scale);
            }

            _lastDistance = dist;
            _lastCenterX = cx;
            _lastCenterY = cy;
        }

        private static void Add(List<Gesture> output, GestureType type, float x, float y, float dx, float dy, float scale)
        {
            output.Add(new Gesture { Type = type, X = x, Y = y, DX = dx, DY = dy, Scale = scale });
        }
    }
}
