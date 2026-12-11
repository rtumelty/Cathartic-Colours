using System;
using System.Collections.Generic;
using FMODUnity;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace ECS.Utilities
{
    /// <summary>
    /// Plays an FMOD one-shot without ever throwing, and reports a path that can't be played once (CC-064).
    /// <c>RuntimeManager.PlayOneShot(string)</c> catches <c>EventNotFoundException</c> and logs a warning on every call,
    /// and FMOD's own <c>lookupID</c> logs an error for an unknown path (which also fails PlayMode tests). That would
    /// flood the Console for an event that isn't in the banks yet. So this first checks the path against the events
    /// of the loaded banks (read once, and again only when a path is not found) and skips a missing one with a single
    /// warning per path. If the loaded banks' event paths can't be read, it plays directly and relies on the catch.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class SafeOneShot
    {
        static readonly HashSet<string> reported = new HashSet<string>();
        static readonly HashSet<string> loadedPaths = new HashSet<string>();

        /// <summary>
        /// True the first time it is called for this path and false after that, so the caller logs once per path.
        /// Pure bookkeeping: no FMOD.
        /// </summary>
        public static bool ShouldReport(string path, HashSet<string> alreadyReported)
        {
            return alreadyReported.Add(path ?? string.Empty);
        }

        /// <summary>Forgets which paths were reported and which events were seen (tests).</summary>
        public static void ResetReported()
        {
            reported.Clear();
            loadedPaths.Clear();
        }

        /// <summary>True when the path is the path of an event in a loaded bank (false while no bank paths can be read).</summary>
        public static bool IsEventLoaded(string path)
        {
            if (loadedPaths.Contains(path)) return true;
            Refresh();
            return loadedPaths.Contains(path);
        }

        /// <summary>Plays the event at the origin. A missing event or any FMOD failure logs one warning per path.</summary>
        public static void Play(string path)
        {
            if (reported.Contains(path ?? string.Empty))
                return;

            try
            {
                if (!loadedPaths.Contains(path))
                {
                    Refresh();
                    // Only a readable, non-empty event list can say an event is missing.
                    if (loadedPaths.Count > 0 && !loadedPaths.Contains(path))
                    {
                        Report(path, "it is not in the loaded FMOD banks");
                        return;
                    }
                }

                var guid = RuntimeManager.PathToGUID(path);
                RuntimeManager.PlayOneShot(guid, Vector3.zero);
            }
            catch (Exception exception)
            {
                Report(path, exception.Message);
            }
        }

        static void Report(string path, string reason)
        {
            if (ShouldReport(path, reported))
                Debug.LogWarning("[Audio] Could not play " + path + " (" + reason + "); further failures for it stay silent.");
        }

        // Reads the path of every event in every loaded bank (needs the strings bank, which FMOD for Unity loads).
        static void Refresh()
        {
            try
            {
                var system = RuntimeManager.StudioSystem;
                if (!system.isValid()) return;
                if (system.getBankList(out FMOD.Studio.Bank[] banks) != FMOD.RESULT.OK) return;
                foreach (var bank in banks)
                {
                    if (bank.getEventList(out FMOD.Studio.EventDescription[] events) != FMOD.RESULT.OK) continue;
                    foreach (var description in events)
                    {
                        if (description.getPath(out string eventPath) == FMOD.RESULT.OK && !string.IsNullOrEmpty(eventPath))
                            loadedPaths.Add(eventPath);
                    }
                }
            }
            catch (Exception)
            {
                // Leave the set as it is: Play then falls back to playing directly.
            }
        }
    }
}
