using SmartX.API.Data;
using SmartX.API.Models;
using SmartX.API.Services;

namespace SmartX.Tests;

public class TelemetryBatchServiceTests
{
    [Fact]
    public void ProcessBatch_ShouldProcessAllValuesFromJaggedArray()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var telemetryService = new TelemetryService(dataStore);
        var batchService = new TelemetryBatchService(telemetryService);

        var batch = new TelemetryBatch
        {
            DeviceIdentifier = "SENSOR-001",
            RawTelemetry = new double[][]
            {
                new double[] { 20.5, 21.5, 22.5 },
                new double[] { 23.5, 24.5 },
                new double[] { 25.5, 26.5, 27.5, 28.5 }
            },
            BatchSize = 3
        };

        // Act
        var result = batchService.ProcessBatch(batch);

        // Assert
        Assert.Equal("SENSOR-001", result.DeviceIdentifier);
        Assert.Equal(3, result.NumberOfBatches);
        Assert.Equal(9, result.TotalRawValues);
        Assert.Equal(9, result.ValuesProcessed);

        Assert.Equal(
            new List<int> { 3, 2, 4 },
            result.BatchSizes);
    }

    [Fact]
    public void ProcessBatch_ShouldReturnEmptyResult_WhenRawTelemetryIsEmpty()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var telemetryService = new TelemetryService(dataStore);
        var batchService = new TelemetryBatchService(telemetryService);

        var batch = new TelemetryBatch
        {
            DeviceIdentifier = "SENSOR-002",
            RawTelemetry = Array.Empty<double[]>()
        };

        // Act
        var result = batchService.ProcessBatch(batch);

        // Assert
        Assert.Equal(0, result.NumberOfBatches);
        Assert.Equal(0, result.TotalRawValues);
        Assert.Equal(0, result.ValuesProcessed);
        Assert.Empty(result.BatchSizes);
    }

    [Fact]
    public void ProcessBatch_ShouldProcessDifferentBatchSizesCorrectly()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var telemetryService = new TelemetryService(dataStore);
        var batchService = new TelemetryBatchService(telemetryService);

        var batch = new TelemetryBatch
        {
            DeviceIdentifier = "SENSOR-003",
            RawTelemetry = new double[][]
            {
                new double[] { 10.0 },
                new double[] { 20.0, 21.0 },
                new double[] { 30.0, 31.0, 32.0 }
            }
        };

        // Act
        var result = batchService.ProcessBatch(batch);

        // Assert
        Assert.Equal(3, result.NumberOfBatches);
        Assert.Equal(6, result.TotalRawValues);
        Assert.Equal(6, result.ValuesProcessed);

        Assert.Equal(
            new List<int> { 1, 2, 3 },
            result.BatchSizes);
    }
}