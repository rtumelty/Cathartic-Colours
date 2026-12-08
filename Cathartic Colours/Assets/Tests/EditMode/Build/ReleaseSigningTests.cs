using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace CatharticColours.Build.Tests
{
    public class ReleaseSigningTests
    {
        const string StorePassword = "s3cret-store-pw";
        const string KeyPassword = "s3cret key pw "; // spaces on purpose
        const string Alias = "upload-key-alias";
        const string KeystorePath = "C:/keys/upload.jks";

        static readonly string[] AllNames =
        {
            AndroidBuildArgs.KeystorePathVariable,
            AndroidBuildArgs.KeystorePasswordVariable,
            AndroidBuildArgs.KeyAliasVariable,
            AndroidBuildArgs.KeyAliasPasswordVariable,
        };

        static Dictionary<string, string> FullEnvironment()
        {
            return new Dictionary<string, string>
            {
                { AndroidBuildArgs.KeystorePathVariable, KeystorePath },
                { AndroidBuildArgs.KeystorePasswordVariable, StorePassword },
                { AndroidBuildArgs.KeyAliasVariable, Alias },
                { AndroidBuildArgs.KeyAliasPasswordVariable, KeyPassword },
            };
        }

        static bool Read(Dictionary<string, string> environment, bool fileExists, out AndroidBuildArgs.ReleaseSigning signing, out string error)
        {
            return AndroidBuildArgs.TryReadReleaseSigning(
                name => environment.TryGetValue(name, out string value) ? value : null,
                path => fileExists,
                out signing,
                out error);
        }

        [Test]
        public void VariableNamesAreTheDocumentedOnes()
        {
            Assert.AreEqual("CC_ANDROID_KEYSTORE_PATH", AndroidBuildArgs.KeystorePathVariable);
            Assert.AreEqual("CC_ANDROID_KEYSTORE_PASS", AndroidBuildArgs.KeystorePasswordVariable);
            Assert.AreEqual("CC_ANDROID_KEY_ALIAS", AndroidBuildArgs.KeyAliasVariable);
            Assert.AreEqual("CC_ANDROID_KEY_ALIAS_PASS", AndroidBuildArgs.KeyAliasPasswordVariable);
        }

        [Test]
        public void ReadsAllValuesWhenPresentAndFileExists()
        {
            Assert.IsTrue(Read(FullEnvironment(), true, out var signing, out string error));
            Assert.IsNull(error);
            Assert.AreEqual(KeystorePath, signing.KeystorePath);
            Assert.AreEqual(StorePassword, signing.KeystorePassword);
            Assert.AreEqual(Alias, signing.KeyAlias);
            Assert.AreEqual(KeyPassword, signing.KeyAliasPassword);
        }

        [Test]
        public void TrimsThePathButNotThePasswords()
        {
            var environment = FullEnvironment();
            environment[AndroidBuildArgs.KeystorePathVariable] = "  " + KeystorePath + "\t";
            string checkedPath = null;

            bool ok = AndroidBuildArgs.TryReadReleaseSigning(
                name => environment[name],
                path => { checkedPath = path; return true; },
                out var signing,
                out _);

            Assert.IsTrue(ok);
            Assert.AreEqual(KeystorePath, signing.KeystorePath);
            Assert.AreEqual(KeystorePath, checkedPath);
            Assert.AreEqual(KeyPassword, signing.KeyAliasPassword);
        }

        [TestCase("CC_ANDROID_KEYSTORE_PATH")]
        [TestCase("CC_ANDROID_KEYSTORE_PASS")]
        [TestCase("CC_ANDROID_KEY_ALIAS")]
        [TestCase("CC_ANDROID_KEY_ALIAS_PASS")]
        public void FailsWhenAVariableIsMissing(string missingName)
        {
            var environment = FullEnvironment();
            environment.Remove(missingName);

            Assert.IsFalse(Read(environment, true, out _, out string error));
            StringAssert.Contains(missingName, error);
            // The path variable shares no prefix with the others, so it only appears when it is the missing one.
            if (missingName != AndroidBuildArgs.KeystorePathVariable)
                StringAssert.DoesNotContain(AndroidBuildArgs.KeystorePathVariable, error);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("\t")]
        public void EmptyAndWhitespaceValuesCountAsMissing(string value)
        {
            foreach (string name in AllNames)
            {
                var environment = FullEnvironment();
                environment[name] = value;

                Assert.IsFalse(Read(environment, true, out _, out string error), name);
                StringAssert.Contains(name, error);
            }
        }

        [Test]
        public void ReportsEveryMissingNameInOneError()
        {
            var environment = FullEnvironment();
            environment.Remove(AndroidBuildArgs.KeystorePasswordVariable);
            environment[AndroidBuildArgs.KeyAliasVariable] = " ";
            environment.Remove(AndroidBuildArgs.KeyAliasPasswordVariable);

            Assert.IsFalse(Read(environment, true, out _, out string error));
            StringAssert.Contains(AndroidBuildArgs.KeystorePasswordVariable, error);
            StringAssert.Contains(AndroidBuildArgs.KeyAliasVariable, error);
            StringAssert.Contains(AndroidBuildArgs.KeyAliasPasswordVariable, error);
            StringAssert.DoesNotContain(AndroidBuildArgs.KeystorePathVariable, error);
        }

        [Test]
        public void ReportsAllFourWhenNothingIsSet()
        {
            Assert.IsFalse(Read(new Dictionary<string, string>(), true, out _, out string error));
            foreach (string name in AllNames)
                StringAssert.Contains(name, error);
        }

        [Test]
        public void FailsWhenTheKeystoreFileIsMissing()
        {
            Assert.IsFalse(Read(FullEnvironment(), false, out _, out string error));
            StringAssert.Contains(AndroidBuildArgs.KeystorePathVariable, error);
            StringAssert.Contains("not found", error);
        }

        [Test]
        public void ErrorsAndToStringNeverContainSecrets()
        {
            var errors = new List<string>();

            // Missing variable.
            var missingOne = FullEnvironment();
            missingOne.Remove(AndroidBuildArgs.KeyAliasVariable);
            Read(missingOne, true, out _, out string missingError);
            errors.Add(missingError);

            // Missing file.
            Read(FullEnvironment(), false, out _, out string fileError);
            errors.Add(fileError);

            foreach (string error in errors)
            {
                StringAssert.DoesNotContain(StorePassword, error);
                StringAssert.DoesNotContain(KeyPassword.Trim(), error);
                StringAssert.DoesNotContain(Alias, error);
                StringAssert.DoesNotContain(KeystorePath, error);
            }

            Assert.IsTrue(Read(FullEnvironment(), true, out var signing, out _));
            string text = signing.ToString();
            StringAssert.DoesNotContain(StorePassword, text);
            StringAssert.DoesNotContain(KeyPassword.Trim(), text);
            StringAssert.DoesNotContain(Alias, text);
            StringAssert.DoesNotContain(KeystorePath, text);
        }

        [Test]
        public void NullDelegatesThrow()
        {
            Assert.Throws<ArgumentNullException>(() =>
                AndroidBuildArgs.TryReadReleaseSigning(null, path => true, out _, out _));
            Assert.Throws<ArgumentNullException>(() =>
                AndroidBuildArgs.TryReadReleaseSigning(name => "x", null, out _, out _));
        }

        [Test]
        public void OnlyReleaseBuildsRequireSigning()
        {
            Assert.IsFalse(AndroidBuildArgs.RequiresReleaseSigning(true));
            Assert.IsTrue(AndroidBuildArgs.RequiresReleaseSigning(false));
        }

        [Test]
        public void ReleaseWithNoDefinesHasNoProbe()
        {
            Assert.IsTrue(AndroidBuildArgs.TryCheckReleaseHasNoProbe(false, new string[0], out string error));
            Assert.IsNull(error);
        }

        [Test]
        public void ReleaseWithNullDefinesHasNoProbe()
        {
            Assert.IsTrue(AndroidBuildArgs.TryCheckReleaseHasNoProbe(false, null, out string error));
            Assert.IsNull(error);
        }

        [Test]
        public void ReleaseWithUnrelatedDefinesHasNoProbe()
        {
            var defines = new[] { "FOO", "DEVELOPMENT_BUILD_EXTRA", "development_build" };
            Assert.IsTrue(AndroidBuildArgs.TryCheckReleaseHasNoProbe(false, defines, out _));
        }

        [Test]
        public void DevelopmentBuildFailsTheProbeCheck()
        {
            Assert.IsFalse(AndroidBuildArgs.TryCheckReleaseHasNoProbe(true, null, out string error));
            StringAssert.Contains("ADR-007", error);
        }

        [Test]
        public void DevelopmentBuildDefineFailsTheProbeCheck()
        {
            var defines = new[] { "FOO", " DEVELOPMENT_BUILD " };
            Assert.IsFalse(AndroidBuildArgs.TryCheckReleaseHasNoProbe(false, defines, out string error));
            StringAssert.Contains("DEVELOPMENT_BUILD", error);
        }
    }
}
