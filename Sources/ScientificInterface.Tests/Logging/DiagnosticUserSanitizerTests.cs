
// SPDX-License-Identifier: EUPL-1.2
// This file is part of Ecopath with Ecosim (EwE).
// Copyright © 1991– Ecopath International Initiative (EII)


using System;
using System.IO;
using System.Threading.Tasks;
using ScientificInterface;
using Xunit;

namespace Logging
{


    /// <summary>
    /// Tests the removal of known personal information from diagnostic text
    /// before it is transmitted to external diagnostic services.
    /// </summary>
    /// <remarks>
    /// The sanitizer deliberately relies on information obtained from the
    /// current execution environment rather than attempting to identify
    /// arbitrary usernames or personal directory structures.
    ///
    /// This approach avoids assumptions about operating systems, localization,
    /// directory layouts, and redirected user folders.
    ///
    /// The sanitizer is not intended to be a general-purpose anonymizer.
    /// Personal information unrelated to the known execution environment
    /// is outside the scope of these tests.
    ///
    /// Tests involving special folders use actual environment paths rather
    /// than hard-coded paths to remain portable across execution environments.
    /// </remarks>
    public sealed class DiagnosticUserSanitizerTests
    {
        // ------------------------------------------------------------
        // Environment-specific paths
        // ------------------------------------------------------------

        /// <summary>
        /// Temporary files may be stored in user-specific directories.
        /// Their location must be obtained from the execution environment.
        /// </summary>
        [Fact]
        public void Sanitize_TemporaryDirectory()
        {
            AssertPathReplacement(Path.GetTempPath(), "<temp>");
        }

        /// <summary>
        /// Roaming application data may expose personal directory names.
        /// </summary>
        [Fact]
        public void Sanitize_ApplicationData()
        {
            AssertFolderReplacement(
                Environment.SpecialFolder.ApplicationData, "<appdata>");
        }

        /// <summary>
        /// Local application data may expose personal directory names.
        /// </summary>
        [Fact]
        public void Sanitize_LocalApplicationData()
        {
            AssertFolderReplacement(
                Environment.SpecialFolder.LocalApplicationData,
                "<localappdata>");
        }

        /// <summary>
        /// Document folders may be localized or redirected to locations
        /// outside the user's profile directory.
        /// </summary>
        [Fact]
        public void Sanitize_MyDocuments()
        {
            AssertFolderReplacement(
                Environment.SpecialFolder.MyDocuments, "<documents>");
        }

        /// <summary>
        /// Desktop directories may be localized or redirected.
        /// Their actual filesystem location must be respected.
        /// </summary>
        [Fact]
        public void Sanitize_DesktopDirectory()
        {
            AssertFolderReplacement(
                Environment.SpecialFolder.DesktopDirectory, "<desktop>");
        }

        /// <summary>
        /// The actual user profile directory must be sanitized without
        /// making assumptions about its name or location.
        /// </summary>
        [Fact]
        public void Sanitize_UserProfile()
        {
            AssertFolderReplacement(
                Environment.SpecialFolder.UserProfile, "<userprofile>");
        }

        /// <summary>
        /// More specific directories must take precedence over their
        /// parent directories to preserve useful diagnostic context.
        /// For example, application data should be identified as such
        /// rather than merely as part of the user profile.
        /// </summary>
        [Fact]
        public void Sanitize_SpecificPathTakesPrecedence()
        {
            string profile = Environment.GetFolderPath(
                Environment.SpecialFolder.UserProfile);

            string appData = Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData);

            if (string.IsNullOrEmpty(profile) ||
                string.IsNullOrEmpty(appData))
                return;

            if (!appData.StartsWith(
                profile.TrimEnd('\\', '/') + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
                return;

            AssertPathReplacement(appData, "<appdata>");
        }

        /// <summary>
        /// Known personal directories must remain protected even when
        /// no explicit username has been supplied.
        /// </summary>
        [Fact]
        public void Sanitize_EmptyUsername_StillProtectsProfile()
        {
            string profile = Environment.GetFolderPath(
                Environment.SpecialFolder.UserProfile);

            if (string.IsNullOrEmpty(profile))
                return;

            DiagnosticUserSanitizer sanitizer =
                new DiagnosticUserSanitizer(string.Empty);

            string input = Path.Combine(profile, "model.ewemdb");
            string expected = "<userprofile>" + Path.DirectorySeparatorChar + "model.ewemdb";

            Assert.Equal(expected, sanitizer.Sanitize(input));
        }

        // ------------------------------------------------------------
        // User identity
        // ------------------------------------------------------------

        /// <summary>
        /// The actual username of the current execution environment
        /// must be removed from diagnostic text.
        /// </summary>
        [Fact]
        public void Sanitize_CurrentUsername()
        {
            string username = Environment.UserName;

            DiagnosticUserSanitizer sanitizer =
                new DiagnosticUserSanitizer(username);

            Assert.Equal("<user>", sanitizer.Sanitize(username));
        }

        /// <summary>
        /// An explicitly supplied username must be sanitized independently
        /// of the account running the tests.
        /// </summary>
        [Fact]
        public void Sanitize_ExplicitUsername()
        {
            DiagnosticUserSanitizer sanitizer =
                new DiagnosticUserSanitizer("Jan.Smith");

            string input = "Model opened by Jan.Smith.";

            Assert.Equal(
                "Model opened by <user>.",
                sanitizer.Sanitize(input));
        }

        /// <summary>
        /// Username matching must be case-insensitive and independent
        /// of the current culture.
        /// </summary>
        [Theory]
        [InlineData("Jan.Smith")]
        [InlineData("JAN.SMITH")]
        [InlineData("jan.smith")]
        [InlineData("jAn.SmItH")]
        public void Sanitize_UsernameIgnoringCase(string username)
        {
            DiagnosticUserSanitizer sanitizer =
                new DiagnosticUserSanitizer("Jan.Smith");

            Assert.Equal("<user>", sanitizer.Sanitize(username));
        }

        /// <summary>
        /// Empty or absent usernames must not introduce unintended
        /// replacement rules.
        /// </summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public void Sanitize_NoUsername(string username)
        {
            DiagnosticUserSanitizer sanitizer =
                new DiagnosticUserSanitizer(username);

            string input = "Model initialized successfully.";

            Assert.Same(input, sanitizer.Sanitize(input));
        }

        // ------------------------------------------------------------
        // Replacement mechanics
        // ------------------------------------------------------------

        /// <summary>
        /// Every occurrence of a known identifier must be removed,
        /// not merely its first occurrence.
        /// </summary>
        [Fact]
        public void Sanitize_MultipleOccurrences()
        {
            DiagnosticUserSanitizer sanitizer =
                new DiagnosticUserSanitizer("Jan.Smith");

            string input = "Jan.Smith opened a model for JAN.SMITH.";

            Assert.Equal(
                "<user> opened a model for <user>.",
                sanitizer.Sanitize(input));
        }

        /// <summary>
        /// Adjacent identifiers must be processed without skipping
        /// occurrences or losing characters.
        /// </summary>
        [Fact]
        public void Sanitize_AdjacentOccurrences()
        {
            DiagnosticUserSanitizer sanitizer =
                new DiagnosticUserSanitizer("Jan.Smith");

            Assert.Equal(
                "<user><user>",
                sanitizer.Sanitize("Jan.SmithJan.Smith"));
        }

        /// <summary>
        /// Replacement must preserve text before and after a match,
        /// including matches at the beginning or end of the input.
        /// </summary>
        [Theory]
        [InlineData("Jan.Smith", "<user>")]
        [InlineData("Jan.Smith abc", "<user> abc")]
        [InlineData("abc Jan.Smith", "abc <user>")]
        [InlineData("abc Jan.Smith def", "abc <user> def")]
        public void Sanitize_PreservesSurroundingText(
            string input, string expected)
        {
            DiagnosticUserSanitizer sanitizer =
                new DiagnosticUserSanitizer("Jan.Smith");

            Assert.Equal(expected, sanitizer.Sanitize(input));
        }

        /// <summary>
        /// Replacement text must not be processed again by the same
        /// replacement operation.
        /// </summary>
        [Fact]
        public void Sanitize_DoesNotReprocessOwnReplacement()
        {
            DiagnosticUserSanitizer sanitizer =
                new DiagnosticUserSanitizer("user");

            Assert.Equal("<user>", sanitizer.Sanitize("user"));
        }

        /// <summary>
        /// Placeholders inserted by path sanitization must not be
        /// corrupted by subsequent username sanitization.
        /// </summary>
        [Fact]
        public void Sanitize_DoesNotCorruptPathPlaceholders()
        {
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            if (string.IsNullOrEmpty(profile))
                return;

            DiagnosticUserSanitizer sanitizer = new DiagnosticUserSanitizer("user");

            Assert.Equal("<userprofile>", sanitizer.Sanitize(profile));
        }

        // ------------------------------------------------------------
        // Input handling and performance
        // ------------------------------------------------------------

        /// <summary>
        /// Missing diagnostic text must remain missing.
        /// </summary>
        [Fact]
        public void Sanitize_NullInput()
        {
            DiagnosticUserSanitizer sanitizer =
                new DiagnosticUserSanitizer("Jan.Smith");

            Assert.Null(sanitizer.Sanitize(null));
        }

        /// <summary>
        /// Empty diagnostic text requires no processing.
        /// </summary>
        [Fact]
        public void Sanitize_EmptyInput()
        {
            DiagnosticUserSanitizer sanitizer =
                new DiagnosticUserSanitizer("Jan.Smith");

            Assert.Equal(string.Empty, sanitizer.Sanitize(string.Empty));
        }

        /// <summary>
        /// Most diagnostic messages contain no personal information.
        /// Returning the original string avoids unnecessary allocations
        /// in this common execution path.
        /// </summary>
        [Fact]
        public void Sanitize_NoMatch_ReturnsOriginalInstance()
        {
            DiagnosticUserSanitizer sanitizer =
                new DiagnosticUserSanitizer("Jan.Smith");

            string input = "Ecospace simulation completed successfully.";

            Assert.Same(input, sanitizer.Sanitize(input));
        }

        // ------------------------------------------------------------
        // Scope and deliberate limitations
        // ------------------------------------------------------------

        /// <summary>
        /// The sanitizer must not attempt to infer arbitrary usernames
        /// from presumed directory conventions.
        ///
        /// Such conventions cannot reliably establish whether a path
        /// contains personal information. Only known identifiers and
        /// environment-specific paths are within its intended scope.
        /// </summary>
        [Fact]
        public void Sanitize_UnknownProfilePath_RemainsUnchanged()
        {
            DiagnosticUserSanitizer sanitizer =
                new DiagnosticUserSanitizer("Jan.Smith");

            string input =
                "unknown-server:/fictional/home/OtherPerson/model";

            Assert.Same(input, sanitizer.Sanitize(input));
        }

        // ------------------------------------------------------------
        // Thread safety
        // ------------------------------------------------------------

        /// <summary>
        /// A single sanitizer instance is shared by the diagnostic
        /// infrastructure and may receive simultaneous calls from
        /// multiple application threads.
        ///
        /// Sanitization must not modify shared replacement rules or
        /// maintain mutable state between calls.
        /// </summary>
        [Fact]
        public void Sanitize_SharedInstance_CanBeUsedConcurrently()
        {
            DiagnosticUserSanitizer sanitizer =
                new DiagnosticUserSanitizer("Jan.Smith");

            string[] outputs = new string[100];

            string input = "Model opened by Jan.Smith.";
            string expected = "Model opened by <user>.";

            Parallel.For(0, outputs.Length,
                i => outputs[i] = sanitizer.Sanitize(input));

            foreach (string result in outputs)
            {
                Assert.Equal(expected, result);
            }
        }

        // ------------------------------------------------------------
        // Test helpers
        // ------------------------------------------------------------

        /// <summary>
        /// Tests a special folder using its actual environment-specific
        /// filesystem location.
        /// </summary>
        private static void AssertFolderReplacement(
            Environment.SpecialFolder folder, string placeholder)
        {
            AssertPathReplacement(
                Environment.GetFolderPath(folder), placeholder);
        }

        /// <summary>
        /// Verifies that a known directory is replaced while preserving
        /// the relative path of a file within that directory.
        ///
        /// Some special folders may not exist on all operating systems
        /// or in headless execution environments.
        /// </summary>
        private static void AssertPathReplacement(
            string path, string placeholder)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;

            DiagnosticUserSanitizer sanitizer =
                new DiagnosticUserSanitizer(string.Empty);

            string input = Path.Combine(path, "model.ewemdb");
            string expected = placeholder + Path.DirectorySeparatorChar + "model.ewemdb";

            Assert.Equal(expected, sanitizer.Sanitize(input));
        }
    }
}
