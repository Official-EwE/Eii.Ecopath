// SPDX-License-Identifier: EUPL-1.2
// This file is part of Ecopath with Ecosim (EwE).
// Copyright © 1991– Ecopath International Initiative (EII)

using System.Collections.Concurrent;
using System.Reflection;
using EwEUtils.Utilities;
using FluentAssertions;

namespace EwEUtils.Tests.Utilities;

public sealed class cAssemblyUtilsConcurrencyTests
{
    private const int ThreadCount = 8;
    private const int NamesPerThread = 150;

    [Fact]
    public void GetVersion_ConcurrentFirstLookups_PopulatesCacheWithoutErrors()
    {
        // Arrange
        string prefix = $"Fake.{Guid.NewGuid():N}";
        var failures = new ConcurrentBag<string>();
        var versions = new ConcurrentDictionary<string, Version?>();

        // Act
        RunConcurrent(ThreadCount, t =>
        {
            for (int n = 0; n < NamesPerThread; n++)
            {
                string name = $"{prefix}.{n}";
                var an = new AssemblyName($"{name}, Version=1.{n}.0.0");
                versions[name + "#" + t] = cAssemblyUtils.GetVersion(an);
            }
        }, failures, "GetVersion");

        // Assert
        failures.Should().BeEmpty("the assembly state cache must tolerate concurrent first lookups");
        versions.Should().HaveCount(ThreadCount * NamesPerThread);
        versions.Should().OnlyContain(kv => kv.Value != null);
    }

    private static void RunConcurrent(int threadCount, Action<int> body, ConcurrentBag<string> failures, string label)
    {
        using var barrier = new Barrier(threadCount);
        Thread[] threads = Enumerable.Range(0, threadCount).Select(i => new Thread(() =>
        {
            try
            {
                barrier.SignalAndWait();
                body(i);
            }
            catch (Exception ex)
            {
                failures.Add($"{label}: {ex.GetType().Name}: {ex.Message}");
            }
        })
        { IsBackground = true }).ToArray();

        foreach (Thread thread in threads)
            thread.Start();
        foreach (Thread thread in threads)
        {
            if (!thread.Join(TimeSpan.FromSeconds(30)))
                failures.Add($"{label}: thread did not complete within 30s");
        }
    }
}
