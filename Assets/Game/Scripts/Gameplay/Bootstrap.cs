using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>
    /// Scene entry point: configures the player for mobile and starts the game. The Boot scene contains only a
    /// camera and this component; everything else is created from code and data assets.
    /// </summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        // Serialized references keep the URP shaders in player builds (Shader.Find would be stripped).
        [SerializeField] private Shader litShader;
        [SerializeField] private Shader unlitShader;
        [SerializeField] private Camera gameCamera;
        [SerializeField] private bool autopilot;

        public GameController Game { get; private set; }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            ApplyOrientationPolicy();

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.None;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var camera = gameCamera != null ? gameCamera : Camera.main;
            Game = GameController.Create(litShader, unlitShader, camera);
            Game.AutopilotEnabled = autopilot;
            if (autopilot)
            {
                Game.StartStage(0);
            }

            var input = Game.gameObject.AddComponent<GameInput>();
            input.Initialize(Game);
            Game.gameObject.AddComponent<GameUI>().Initialize(Game, input);
            Game.gameObject.AddComponent<DebugOverlay>().Initialize(Game);
        }

        public static void ApplyOrientationPolicy()
        {
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
        }
    }
}
