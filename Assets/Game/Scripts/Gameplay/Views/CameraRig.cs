using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>
    /// Fixed top-down camera looking straight down at the flat 2D board (screen up = map y). The whole map is always
    /// fitted into the current viewport (so portrait and landscape both work); the player can zoom in and pan on top of
    /// that fit. A narrow perspective keeps the 3D towers and enemies readable; there is no tilt and no orbit.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public const float Pitch = 90f;
        public const float VerticalFov = 30f;
        public const float MaxZoom = 2f;

        private Camera _camera;
        private Camera _background;
        private GridSpace _space;
        private Rect _viewport = new Rect(0f, 0f, 1f, 1f);
        private float _fitDistance = 14f;
        private float _zoom = 1f;
        private Vector2 _pan;
        private int _lastScreenW;
        private int _lastScreenH;

        public Camera Camera => _camera;

        public Rect Viewport => _viewport;

        public float Zoom => _zoom;

        public void Initialize(Camera main, GridSpace space)
        {
            _camera = main;
            _space = space;
            _camera.orthographic = false;
            _camera.fieldOfView = VerticalFov;
            _camera.nearClipPlane = 0.3f;
            _camera.farClipPlane = 60f;
            _camera.transform.rotation = Quaternion.Euler(Pitch, 0f, 0f);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.07f, 0.09f, 0.07f);

            // The game camera only draws inside its viewport rect; a second camera paints the rest of the screen
            // so letterbox areas never show uninitialised buffers.
            var bgGo = new GameObject("Background Camera");
            bgGo.transform.SetParent(transform, false);
            _background = bgGo.AddComponent<Camera>();
            _background.clearFlags = CameraClearFlags.SolidColor;
            _background.backgroundColor = new Color(0.07f, 0.09f, 0.07f);
            _background.cullingMask = 0;
            _background.depth = _camera.depth - 1f;
            _background.useOcclusionCulling = false;

            SetViewport(_viewport);
        }

        /// <summary>Switches to another stage's map: refits the camera and resets zoom and pan.</summary>
        public void SetSpace(GridSpace space)
        {
            _space = space;
            _zoom = 1f;
            _pan = Vector2.zero;
            SetViewport(_viewport);
        }

        public void SetViewport(Rect normalized)
        {
            _viewport = normalized;
            _camera.rect = normalized;
            _lastScreenW = Screen.width;
            _lastScreenH = Screen.height;
            var aspect = Mathf.Max(0.1f, normalized.width * Screen.width / Mathf.Max(1f, normalized.height * Screen.height));
            _fitDistance = CameraFit.ComputeDistance(_space.Width, _space.Height, Pitch, VerticalFov, aspect, 0.25f, 1.0f);
            ClampPan();
            Apply();
        }

        public void ResetView()
        {
            _zoom = 1f;
            _pan = Vector2.zero;
            Apply();
        }

        public void ZoomBy(float factor)
        {
            _zoom = Mathf.Clamp(_zoom * factor, 1f, MaxZoom);
            ClampPan();
            Apply();
        }

        public void PanBy(Vector2 worldDelta)
        {
            _pan += worldDelta;
            ClampPan();
            Apply();
        }

        /// <summary>World-space ground distance covered by one screen pixel at the map centre (for drag panning).</summary>
        public float GroundUnitsPerPixel()
        {
            var distance = _fitDistance / _zoom;
            var viewHeight = 2f * distance * Mathf.Tan(VerticalFov * 0.5f * Mathf.Deg2Rad);
            return viewHeight / Mathf.Max(1f, _viewport.height * Screen.height);
        }

        /// <summary>Ground point (map units) under a screen position, if it lies on the map viewport and the map.</summary>
        public bool TryScreenToMap(Vector2 screenPosition, out Vec2 point)
        {
            point = default;
            if (!_camera.pixelRect.Contains(screenPosition))
            {
                return false;
            }

            var ray = _camera.ScreenPointToRay(screenPosition);
            if (Mathf.Abs(ray.direction.y) < 1e-5f)
            {
                return false;
            }

            var t = -ray.origin.y / ray.direction.y;
            if (t <= 0f)
            {
                return false;
            }

            point = _space.ToMap(ray.origin + ray.direction * t);
            return true;
        }

        public Vector2 MapToScreen(Vec2 point)
        {
            var p = _camera.WorldToScreenPoint(_space.ToWorld(point));
            return new Vector2(p.x, p.y);
        }

        private void Update()
        {
            if (Screen.width != _lastScreenW || Screen.height != _lastScreenH)
            {
                SetViewport(_viewport);
            }
        }

        private void ClampPan()
        {
            var maxX = (1f - 1f / _zoom) * _space.Width * 0.5f;
            var maxZ = (1f - 1f / _zoom) * _space.Height * 0.5f;
            _pan.x = Mathf.Clamp(_pan.x, -maxX, maxX);
            _pan.y = Mathf.Clamp(_pan.y, -maxZ, maxZ);
        }

        private void Apply()
        {
            var distance = _fitDistance / _zoom;
            _camera.transform.position = new Vector3(_pan.x, distance, _pan.y);
        }
    }
}
