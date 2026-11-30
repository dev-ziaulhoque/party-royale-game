using System.Collections;
using System.IO;
using NUnit.Framework;
using PartyRoyale.Core;
using PartyRoyale.MiniGames;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PartyRoyale.Tests
{
    /// <summary>
    /// Scene smoke tests. Each loads a generated scene and lets it play with the local player idle.
    /// With graphics available (run without -nographics) they also save screenshots to build/.
    /// </summary>
    public class MatchScenePlayTests
    {
        static IEnumerator Load(string name)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                $"Assets/_Project/Scenes/{name}.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Editor only");
            yield break;
#endif
        }

        static bool HasGraphics => SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;

        [UnityTest]
        public IEnumerator FullMatch_ThreeRounds_EightPlayers_EndsWithFinalStandings()
        {
            yield return Load("Match");
            var mc = Object.FindAnyObjectByType<MatchController>();
            Assert.IsNotNull(mc);
            mc.autoAdvanceSeconds = 0.3f;
            Time.timeScale = 4f;

            var shotsTaken = new bool[3];
            var seenGames = new System.Collections.Generic.List<MiniGameId>();
            float limit = Time.realtimeSinceStartup + 240f;
            while (mc.Summary == null && Time.realtimeSinceStartup < limit)
            {
                if (mc.Flow != null && mc.Flow.State == MatchState.Playing)
                {
                    var g = mc.Flow.CurrentGame;
                    if (!seenGames.Contains(g)) seenGames.Add(g);
                    int r = mc.Flow.RoundIndex;
                    if (!shotsTaken[r] && mc.Current.Elapsed > 9f && HasGraphics)
                    {
                        shotsTaken[r] = true;
                        SaveShot(Camera.main, $"build/match_round{r + 1}_{g}.png");
                    }
                }
                yield return null;
            }
            Time.timeScale = 1f;

            Assert.IsTrue(mc.Summary.HasValue, "Match did not finish in time");
            CollectionAssert.AreEqual(new[] { MiniGameId.Arena, MiniGameId.Race, MiniGameId.Bazar }, seenGames);
            Assert.AreEqual(MatchState.Final, mc.Flow.State);
            Assert.AreEqual(3, mc.Flow.Scoreboard.RoundsPlayed);
            Assert.AreEqual(8, mc.Players.Length);
            Assert.AreEqual(7, System.Array.FindAll(mc.Players, p => p.IsBot).Length);
            var s = mc.Summary.Value;
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, s.IndividualRanking);
            Assert.That(s.LocalPlacement, Is.InRange(1, 8));
            int totalPoints = 0;
            for (int i = 0; i < 8; i++) totalPoints += mc.Flow.Scoreboard.PointsOf(i);
            Assert.AreEqual(3 * (10 + 8 + 6 + 5 + 4 + 3 + 2 + 1), totalPoints);
            if (HasGraphics) SaveShot(Camera.main, "build/match_final_field.png");
            Debug.Log($"[PartyRoyale] Match done: you placed #{s.LocalPlacement}, round wins {s.LocalRoundWins}, items {s.LocalItemsCollected}");
        }

        [UnityTest]
        public IEnumerator ArenaScene_SingleRound_CompletesWithStandings()
        {
            yield return Load("Arena");
            var mc = Object.FindAnyObjectByType<MatchController>();
            Assert.IsNotNull(mc);
            Time.timeScale = 4f;
            float limit = Time.realtimeSinceStartup + 120f;
            while ((mc.Flow == null || mc.Flow.State != MatchState.RoundEnd) && Time.realtimeSinceStartup < limit)
                yield return null;
            Time.timeScale = 1f;
            Assert.AreEqual(MatchState.RoundEnd, mc.Flow.State);
            Assert.AreEqual(1, mc.Flow.RoundCount);
            Assert.AreEqual(MiniGameId.Arena, mc.Flow.CurrentGame);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, mc.Flow.LastRoundStandings);
            mc.Next();
            Assert.AreEqual(MatchState.Final, mc.Flow.State);
            Assert.IsTrue(mc.Summary.HasValue);
        }

        static void SaveShot(Camera cam, string path)
        {
            // Render as a 9:16 phone would see it.
            var rt = new RenderTexture(540, 960, 24);
            var prev = cam.targetTexture;
            float prevSize = cam.orthographicSize;
            cam.targetTexture = rt;
            cam.aspect = 540f / 960f;
            var fit = cam.GetComponent<CameraFit>();
            if (fit != null) cam.orthographicSize = fit.SizeFor(cam.aspect);
            cam.Render();
            cam.ResetAspect();
            cam.orthographicSize = prevSize;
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
