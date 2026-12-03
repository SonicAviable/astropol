using NavalCommand.Core;
using NavalCommand.Input;
using NavalCommand.Scenario;
using NavalCommand.Sim;
using NavalCommand.UI;
using NavalCommand.View;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NavalCommand.Game
{
    /// <summary>
    /// Точка входа. Собирает всю игру из кода, поэтому работает в любой сцене:
    /// если в сцене нет GameBootstrap, он создаётся автоматически при запуске.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        public SimWorld World { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (FindAnyObjectByType<GameBootstrap>() == null) new GameObject("NavalCommand").AddComponent<GameBootstrap>();
        }

        void Awake()
        {
            QualitySettings.vSyncCount = 1;
            Application.runInBackground = true;

            World = DemoScenario.Create();
            var cam = SetupCamera();
            var selection = new SelectionState();

            gameObject.AddComponent<MapRenderer>().Init(cam);
            var effects = gameObject.AddComponent<MapEffects>();
            effects.Init(cam);
            var overlay = gameObject.AddComponent<MapOverlay>();
            overlay.Init(World, cam, selection, effects);
            var camCtl = gameObject.AddComponent<MapCameraController>();
            camCtl.Init(cam);
            var hud = gameObject.AddComponent<HudController>();
            hud.Init(World, cam, selection, overlay, camCtl);
            gameObject.AddComponent<CommandInput>().Init(World, cam, selection, overlay, hud, camCtl);

            foreach (var u in World.Units)
                if (u.Side == World.Player) { camCtl.CenterOn(MapProjection.ToWorld(u.Position)); break; }
            camCtl.SetZoom(5f);
        }

        void Update() => World.Update(Time.unscaledDeltaTime);

        static Camera SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = MapRenderer.Sea;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1000f;
            cam.transform.SetPositionAndRotation(new Vector3(0f, 0f, -100f), Quaternion.identity);
            var urp = cam.GetUniversalAdditionalCameraData();
            urp.renderPostProcessing = false; // тактическая карта — без тонмаппинга и блума
            urp.antialiasing = AntialiasingMode.None;
            return cam;
        }
    }
}
