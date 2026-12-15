// SPDX-License-Identifier: EUPL-1.2
// This file is part of Ecopath with Ecosim (EwE).

using System.Reflection;
using EwECore.DataSources;
using EwECore.SpatialData;

namespace EwECore.Tests.SpatialTemporal;

public sealed class cSpatialOperationLogTests
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    [Fact]
    public void EndLayerLog_OverwritesExistingFileThenAppendsMessages()
    {
        // Arrange
        string directory = Path.Combine(Path.GetTempPath(), $"EwESpatialLog-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            using var core = new cCore { SaveWithFileHeader = false };
            using var dataSource = new cEIIXMLDataSource();
            string modelPath = Path.Combine(AppContext.BaseDirectory, "TestData", "Anchovy Bay Spatial.eiixml");
            Assert.Equal(eDatasourceAccessType.Opened, dataSource.Open(modelPath, core));
            typeof(cCore).GetField("m_DataSource", PrivateInstance)!.SetValue(core, dataSource);
            using var log = new cSpatialOperationLog(core) { LogFilePath = directory };
            string logPath = Path.Combine(directory, "Anchovy Bay Spatial_spatiallog.txt");
            File.WriteAllText(logPath, "old contents");
            var first = new cMessage("first layer", eMessageType.GISOperation, eCoreComponentType.External,
                eMessageImportance.Information) { Hyperlink = "output map" };
            SetMessage(log, first);
            log.LogOperation("loaded data", eStatusFlags.OK);

            // Act
            EndLayerLog(log);
            SetMessage(log, new cMessage("second layer", eMessageType.GISOperation, eCoreComponentType.External,
                eMessageImportance.Information));
            log.LogOperation("applied data", eStatusFlags.OK);
            EndLayerLog(log);

            // Assert
            string nl = Environment.NewLine;
            string expected = $"Message\tInformation\tfirst layer{nl}Status\tOK\tloaded data{nl}" +
                $"Output\t\toutput map{nl}{nl}Message\tInformation\tsecond layer{nl}" +
                $"Status\tOK\tapplied data{nl}{nl}";
            Assert.Equal(logPath, log.LogFileName);
            Assert.Equal(expected, File.ReadAllText(logPath));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void EndLayerLog_WhenWriteFails_CanRetryAsFirstWrite()
    {
        // Arrange
        string directory = Path.Combine(Path.GetTempPath(), $"EwESpatialLog-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            using var core = new cCore { SaveWithFileHeader = false };
            using var dataSource = new cEIIXMLDataSource();
            string modelPath = Path.Combine(AppContext.BaseDirectory, "TestData", "Anchovy Bay Spatial.eiixml");
            Assert.Equal(eDatasourceAccessType.Opened, dataSource.Open(modelPath, core));
            typeof(cCore).GetField("m_DataSource", PrivateInstance)!.SetValue(core, dataSource);
            using var log = new cSpatialOperationLog(core) { LogFilePath = directory };
            string logPath = Path.Combine(directory, "Anchovy Bay Spatial_spatiallog.txt");
            Directory.CreateDirectory(logPath);
            SetMessage(log, new cMessage("first attempt", eMessageType.GISOperation, eCoreComponentType.External,
                eMessageImportance.Information));

            // Act
            EndLayerLog(log);
            Directory.Delete(logPath);
            File.WriteAllText(logPath, "old contents");
            SetMessage(log, new cMessage("retry", eMessageType.GISOperation, eCoreComponentType.External,
                eMessageImportance.Information));
            EndLayerLog(log);

            // Assert
            Assert.Equal($"Message\tInformation\tretry{Environment.NewLine}{Environment.NewLine}",
                File.ReadAllText(logPath));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static void SetMessage(cSpatialOperationLog log, cMessage message) =>
        typeof(cSpatialOperationLog).GetField("m_msgCurrent", PrivateInstance)!.SetValue(log, message);

    private static void EndLayerLog(cSpatialOperationLog log) =>
        typeof(cSpatialOperationLog).GetMethod("EndLayerLog", PrivateInstance)!.Invoke(log, [false]);
}
