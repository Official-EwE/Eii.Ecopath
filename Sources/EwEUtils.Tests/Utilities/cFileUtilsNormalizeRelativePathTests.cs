// SPDX-License-Identifier: EUPL-1.2
// This file is part of Ecopath with Ecosim (EwE).

using EwEUtils.Utilities;
using FluentAssertions;

namespace EwEUtils.Tests.Utilities;

public sealed class cFileUtilsNormalizeRelativePathTests
{
    [Theory]
    [InlineData(@"folder\file.txt")]
    [InlineData(@"folder\nested\file.txt")]
    [InlineData(@"folder/mixed\file.txt")]
    public void NormalizeRelativePath_RelativePath_UsesCurrentPlatformSeparators(string path)
    {
        // Arrange
        string expected = OperatingSystem.IsWindows() ? path : path.Replace('\\', '/');

        // Act
        string result = cFileUtils.NormalizeRelativePath(path);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(@"C:\folder\file.txt")]
    [InlineData(@"z:folder\file.txt")]
    public void NormalizeRelativePath_WindowsDrivePrefix_PreservesPath(string path)
    {
        // Arrange
        // no setup required

        // Act
        string result = cFileUtils.NormalizeRelativePath(path);

        // Assert
        result.Should().Be(path);
    }

    [Fact]
    public void NormalizeRelativePath_LeadingBackslash_PreservesPath()
    {
        // Arrange
        const string path = @"\folder\file.txt";

        // Act
        string result = cFileUtils.NormalizeRelativePath(path);

        // Assert
        result.Should().Be(path);
    }

    [Fact]
    public void NormalizeRelativePath_CurrentPlatformRootedPath_PreservesPath()
    {
        // Arrange
        string path = Path.Combine(Path.GetTempPath(), @"nested\file.txt");

        // Act
        string result = cFileUtils.NormalizeRelativePath(path);

        // Assert
        result.Should().Be(path);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void NormalizeRelativePath_EmptyOrNullPath_PreservesInput(string? path)
    {
        // Arrange
        // no setup required

        // Act
        string? result = cFileUtils.NormalizeRelativePath(path!);

        // Assert
        result.Should().Be(path);
    }
}
