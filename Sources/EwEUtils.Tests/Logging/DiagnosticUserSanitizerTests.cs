// SPDX-License-Identifier: EUPL-1.2
// This file is part of Ecopath with Ecosim (EwE).
// Copyright © 1991– Ecopath International Initiative (EII)

using EwEUtils.Logging;
namespace EwEUtils.Tests.Logging;

public sealed class DiagnosticUserSanitizerTests
{
    [Theory]
    [InlineData(@"C:\Users\Jane Doe\source\File.vb", @"C:\Users\<user>\source\File.vb")]
    [InlineData(@"c:\users\Builder\source\File.vb", @"c:\users\<user>\source\File.vb")]
    [InlineData(@"\\server\Users\Other\source\File.vb", @"\\server\Users\<user>\source\File.vb")]
    [InlineData(@"C:\\Users\\Other\\source\\File.vb", @"C:\\Users\\<user>\\source\\File.vb")]
    [InlineData("/home/Builder/source/File.vb", "/home/<user>/source/File.vb")]
    [InlineData("/Users/Builder/source/File.vb", "/Users/<user>/source/File.vb")]
    public void Sanitize_ProfilePaths_ReplaceTheProfileName(string input, string expected)
    {
        // Arrange
        var sanatizor = new DiagnosticUserSanitizer("CurrentUser");

        // Act
        string result = sanatizor.Sanitize(input);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Sanitize_CurrentUserInMessage_ReplacesEveryOccurrenceIgnoringCase()
    {
        // Arrange
        var sanatizor = new DiagnosticUserSanitizer("Jan.Smith");
        string input = "jan.smith: C:\\work\\JAN.SMITH\\model; scenario A";

        // Act
        string result = sanatizor.Sanitize(input);

        // Assert
        Assert.Equal("<user>: C:\\work\\<user>\\model; scenario A", result);
    }

    [Fact]
    public void Sanitize_UsernameMatchingPlaceholder_DoesNotSanitizeReplacementAgain()
    {
        // Arrange
        var sanatizor = new DiagnosticUserSanitizer("user");

        // Act
        string result = sanatizor.Sanitize(@"C:\Users\someone\file user");

        // Assert
        Assert.Equal(@"C:\Users\<user>\file <user>", result);
    }

    [Fact]
    public void Sanitize_EmptyUserName_StillProtectsProfilePaths()
    {
        // Arrange
        var sanatizor = new DiagnosticUserSanitizer("");

        // Act
        string result = sanatizor.Sanitize(@"C:\Users\Other\file");

        // Assert
        Assert.Equal(@"C:\Users\<user>\file", result);
    }

    [Fact]
    public void Sanitize_SharedInstance_CanBeUsedConcurrently()
    {
        // Arrange
        var sanatizor = new DiagnosticUserSanitizer("Jan");
        var outputs = new string[100];

        // Act
        Parallel.For(0, outputs.Length, i => outputs[i] = sanatizor.Sanitize(@"Jan C:\Users\Other\file"));

        // Assert
        Assert.All(outputs, result => Assert.Equal(@"<user> C:\Users\<user>\file", result));
    }
}
