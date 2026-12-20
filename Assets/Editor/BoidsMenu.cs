using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BoidsLab
{
    public static class BoidsMenu
    {
        private const string Scene = "Assets/Scenes/BoidsDemo.unity";
        [MenuItem("Boids Lab/Play Demo")]
        public static void Play()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(Scene);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Boids Lab/Run Checks")]
        public static void Validate()
        {
            var pair = new Flock(2, 9);
            pair.Position[0] = new Vector2(.2f, 5); pair.Position[1] = new Vector2(23.9f, 5);
            pair.Velocity[0] = Vector2.right * 2; pair.Velocity[1] = Vector2.up * 3;
            pair.Rules(0, out var s, out var a, out var c, out int count);
            Require(count == 1 && s.x > 0 && a.y > 0 && a.x < 0 && c.x < 0, "Three rules across the seam");
            pair.Position[1] = pair.Position[0];
            pair.Rules(0, out s, out _, out _, out _);
            pair.Rules(1, out var opposite, out _, out _, out _);
            Require(s == -opposite && s.sqrMagnitude > .9f, "Coincident agents separate");
            var alone = new Flock(1, 9);
            var fleeing = new Flock(1, 9);
            var target = alone.Position[0] + Vector2.up * 2;
            alone.Step(.1f, target); fleeing.Step(.1f, target, true);
            Require(alone.Velocity[0].y > fleeing.Velocity[0].y, "Attraction and repulsion");
            var flock = new Flock(300, 9);
            for (int i = 0; i < 240; i++)
            {
                flock.Step(1f / 60f);
                for (int j = 0; j < flock.Count; j++)
                {
                    Vector2 p = flock.Position[j]; float speed = flock.Velocity[j].magnitude;
                    Require(p.x >= 0 && p.x < Flock.Width && p.y >= 0 && p.y < Flock.Height, "Wrapped bounds");
                    Require(speed >= Flock.MinSpeed - .001f && speed <= Flock.MaxSpeed + .001f, "Speed and finite state");
                }
            }
            if (!EditorApplication.isPlaying && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null) Capture();
            Debug.Log("Boids checks passed: three rules, overlap, pointer forces, and 300 agents over 240 steps.");
        }

        private static void Capture()
        {
            var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Additive);
            var screen = RenderTexture.GetTemporary(960, 560, 24);
            var pixels = new Texture2D(960, 560, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            Camera.CameraCallback draw = null;
            try
            {
                var host = Array.Find(scene.GetRootGameObjects(), root => root.GetComponent<BoidDemo>() != null);
                Require(host != null, "Scene component");
                var demo = host.GetComponent<BoidDemo>(); demo.Initialize();
                var cam = host.GetComponent<Camera>(); cam.targetTexture = screen;
                for (int i = 0; i < 90; i++) demo.Model.Step(1f / 60f);
                draw = c => { if (c == cam) demo.DrawBoard(960, 560, new Rect(24, 14, 912, 532)); };
                Camera.onPostRender += draw;
                cam.Render(); RenderTexture.active = screen;
                pixels.ReadPixels(new Rect(0, 0, 960, 560), 0, 0);
                var data = pixels.GetPixels32();
                int cyan = Array.FindAll(data, c => c.b > 170 && c.g > 125 && c.r < 170).Length;
                int gold = Array.FindAll(data, c => c.r > 210 && c.g > 125 && c.b < 130).Length;
                Require(cyan > 700 && gold > 20, "Flock and selected marker rendered");
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-captureBoids") >= 0)
                    File.WriteAllBytes(Path.Combine(Application.dataPath, "../../Boids-Demo.png"), pixels.EncodeToPNG());
                Debug.Log($"Rendered flock: {cyan} cyan / {gold} gold pixels.");
            }
            finally
            {
                if (draw != null) Camera.onPostRender -= draw;
                RenderTexture.active = previous;
                EditorSceneManager.CloseScene(scene, true);
                RenderTexture.ReleaseTemporary(screen);
                UnityEngine.Object.DestroyImmediate(pixels);
            }
        }

        private static void Require(bool condition, string test)
        { if (!condition) throw new InvalidOperationException("Boids check failed: " + test); }
    }
}
