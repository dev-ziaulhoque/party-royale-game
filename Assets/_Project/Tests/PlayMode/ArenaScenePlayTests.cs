using System.Collections;
using System.IO;
using NUnit.Framework;
using PartyRoyale.MiniGames;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PartyRoyale.Tests
{
    /// <summary>
    /// Loads the generated Arena scene and lets a full round play out (local player idle, 7 bots).
    /// When graphics are available it also saves build/arena_shot.png for a visual check.
    /// </summary>
    public class ArenaScenePlayTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Arena.unity";

        [UnityTest]
        public IEnumerator ArenaScene_CompletesARound_AndReportsStandings()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Editor only");
            yield break;
#endif
            var boot = Object.FindAnyObjectByType<ArenaSceneBootstrap>();
            Assert.IsNotNull(boot, "Bootstrap missing in Arena scene");
            Time.timeScale = 4f;

            bool shot = false;
            float limit = Time.realtimeSinceStartup + 120f;
            while (!boot.RoundComplete && Time.realtimeSinceStartup < limit)
            {
                if (!shot && boot.game.Elapsed > 8.6f && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                {
                    shot = true;
                    SaveShot(Camera.main, "build/arena_shot.png");
                }
                yield return null;
            }
            Time.timeScale = 1f;

            Assert.IsTrue(boot.RoundComplete, "Round did not finish in time");
            Assert.AreEqual(8, boot.LastStandings.Length);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, boot.LastStandings);
            Assert.IsTrue(boot.game.IsDone());
            Debug.Log($"[PartyRoyale] Arena round finished at t={boot.game.Elapsed:F1}s, winner seat {boot.LastStandings[0]}");
        }

        static void SaveShot(Camera cam, string path)
        {
            var rt = new RenderTexture(540, 960, 24);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            cam.targetTexture = prev;
            RenderTexture.active = null;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
        }
    }
}
