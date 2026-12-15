// SPDX-License-Identifier: EUPL-1.2
// This file is part of Ecopath with Ecosim (EwE).

using System;
using System.Collections.Generic;
using System.Reflection;
using EwECore;
using Microsoft.Extensions.Logging;
using ScientificInterface;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Xunit;

namespace Logging
{
    public sealed class RemoteLoggingTests
    {
        [Fact]
        public void RemoteForwarding_RespectsConsentAndForwardsOnlyErrorsAndUsageEvents()
        {
            // Arrange
            var received = new CollectingSink();
            using (var remote = new LoggerConfiguration().MinimumLevel.Information().WriteTo.Sink(received).CreateLogger())
            {
                var configuration = new LoggerConfiguration().MinimumLevel.Debug();
                bool consent = false;
                var framework = typeof(UsageLogging).Assembly.GetType("ScientificInterface.EwE6ApplicationFramework", true);
                var configure = framework.GetMethod("ConfigureRemoteForwarding", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.NotNull(configure);
                configure.Invoke(null, new object[] { configuration, remote, new LogEventSanitizer("PrivateUser"), new Func<bool>(() => consent) });
                using (var logger = configuration.CreateLogger())
                using (var factory = LoggerFactory.Create(builder => builder.AddSerilog(logger)))
                {
                    var usage = new UsageLogging(factory.CreateLogger("UsageTest"));

                    // Act
                    usage.FormActivated("PrivateUser form", eCoreExecutionState.Idle);
                    logger.Error("Error without consent");
                    consent = true;
                    usage.FormActivated("PrivateUser form", eCoreExecutionState.Idle);
                    logger.Information("Ordinary information");
                    logger.Information("False marker {UsageEvent}", false);
                    logger.Information("String marker {UsageEvent}", "true");
                    logger.Debug("Debug marker {UsageEvent}", true);
                    logger.Error("Failure for {User}", "PrivateUser");
                    consent = false;
                    usage.ApplicationEnd();

                    // Assert
                    Assert.Equal(2, received.Events.Count);
                    Assert.Equal(LogEventLevel.Information, received.Events[0].Level);
                    Assert.Equal(true, Assert.IsType<ScalarValue>(received.Events[0].Properties["UsageEvent"]).Value);
                    Assert.Equal("<user> form", Assert.IsType<ScalarValue>(received.Events[0].Properties["Identifier"]).Value);
                    Assert.Equal(LogEventLevel.Error, received.Events[1].Level);
                    Assert.Equal("<user>", Assert.IsType<ScalarValue>(received.Events[1].Properties["User"]).Value);
                }
            }
        }

        private sealed class CollectingSink : ILogEventSink
        {
            public List<LogEvent> Events { get; } = new List<LogEvent>();

            public void Emit(LogEvent logEvent) => Events.Add(logEvent);
        }
    }
}
