// DeviceTestResults (CC-047, ADR-007): writes a test player's results to a file on the device, so tools/ can pull
// them over USB with adb instead of relying on the Test Framework's editor connection.
//
// In the editor this does nothing. In a player built by tools/device-tests.ps1 (build only, no editor connection) it:
//   - clears <persistentDataPath>/cc-test-results/ when the run starts,
//   - logs one "CC-TEST" line per finished test to logcat, so the script can show progress,
//   - writes results.xml (NUnit 3 shape: a <test-run> with totals around the test suites, like -testResults) and then
//     a "done" marker, and quits the app.
// Screenshots from GameDriver go to <persistentDataPath>/cc-test-results/screenshots in a player.

using System;
using System.IO;
using System.Text;
using NUnit.Framework.Interfaces;
using TestSupport;
using UnityEngine;
using UnityEngine.TestRunner;

[assembly: TestRunCallback(typeof(DeviceTestResults))]

namespace TestSupport
{
    public class DeviceTestResults : ITestRunCallback
    {
        public const string FolderName = "cc-test-results";
        public const string ResultsFileName = "results.xml";
        public const string DoneFileName = "done";
        public const string LogTag = "CC-TEST";

        /// <summary>The device folder the script pulls: results, the done marker and the screenshots.</summary>
        public static string Folder => Path.Combine(Application.persistentDataPath, FolderName);

        static bool Active => !Application.isEditor;

        public void RunStarted(ITest testsToRun)
        {
            if (!Active)
                return;
            try
            {
                if (Directory.Exists(Folder))
                    Directory.Delete(Folder, true);
                Directory.CreateDirectory(Folder);
            }
            catch (Exception e)
            {
                Debug.LogError($"{LogTag} could not clear {Folder}: {e.Message}");
            }
            Debug.Log($"{LogTag} run started: {testsToRun.TestCaseCount} tests");
        }

        public void TestStarted(ITest test)
        {
        }

        public void TestFinished(ITestResult result)
        {
            if (!Active || result.Test.IsSuite)
                return;
            Debug.Log($"{LogTag} {result.ResultState.Status} {result.Test.FullName} ({result.Duration:0.0} s)");
        }

        public void RunFinished(ITestResult testResults)
        {
            if (!Active)
                return;
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(Path.Combine(Folder, ResultsFileName), ToXml(testResults), new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(Folder, DoneFileName), DateTime.UtcNow.ToString("o"));
                Debug.Log($"{LogTag} run finished: passed {testResults.PassCount}, failed {testResults.FailCount}, skipped {testResults.SkipCount}");
            }
            catch (Exception e)
            {
                Debug.LogError($"{LogTag} could not write results to {Folder}: {e}");
            }
            Application.Quit();
        }

        /// <summary>The results in the NUnit 3 shape tools/run-playthrough.ps1 reads: a test-run element with totals.</summary>
        public static string ToXml(ITestResult result)
        {
            int total = result.PassCount + result.FailCount + result.SkipCount + result.InconclusiveCount;
            var builder = new StringBuilder();
            builder.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n");
            builder.AppendFormat(
                "<test-run id=\"2\" testcasecount=\"{0}\" result=\"{1}\" total=\"{0}\" passed=\"{2}\" failed=\"{3}\" inconclusive=\"{4}\" skipped=\"{5}\" asserts=\"{6}\" duration=\"{7:0.000}\" platform=\"{8}\">\n",
                total, Escape(result.ResultState.Status.ToString()), result.PassCount, result.FailCount, result.InconclusiveCount,
                result.SkipCount, result.AssertCount, result.Duration, Escape(Application.platform.ToString()));
            builder.Append(result.ToXml(true).OuterXml);
            builder.Append("\n</test-run>\n");
            return builder.ToString();
        }

        static string Escape(string text) => System.Security.SecurityElement.Escape(text);
    }
}
