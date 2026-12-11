// CC-064: playing an event that is not in the FMOD banks does nothing but log one warning, and real events still play.
// CC-066 added event:/SFX/InvalidMove to the banks, so the missing event here is a path that is never in the FMOD project.
using System.Collections;
using ECS.Utilities;
using NUnit.Framework;
using TestSupport;
using UnityEngine;
using UnityEngine.TestTools;

namespace PlayModeTests
{
    public class InvalidMoveAudioTests : PlaythroughTest
    {
        const string Missing = "event:/SFX/NotInTheBanks_TestOnly";

        [UnityTest]
        public IEnumerator AMissingEvent_LogsOneWarningAndNoError_AndARealEventIsStillKnown()
        {
            yield return Driver.OpenMenu();
            SafeOneShot.ResetReported();

            Assert.IsFalse(SafeOneShot.IsEventLoaded(Missing), "The test path is not in the banks.");
            Assert.IsTrue(SafeOneShot.IsEventLoaded(FMODEventPaths.BlockMove.ToString()), "A real event is found in the loaded banks.");

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[Audio\] Could not play event:/SFX/NotInTheBanks_TestOnly"));
            SafeOneShot.Play(Missing);
            SafeOneShot.Play(Missing);
            SafeOneShot.Play(Missing);
            LogAssert.NoUnexpectedReceived(); // the second and third calls logged nothing
        }

        [UnityTest]
        public IEnumerator TheInvalidMoveEvent_IsInTheLoadedBanks()
        {
            yield return Driver.OpenMenu();
            Assert.IsTrue(SafeOneShot.IsEventLoaded(FMODEventPaths.InvalidMove.ToString()),
                "event:/SFX/InvalidMove is in the banks the game loads (CC-066), so an invalid swipe plays a sound instead of a warning.");
        }
    }
}
