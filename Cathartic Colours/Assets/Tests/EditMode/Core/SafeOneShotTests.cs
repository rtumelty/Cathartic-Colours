// CC-064: the "report once per path" bookkeeping behind SafeOneShot, which needs no FMOD.
using System.Collections.Generic;
using ECS.Utilities;
using NUnit.Framework;

namespace ECS.Tests
{
    public class SafeOneShotTests
    {
        [Test]
        public void AMissingPath_IsReportedOnce_AndEachPathHasItsOwnReport()
        {
            var reported = new HashSet<string>();
            Assert.IsTrue(SafeOneShot.ShouldReport("event:/SFX/InvalidMove", reported), "First failure is reported.");
            Assert.IsFalse(SafeOneShot.ShouldReport("event:/SFX/InvalidMove", reported), "Repeats stay silent.");
            Assert.IsFalse(SafeOneShot.ShouldReport("event:/SFX/InvalidMove", reported));
            Assert.IsTrue(SafeOneShot.ShouldReport("event:/Other", reported), "Another path is reported on its own.");
            Assert.IsTrue(SafeOneShot.ShouldReport(null, reported), "A null path doesn't throw.");
        }
    }
}
