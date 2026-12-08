using IronPerimeter.Core;
using UnityEngine;
using UnityEngine.UI;

namespace IronPerimeter.Gameplay
{
    /// <summary>Small developer readout (FPS, entity counts, orientation). Visible in editor and development builds only.</summary>
    public sealed class DebugOverlay : MonoBehaviour
    {
        private GameController _game;
        private Text _text;
        private float _timer;
        private int _frames;
        private float _fps;

        public void Initialize(GameController game)
        {
            _game = game;
            if (!Debug.isDebugBuild)
            {
                enabled = false;
                return;
            }

            var canvasObject = new GameObject("DebugCanvas");
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var labelObject = new GameObject("Label");
            labelObject.transform.SetParent(canvasObject.transform, false);
            _text = labelObject.AddComponent<Text>();
            _text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _text.fontSize = 28;
            _text.alignment = TextAnchor.UpperLeft;
            _text.color = new Color(1f, 1f, 1f, 0.8f);
            _text.raycastTarget = false;
            var rect = _text.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(16f, -136f);
            rect.sizeDelta = new Vector2(-32f, 200f);
        }

        private void Update()
        {
            _frames++;
            _timer += Time.unscaledDeltaTime;
            if (_timer < 0.5f)
            {
                return;
            }

            _fps = _frames / _timer;
            _frames = 0;
            _timer = 0f;
            var b = _game.Battle;
            var layout = Screen.width >= Screen.height ? "landscape" : "portrait";
            if (b == null)
            {
                _text.text = GameInfo.Name + " " + GameInfo.Milestone
                    + "\n" + _fps.ToString("0") + " fps  " + layout + " " + Screen.width + "x" + Screen.height
                    + "\nstage select";
                return;
            }

            _text.text = GameInfo.Name + " " + GameInfo.Milestone
                + "\n" + _fps.ToString("0") + " fps  " + layout + " " + Screen.width + "x" + Screen.height
                + "\nstage " + (_game.StageIndex + 1) + "  wave " + b.Waves.WavesStarted + "/" + b.Waves.WaveCount + " " + b.Waves.State
                + "  enemies " + b.Enemies.Count + "  towers " + b.Towers.Count
                + "\ngold " + b.Economy.Gold + "  lives " + b.Economy.Lives + "  " + b.Phase
                + (_game.AutopilotEnabled ? "  [autopilot]" : string.Empty);
        }
    }
}
