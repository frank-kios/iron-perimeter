using IronPerimeter.Core;
using UnityEngine;
using UnityEngine.UI;

namespace IronPerimeter.Gameplay
{
    /// <summary>
    /// M0 smoke bootstrap: configures the player for mobile and builds a tiny 3D scene plus an
    /// adaptive HUD label from code, so the Android pipeline can be verified without art assets.
    /// </summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        // Serialized reference keeps the URP shader in player builds (Shader.Find would be stripped).
        [SerializeField] private Shader litShader;

        private Text _hud;
        private Transform _spinner;
        private Vector2Int _lastScreenSize;

        private void Awake()
        {
            Application.targetFrameRate = 30;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            ApplyOrientationPolicy();
            BuildWorld();
            BuildHud();
        }

        private void Update()
        {
            if (_spinner != null)
            {
                _spinner.Rotate(0f, 45f * Time.deltaTime, 0f);
            }

            var size = new Vector2Int(Screen.width, Screen.height);
            if (size != _lastScreenSize)
            {
                _lastScreenSize = size;
                RefreshHud();
            }
        }

        public static void ApplyOrientationPolicy()
        {
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
        }

        private Material MakeMaterial(Color color)
        {
            var material = new Material(litShader);
            material.SetColor("_BaseColor", color);
            return material;
        }

        private void BuildWorld()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var groundMaterial = MakeMaterial(new Color(0.24f, 0.31f, 0.2f));
            var altMaterial = MakeMaterial(new Color(0.28f, 0.36f, 0.24f));
            const int columns = 10;
            const int rows = 12;
            var root = new GameObject("PlaceholderGrid").transform;
            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tile.name = "Tile " + new GridCoord(x, y);
                    tile.transform.SetParent(root, false);
                    tile.transform.localPosition = new Vector3(x - (columns - 1) * 0.5f, -0.05f, y - (rows - 1) * 0.5f);
                    tile.transform.localScale = new Vector3(0.96f, 0.1f, 0.96f);
                    tile.GetComponent<Renderer>().sharedMaterial = (x + y) % 2 == 0 ? groundMaterial : altMaterial;
                    Destroy(tile.GetComponent<Collider>());
                }
            }

            var spinner = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spinner.name = "Spinner";
            spinner.transform.position = new Vector3(0f, 0.5f, 0f);
            spinner.GetComponent<Renderer>().sharedMaterial = MakeMaterial(new Color(0.75f, 0.55f, 0.15f));
            Destroy(spinner.GetComponent<Collider>());
            _spinner = spinner.transform;
        }

        private void BuildHud()
        {
            var canvasObject = new GameObject("HudCanvas");
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var labelObject = new GameObject("HudLabel");
            labelObject.transform.SetParent(canvasObject.transform, false);
            _hud = labelObject.AddComponent<Text>();
            _hud.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _hud.fontSize = 48;
            _hud.alignment = TextAnchor.UpperCenter;
            _hud.color = Color.white;
            var rect = _hud.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -40f);
            rect.sizeDelta = new Vector2(0f, 400f);
            RefreshHud();
        }

        private void RefreshHud()
        {
            if (_hud == null)
            {
                return;
            }

            var safe = Screen.safeArea;
            var layout = Screen.width >= Screen.height ? "landscape" : "portrait";
            _hud.text = GameInfo.Name + "\n" + GameInfo.Milestone + "\n" + layout + " " + Screen.width + "x" + Screen.height
                + "\nsafe " + (int)safe.width + "x" + (int)safe.height;
        }
    }
}
