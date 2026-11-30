using NUnit.Framework;
using PartyRoyale.Core;
using PartyRoyale.Editor;
using UnityEditor;
using UnityEditor.Build;

namespace PartyRoyale.Tests
{
    public class SetupTests
    {
        [Test]
        public void GameInfo_MatchesBuildGuide()
        {
            Assert.AreEqual(8, GameInfo.PlayersPerMatch);
            Assert.AreEqual(3, GameInfo.RoundsPerMatch);
        }

        [Test]
        public void ApplyPlayerSettings_SetsAndroidRequirements()
        {
            ProjectSetup.Apply();
            Assert.AreEqual(UIOrientation.Portrait, PlayerSettings.defaultInterfaceOrientation);
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android));
            Assert.AreEqual(AndroidArchitecture.ARM64, PlayerSettings.Android.targetArchitectures);
            Assert.AreEqual(ProjectSetup.TargetApiLevel, (int)PlayerSettings.Android.targetSdkVersion);
            Assert.AreEqual(ProjectSetup.MinApiLevel, (int)PlayerSettings.Android.minSdkVersion);
        }
    }
}
