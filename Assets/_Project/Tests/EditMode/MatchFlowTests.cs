using System;
using System.Collections.Generic;
using NUnit.Framework;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Tests
{
    public class MatchFlowTests
    {
        static readonly int[] Identity = { 0, 1, 2, 3, 4, 5, 6, 7 };
        static readonly int[] Points = { 10, 8, 6, 5, 4, 3, 2, 1 };

        [Test]
        public void ForMode_SetsTeamSizeAndSlots()
        {
            Assert.AreEqual(1, MatchSettings.ForMode(GameMode.Solo).TeamSize);
            Assert.AreEqual(2, MatchSettings.ForMode(GameMode.Duo).TeamSize);
            Assert.AreEqual(4, MatchSettings.ForMode(GameMode.Squad).TeamSize);
            Assert.AreEqual(2, MatchSettings.ForMode(GameMode.Custom).TeamSize);
            Assert.AreEqual(2, MatchSettings.ForMode(GameMode.Duo).RoomSlots);
            Assert.AreEqual(4, MatchSettings.ForMode(GameMode.Squad).RoomSlots);
            Assert.AreEqual(4, MatchSettings.ForMode(GameMode.Custom).RoomSlots);
            CollectionAssert.AreEqual(MatchSettings.AllMiniGames, MatchSettings.ForMode(GameMode.Solo).Rounds);
        }

        [Test]
        public void Custom_ToggleRound_KeepsCanonicalOrder_AndNeverEmpty()
        {
            var s = MatchSettings.ForMode(GameMode.Custom);
            Assert.IsTrue(s.ToggleRound(MiniGameId.Arena));
            Assert.IsTrue(s.ToggleRound(MiniGameId.Race));
            CollectionAssert.AreEqual(new[] { MiniGameId.Bazar }, s.Rounds);
            Assert.IsFalse(s.ToggleRound(MiniGameId.Bazar), "last round cannot be removed");
            Assert.IsTrue(s.ToggleRound(MiniGameId.Arena));
            CollectionAssert.AreEqual(new[] { MiniGameId.Arena, MiniGameId.Bazar }, s.Rounds);
            Assert.IsTrue(s.ToggleRound(MiniGameId.Race));
            CollectionAssert.AreEqual(MatchSettings.AllMiniGames, s.Rounds);
        }

        [Test]
        public void Custom_TeamSize_OnlyOneTwoFour()
        {
            var s = MatchSettings.ForMode(GameMode.Custom);
            s.SetTeamSize(4);
            Assert.AreEqual(4, s.TeamSize);
            Assert.Throws<ArgumentOutOfRangeException>(() => s.SetTeamSize(3));
            Assert.Throws<InvalidOperationException>(() => MatchSettings.ForMode(GameMode.Duo).SetTeamSize(1));
            Assert.Throws<InvalidOperationException>(() => MatchSettings.ForMode(GameMode.Solo).ToggleRound(MiniGameId.Arena));
        }

        [Test]
        public void Flow_RunsThreeRoundsToFinal()
        {
            var flow = new MatchFlow(MatchSettings.ForMode(GameMode.Solo), Points, 8);
            var seen = new List<MatchState>();
            flow.StateChanged += seen.Add;

            Assert.AreEqual(MatchState.Lobby, flow.State);
            flow.Start();
            for (int r = 0; r < 3; r++)
            {
                Assert.AreEqual(MatchState.Intro, flow.State);
                Assert.AreEqual(MatchSettings.AllMiniGames[r], flow.CurrentGame);
                flow.BeginPlaying();
                flow.EndRound(Identity);
                Assert.AreEqual(MatchState.RoundEnd, flow.State);
                flow.Advance();
            }
            Assert.AreEqual(MatchState.Final, flow.State);
            Assert.AreEqual(30, flow.Scoreboard.PointsOf(0));
            Assert.AreEqual(3, flow.RoundWinsOf(0));
            Assert.AreEqual(0, flow.RoundWinsOf(1));
            Assert.AreEqual(10, seen.Count); // Intro + 3 * (Playing, RoundEnd) + 2 Intro + Final
        }

        [Test]
        public void Flow_RejectsOutOfOrderTransitions()
        {
            var flow = new MatchFlow(MatchSettings.ForMode(GameMode.Solo), Points, 8);
            Assert.Throws<InvalidOperationException>(() => flow.BeginPlaying());
            Assert.Throws<InvalidOperationException>(() => flow.EndRound(Identity));
            flow.Start();
            Assert.Throws<InvalidOperationException>(() => flow.Advance());
        }

        [Test]
        public void Flow_CustomSingleRound_EndsAfterOne()
        {
            var s = MatchSettings.ForMode(GameMode.Custom);
            s.ToggleRound(MiniGameId.Arena);
            s.ToggleRound(MiniGameId.Bazar);
            var flow = new MatchFlow(s, Points, 8);
            flow.Start();
            Assert.AreEqual(MiniGameId.Race, flow.CurrentGame);
            flow.BeginPlaying();
            flow.EndRound(Identity);
            Assert.IsTrue(flow.IsLastRound);
            flow.Advance();
            Assert.AreEqual(MatchState.Final, flow.State);
        }

        [Test]
        public void Reset_ClearsScoresAndReturnsToLobby()
        {
            var flow = new MatchFlow(MatchSettings.ForMode(GameMode.Solo), Points, 8);
            flow.Start(); flow.BeginPlaying(); flow.EndRound(Identity);
            flow.Reset();
            Assert.AreEqual(MatchState.Lobby, flow.State);
            Assert.AreEqual(0, flow.Scoreboard.PointsOf(0));
            Assert.AreEqual(0, flow.RoundWinsOf(0));
        }

        [Test]
        public void OfflineRoster_LocalPlusLabelledBots_WithTeams()
        {
            var cfg = ScriptableObject.CreateInstance<MatchConfig>();
            var roster = PlayerInfo.CreateOfflineRoster(cfg, 2, "#2F7DE1");
            Assert.AreEqual(8, roster.Length);
            Assert.IsTrue(roster[0].IsLocal);
            Assert.IsFalse(roster[0].IsBot);
            Assert.AreEqual("You", roster[0].Name);
            for (int i = 1; i < 8; i++) Assert.IsTrue(roster[i].IsBot);
            Assert.AreEqual("Sumon", roster[1].Name);
            Assert.AreEqual(0, roster[1].Team);
            Assert.AreEqual(3, roster[7].Team);
            UnityEngine.Object.DestroyImmediate(cfg);
        }

        [Test]
        public void Codes_FormatAndValidate()
        {
            var rng = new System.Random(1);
            for (int i = 0; i < 50; i++)
            {
                Assert.IsTrue(RoomCode.IsValid(RoomCode.Generate(rng)));
                Assert.IsTrue(FriendCode.IsValid(FriendCode.Generate(rng)));
            }
            Assert.AreEqual("BD-4821", RoomCode.Normalize(" bd-4821 "));
            Assert.IsFalse(RoomCode.IsValid("BD-482"));
            Assert.AreEqual("RK5T82", FriendCode.Normalize(" rk5t82"));
            Assert.IsFalse(FriendCode.IsValid("RK-5T8"));
            Assert.IsFalse(FriendCode.IsValid("ABCDE"));
        }
    }
}
