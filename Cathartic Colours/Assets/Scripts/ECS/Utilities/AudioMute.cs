using System;
using FMODUnity;

namespace ECS.Utilities
{
    /// <summary>
    /// Silences FMOD's output for unattended test runs (CC-081) without stopping any event. It mutes the core
    /// system's master channel group, the last stage before the speakers: Studio events are still created, played and
    /// counted, so <see cref="SafeOneShot"/>, its "Could not play" warning and the tests that check events are unchanged.
    /// Audio never feeds the simulation, so the board, the recorded-game hashes and the timing are unchanged too.
    /// The game itself never calls this; the test support assembly does (TestSupport.TestRunAudio).
    /// </summary>
    public static class AudioMute
    {
        /// <summary>
        /// Whether a run of the test assemblies is unattended and should be silent: a headless editor run
        /// (batch mode: the command-line PlayMode suite and tools/run-playthrough.ps1), or a player built with the tests
        /// (the on-phone test app). Tests started from the editor's Test Runner window keep their sound.
        /// </summary>
        public static bool ShouldMuteTestRun(bool isEditor, bool isBatchMode) => !isEditor || isBatchMode;

        /// <summary>Mutes FMOD's master channel group. False if FMOD isn't running or refused.</summary>
        public static bool MuteAll() => SetMute(true);

        /// <summary>True when FMOD's master channel group is muted.</summary>
        public static bool IsMuted()
        {
            try
            {
                var core = RuntimeManager.CoreSystem;
                if (!core.hasHandle() || core.getMasterChannelGroup(out FMOD.ChannelGroup master) != FMOD.RESULT.OK)
                    return false;
                return master.getMute(out bool muted) == FMOD.RESULT.OK && muted;
            }
            catch (Exception)
            {
                return false;
            }
        }

        static bool SetMute(bool mute)
        {
            try
            {
                var core = RuntimeManager.CoreSystem;
                if (!core.hasHandle() || core.getMasterChannelGroup(out FMOD.ChannelGroup master) != FMOD.RESULT.OK)
                    return false;
                return master.setMute(mute) == FMOD.RESULT.OK;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
