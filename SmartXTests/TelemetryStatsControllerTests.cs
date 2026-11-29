using Microsoft.AspNetCore.Mvc;
using SmartX.API.Controllers;
using SmartX.API.Data;
using SmartX.API.Models;
using SmartX.API.Services;

namespace SmartX.Tests;

public class TelemetryStatsControllerTests
{
    [Fact]
    public void GetStatistics_ShouldReturnOkWithStatistics()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var telemetryService = new TelemetryService(dataStore);

        telemetryService.AddFloatTelemetry(new TelemetryPacket<float>
        {
            DeviceIdentifier = "SENSOR-001",
            SensorName = "Soil Moisture Sensor",
            Unit = "%",
            Value = 40.0f,
            Timestamp = DateTime.UtcNow
        });

        var controller = new TelemetryStatsController(telemetryService);

        // Act
        var result = controller.GetStatistics();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var statistics = Assert.IsType<TelemetryStatistics>(okResult.Value);

        Assert.Equal(1, statistics.TelemetryGenerated);
        Assert.Equal(1, statistics.TelemetryTransmitted);
        Assert.Equal(1, statistics.TelemetryReceived);
        Assert.Equal(1, statistics.TotalRecordsStored);
    }

    [Fact]
    public void GetDeviceTelemetryCounts_ShouldReturnOkWithDeviceCounts()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var telemetryService = new TelemetryService(dataStore);

        telemetryService.AddFloatTelemetry(new TelemetryPacket<float>
        {
            DeviceIdentifier = "SENSOR-001",
            SensorName = "Soil Moisture Sensor",
            Unit = "%",
            Value = 40.0f,
            Timestamp = DateTime.UtcNow
        });

        telemetryService.AddIntegerTelemetry(new TelemetryPacket<int>
        {
            DeviceIdentifier = "SENSOR-001",
            SensorName = "Power Sensor",
            Unit = "W",
            Value = 2500,
            Timestamp = DateTime.UtcNow
        });

        var controller = new TelemetryStatsController(telemetryService);

        // Act
        var result = controller.GetDeviceTelemetryCounts();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var counts = Assert.IsType<Dictionary<string, int>>(okResult.Value);

        Assert.Equal(2, counts["SENSOR-001"]);
    }
}