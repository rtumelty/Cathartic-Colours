using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ECS.Utilities;
using NUnit.Framework;
using Unity.Collections;

namespace Gameplay.Tests
{
    /// <summary>
    /// CC-068: every FMOD event path the code uses (<see cref="FMODEventPaths"/>) must exist in the built banks.
    /// The banks are read with the FMOD Studio API, not FMOD's editor cache, which covers one platform and can be stale.
    /// Every platform folder found under the bank folder is checked, so a new platform is covered without a code change.
    /// There is deliberately no allow-list: <c>SafeOneShot</c> only warns at runtime when a sound is missing,
    /// so a missing sound has to turn this test red.
    /// </summary>
    public class FMODEventPathTests
    {
        readonly List<string> tempDirs = new List<string>();

        [TearDown]
        public void TearDown()
        {
            foreach (string dir in tempDirs)
            {
                try { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
                catch (IOException) { /* a leftover temp folder is harmless */ }
            }
            tempDirs.Clear();
        }

        // ------------------------------------------------------------------ tests

        [Test]
        public void EveryEventPathIsInTheBanksOnEveryPlatform()
        {
            List<string> problems = FindProblems(RealBankRoot(), CodePaths());

            Assert.IsEmpty(problems, "FMOD event problems:\n" + string.Join("\n", problems));
        }

        [Test]
        public void FakePathIsReportedMissingOnEachPlatform()
        {
            string root = RealBankRoot();
            int platforms = Directory.GetDirectories(root).Length;
            Assert.Greater(platforms, 0, "No platform folders under " + root);

            string real = FMODEventPaths.BlockMove.ToString();
            const string fake = "event:/DoesNotExist";
            List<string> problems = FindProblems(root, new[] { real, fake });

            Assert.AreEqual(platforms, problems.Count(p => p.Contains(fake)), "The fake path should be missing once per platform:\n" + string.Join("\n", problems));
            Assert.IsFalse(problems.Any(p => p.Contains(real)), "The real path should not be reported:\n" + string.Join("\n", problems));
        }

        [Test]
        public void EmptyPlatformFolderFailsWithNoBanksFound()
        {
            string root = NewTempDir();
            Directory.CreateDirectory(Path.Combine(root, "Empty"));

            List<string> problems = FindProblems(root, new[] { "event:/DoesNotExist" });

            Assert.IsTrue(problems.Any(p => p.Contains("no banks found")), string.Join("\n", problems));
        }

        [Test]
        public void RootWithoutPlatformFoldersFails()
        {
            List<string> problems = FindProblems(NewTempDir(), new[] { "event:/DoesNotExist" });

            Assert.IsTrue(problems.Any(p => p.Contains("no platform folders found")), string.Join("\n", problems));
        }

        [Test]
        public void MissingBankRootFails()
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

            List<string> problems = FindProblems(root, new[] { "event:/DoesNotExist" });

            Assert.IsTrue(problems.Any(p => p.Contains("does not exist")), string.Join("\n", problems));
        }

        [Test]
        public void NewPlatformFolderIsCheckedToo()
        {
            string realRoot = RealBankRoot();
            string firstPlatform = Directory.GetDirectories(realRoot).OrderBy(d => d, StringComparer.Ordinal).First();
            string root = NewTempDir();
            foreach (string name in new[] { "FirstPlatform", "ThirdPlatform" })
            {
                string target = Directory.CreateDirectory(Path.Combine(root, name)).FullName;
                foreach (string bank in Directory.GetFiles(firstPlatform, "*.bank"))
                    File.Copy(bank, Path.Combine(target, Path.GetFileName(bank)));
            }

            List<string> problems = FindProblems(root, new[] { "event:/DoesNotExist" });

            Assert.IsTrue(problems.Any(p => p.Contains("ThirdPlatform")), string.Join("\n", problems));
            Assert.IsTrue(problems.Any(p => p.Contains("FirstPlatform")), string.Join("\n", problems));
        }

        // ------------------------------------------------------------------ helpers

        string NewTempDir()
        {
            string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            tempDirs.Add(dir);
            return dir;
        }

        /// <summary>The bank folder from FMOD's settings. It is relative to the Unity project folder, the editor's working directory.</summary>
        static string RealBankRoot() => Path.GetFullPath(FMODUnity.Settings.Instance.SourceBankPath);

        /// <summary>Every event path in <see cref="FMODEventPaths"/>, found by reflection so a new constant is covered automatically.</summary>
        static List<string> CodePaths()
        {
            var paths = new List<string>();
            foreach (PropertyInfo property in typeof(FMODEventPaths).GetProperties(BindingFlags.Public | BindingFlags.Static))
            {
                if (property.PropertyType == typeof(FixedString64Bytes))
                    paths.Add(((FixedString64Bytes)property.GetValue(null)).ToString());
            }
            Assert.IsNotEmpty(paths, "No FixedString64Bytes properties found on FMODEventPaths.");
            return paths;
        }

        /// <summary>
        /// Loads the banks of every platform folder under <paramref name="bankRoot"/> and returns one line per problem:
        /// structural ones (no folder, no banks, no events, a bank that fails to load) and each path that a platform's banks lack.
        /// An empty list means every path exists on every platform.
        /// </summary>
        static List<string> FindProblems(string bankRoot, IEnumerable<string> paths)
        {
            var problems = new List<string>();
            if (!Directory.Exists(bankRoot))
            {
                problems.Add("Bank folder " + bankRoot + " does not exist.");
                return problems;
            }

            string[] platformDirs = Directory.GetDirectories(bankRoot);
            if (platformDirs.Length == 0)
            {
                problems.Add("no platform folders found in " + bankRoot);
                return problems;
            }

            foreach (string dir in platformDirs.OrderBy(d => d, StringComparer.Ordinal))
            {
                string platform = Path.GetFileName(dir);
                HashSet<string> events = ReadEventPaths(dir, platform, problems);
                if (events == null)
                    continue;

                foreach (string path in paths)
                {
                    if (!events.Contains(path))
                        problems.Add(platform + ": " + path + " is missing");
                }
            }
            return problems;
        }

        /// <summary>The event paths in every bank of one platform folder, or null (with a problem added) if none could be read.</summary>
        static HashSet<string> ReadEventPaths(string dir, string platform, List<string> problems)
        {
            string[] bankFiles = Directory.GetFiles(dir, "*.bank");
            if (bankFiles.Length == 0)
            {
                problems.Add(platform + ": no banks found in " + dir);
                return null;
            }

            var events = new HashSet<string>(StringComparer.Ordinal);
            FMOD.Studio.System system = default;
            bool created = false;
            try
            {
                FMOD.RESULT result = FMOD.Studio.System.create(out system);
                if (result != FMOD.RESULT.OK)
                {
                    problems.Add(platform + ": cannot create the FMOD Studio system (" + result + ")");
                    return null;
                }
                created = true;

                // Only metadata is read, so no audio device is needed: NOSOUND also keeps batchmode safe.
                result = system.getCoreSystem(out FMOD.System lowlevel);
                if (result == FMOD.RESULT.OK) result = lowlevel.setOutput(FMOD.OUTPUTTYPE.NOSOUND);
                string key = FMODUnity.Settings.Instance.EncryptionKey;
                if (result == FMOD.RESULT.OK && !string.IsNullOrEmpty(key))
                    result = system.setAdvancedSettings(new FMOD.Studio.ADVANCEDSETTINGS(), key);
                if (result == FMOD.RESULT.OK)
                    result = system.initialize(32, FMOD.Studio.INITFLAGS.ALLOW_MISSING_PLUGINS | FMOD.Studio.INITFLAGS.SYNCHRONOUS_UPDATE, FMOD.INITFLAGS.NORMAL, IntPtr.Zero);
                if (result != FMOD.RESULT.OK)
                {
                    problems.Add(platform + ": cannot set up the FMOD Studio system (" + result + ")");
                    return null;
                }

                var banks = new List<FMOD.Studio.Bank>();
                foreach (string file in bankFiles.OrderBy(f => f, StringComparer.Ordinal))
                {
                    result = system.loadBankFile(file, FMOD.Studio.LOAD_BANK_FLAGS.NORMAL, out FMOD.Studio.Bank bank);
                    if (result == FMOD.RESULT.OK)
                        banks.Add(bank);
                    else
                        problems.Add(platform + ": " + Path.GetFileName(file) + " failed to load (" + result + ")");
                }

                // Read the events only after every bank is loaded: the strings bank supplies the paths.
                foreach (FMOD.Studio.Bank bank in banks)
                {
                    if (bank.getEventList(out FMOD.Studio.EventDescription[] list) != FMOD.RESULT.OK)
                        continue;
                    foreach (FMOD.Studio.EventDescription description in list)
                    {
                        if (description.getPath(out string eventPath) == FMOD.RESULT.OK && !string.IsNullOrEmpty(eventPath))
                            events.Add(eventPath);
                    }
                }
            }
            finally
            {
                if (created)
                    system.release();
            }

            if (events.Count == 0)
            {
                problems.Add(platform + ": no events found in " + dir);
                return null;
            }
            return events;
        }
    }
}
