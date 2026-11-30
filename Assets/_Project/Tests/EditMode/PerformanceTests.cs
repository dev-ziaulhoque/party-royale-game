using System;
using NUnit.Framework;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Tests
{
    /// <summary>GC audit (Build Guide section 11): simulation ticks and state sync must not allocate.</summary>
    public class PerformanceTests
    {
        static long Measure(Action warmup, Action work)
        {
            warmup();
            GC.Collect();
            long before = GC.GetAllocatedBytesForCurrentThread();
            work();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }

        [Test]
        public void ArenaStep_DoesNotAllocate()
        {
            var cfg = ScriptableObject.CreateInstance<ArenaConfig>();
            var sim = new ArenaSim(cfg, new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, new[] { false, true, true, true, true, true, true, true }, 3);
            var buf = new float[sim.StateSize];
            long bytes = Measure(() => { for (int i = 0; i < 60; i++) sim.Step(); },
                () => { for (int i = 0; i < 600 && !sim.IsDone; i++) { sim.Step(); sim.ExportState(buf); } });
            Assert.AreEqual(0, bytes, "Arena step + export allocated");
            UnityEngine.Object.DestroyImmediate(cfg);
        }

        [Test]
        public void RaceStep_DoesNotAllocate()
        {
            var cfg = ScriptableObject.CreateInstance<RaceConfig>();
            var sim = new RaceSim(cfg, new[] { false, true, true, true, true, true, true, true }, 3);
            var buf = new float[sim.StateSize];
            long bytes = Measure(() => { for (int i = 0; i < 60; i++) sim.Step(); },
                () => { for (int i = 0; i < 600 && !sim.IsDone; i++) { sim.Step(); sim.ExportState(buf); sim.PositionOf(0); } });
            Assert.AreEqual(0, bytes, "Race step + export allocated");
            UnityEngine.Object.DestroyImmediate(cfg);
        }

        [Test]
        public void BazarStep_DoesNotAllocate()
        {
            var cfg = ScriptableObject.CreateInstance<BazarConfig>();
            var sim = new BazarSim(cfg, new[] { false, true, true, true, true, true, true, true }, 3);
            var buf = new float[sim.StateSize];
            long bytes = Measure(() => { for (int i = 0; i < 60; i++) sim.Step(); },
                () => { for (int i = 0; i < 600 && !sim.IsDone; i++) { sim.Step(); sim.ExportState(buf); } });
            Assert.AreEqual(0, bytes, "Bazar step + export allocated");
            UnityEngine.Object.DestroyImmediate(cfg);
        }

        [Test]
        public void Tutorial_ThreeTipsInOrder_OnceEach()
        {
            int step = 0;
            var t = new TutorialFlow(() => step, s => step = s);
            Assert.IsNull(t.Trigger(TutorialTip.Boost), "tips come in order");
            Assert.AreEqual(TutorialTip.Steer, t.Trigger(TutorialTip.Steer));
            Assert.IsNull(t.Trigger(TutorialTip.Steer), "only once");
            Assert.AreEqual(TutorialTip.Boost, t.Trigger(TutorialTip.Boost));
            Assert.IsFalse(t.Done);
            Assert.AreEqual(TutorialTip.Rewards, t.Trigger(TutorialTip.Rewards));
            Assert.IsTrue(t.Done);
            Assert.IsNull(t.Trigger(TutorialTip.Steer));
        }

        [Test]
        public void Sfx_EveryEffectHasADefinition()
        {
            foreach (SfxId id in Enum.GetValues(typeof(SfxId)))
            {
                var d = SfxDefs.Of(id);
                Assert.Greater(d.Freq, 0f, id.ToString());
                Assert.That(d.Duration, Is.InRange(0.03f, 0.5f), id.ToString());
            }
        }

        [Test]
        public void FrameRateSetting_OnlyThirtyOrSixty_AndTutorialPersists()
        {
            var config = ScriptableObject.CreateInstance<EconomyConfig>();
            var store = new InMemorySaveStore();
            var svc = new LocalEconomyService(config, store, new SystemClock());
            Assert.AreEqual(60, svc.Settings.frameRate);
            svc.Settings.frameRate = 45;
            svc.SaveSettings();
            Assert.AreEqual(60, svc.Settings.frameRate, "invalid values fall back to 60");
            svc.Settings.frameRate = 30;
            svc.SaveSettings();
            svc.SetTutorialStep(2);
            var again = new LocalEconomyService(config, store, new SystemClock());
            Assert.AreEqual(30, again.Settings.frameRate);
            Assert.AreEqual(2, again.TutorialStep);
            again.SetTutorialStep(1);
            Assert.AreEqual(2, again.TutorialStep, "progress never goes backwards");
            UnityEngine.Object.DestroyImmediate(config);
        }
    }
}
