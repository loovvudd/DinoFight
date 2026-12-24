using System;
using System.Collections;
using System.IO;
using DinoFight.Match;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DinoFight.Tests
{
    /// <summary>Base de las pruebas en marcha: mando virtual, tiempo determinista y capturas opcionales.</summary>
    public abstract class PlayHarness
    {
        /// <summary>Si la variable de entorno existe, las pruebas guardan ahí capturas de pantalla.</summary>
        private static readonly string ShotFolder = Environment.GetEnvironmentVariable("DINOFIGHT_SHOTS");

        protected Gamepad Pad { get; private set; }

        [UnitySetUp]
        public IEnumerator SetUpHarness()
        {
            Time.captureFramerate = 60;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Pad = InputSystem.AddDevice<Gamepad>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDownHarness()
        {
            InputSystem.RemoveDevice(Pad);
            Time.captureFramerate = 0;
            yield return null;
        }

        protected static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return Frames(45);
        }

        /// <summary>Espera fotogramas de juego a 60 por segundo. Las pausas de impacto no cuentan; en pausa, cuenta los reales.</summary>
        protected static IEnumerator Frames(int count)
        {
            float target = Time.time + (count - 0.5f) / 60f;
            for (int i = 0; Time.timeScale > 0f ? Time.time < target : i < count; i++) yield return null;
        }

        protected static IEnumerator Until(Func<bool> condition, float maxSeconds, string message)
        {
            float limit = Time.realtimeSinceStartup + maxSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > limit) Assert.Fail(message);
                yield return null;
            }
        }

        protected IEnumerator Hold(Vector2 stick, params GamepadButton[] buttons)
        {
            var state = new GamepadState { leftStick = stick };
            foreach (GamepadButton button in buttons)
                if (button == GamepadButton.LeftTrigger) state.leftTrigger = 1f;
                else state = state.WithButton(button);
            InputSystem.QueueStateEvent(Pad, state);
            yield return Frames(2);
        }

        protected IEnumerator Tap(GamepadButton button, Vector2 stick = default)
        {
            yield return Hold(stick, button);
            yield return Hold(Vector2.zero);
            yield return Frames(2);
        }

        protected static IEnumerator Tap(Gamepad pad, GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
            yield return Frames(2);
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return Frames(4);
        }

        protected static IEnumerator RealSeconds(float seconds)
        {
            Time.captureFramerate = 0;
            for (float limit = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < limit;) yield return null;
            Time.captureFramerate = 60;
        }

        protected static MatchController Match => UnityEngine.Object.FindFirstObjectByType<MatchController>();

        protected static IEnumerator Shot(string name)
        {
            if (string.IsNullOrEmpty(ShotFolder)) yield break;
            // La interfaz se anima en tiempo real: se deja asentar antes de la foto si el juego está quieto.
            if (Match == null || Time.timeScale == 0f)
                for (float limit = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < limit;) yield return null;
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Camera camera = Camera.main;
            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (Canvas canvas in canvases)
            {
                if (!canvas.isRootCanvas) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
            }
            // El desenfoque es del mundo: en la partida real la interfaz se dibuja encima y no le afecta.
            foreach (var volume in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None))
                foreach (var component in volume.profile.components)
                    if (component.GetType().Name == "DepthOfField") component.active = false;
            camera.targetTexture = target;
            yield return null;
            yield return null;
            yield return null;
            RenderTexture.active = target;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(ShotFolder, name + ".png"), image.EncodeToPNG());
            camera.targetTexture = null;
            foreach (Canvas canvas in canvases)
                if (canvas != null && canvas.isRootCanvas) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            UnityEngine.Object.Destroy(image);
            target.Release();
        }
    }
}
