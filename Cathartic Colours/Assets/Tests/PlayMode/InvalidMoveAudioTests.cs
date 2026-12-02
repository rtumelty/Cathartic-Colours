// CC-064: playing an event that is not in the FMOD banks does nothing but log one warning, and real events still play.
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
        [UnityTest]
        public IEnumerator AMissingEvent_LogsOneWarningAndNoError_AndARealEventIsStillKnown()
        {
            yield return Driver.OpenMenu();
            SafeOneShot.ResetReported();
            string missing = FMODEventPaths.InvalidMove.ToString();

            if (SafeOneShot.IsEventLoaded(missing))
                Assert.Ignore("The InvalidMove event is in the banks now: nothing is missing.");

            Assert.IsTrue(SafeOneShot.IsEventLoaded(FMODEventPaths.BlockMove.ToString()), "A real event is found in the loaded banks.");

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[Audio\] Could not play event:/SFX/InvalidMove"));
            SafeOneShot.Play(missing);
            SafeOneShot.Play(missing);
            SafeOneShot.Play(missing);
            LogAssert.NoUnexpectedReceived(); // the second and third calls logged nothing
        }
    }
}
