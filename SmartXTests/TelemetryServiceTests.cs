using SmartX.API.Data;
using SmartX.API.Models;
using SmartX.API.Services;

namespace SmartX.Tests;

public class TelemetryServiceTests
{
    [Fact]
    public void AddFloatTelemetry_ShouldStoreTelemetryAndUpdateStatistics()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var service = new TelemetryService(dataStore);

        var packet = new TelemetryPacket<float>
        {
            DeviceIdentifier = "SENSOR-FLOAT-001",
            SensorName = "Soil Moisture Sensor",
            Unit = "%",
            Value = 45.5f,
            Timestamp = DateTime.UtcNow
        };

        // Act
        service.AddFloatTelemetry(packet);

        var statistics = service.GetStatistics();

        // Assert
        Assert.Single(dataStore.FloatTelemetry);
        Assert.Equal(45.5f, dataStore.FloatTelemetry[0].Value);

        Assert.Equal(1, statistics.TelemetryGenerated);
        Assert.Equal(1, statistics.TelemetryTransmitted);
        Assert.Equal(1, statistics.TelemetryReceived);
        Assert.Equal(1, statistics.TotalRecordsStored);
        Assert.Equal(0, statistics.PendingTelemetry);
    }

    [Fact]
    public void AddIntegerTelemetry_ShouldStoreTelemetryAndUpdateStatistics()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var service = new TelemetryService(dataStore);

        var packet = new TelemetryPacket<int>
        {
            DeviceIdentifier = "SENSOR-POWER-001",
            SensorName = "Power Sensor",
            Unit = "W",
            Value = 3500,
            Timestamp = DateTime.UtcNow
        };

        // Act
        service.AddIntegerTelemetry(packet);

        var statistics = service.GetStatistics();

        // Assert
        Assert.Single(dataStore.IntegerTelemetry);
        Assert.Equal(3500, dataStore.IntegerTelemetry[0].Value);

        Assert.Equal(1, statistics.TelemetryGenerated);
        Assert.Equal(1, statistics.TelemetryTransmitted);
        Assert.Equal(1, statistics.TelemetryReceived);
        Assert.Equal(1, statistics.TotalRecordsStored);
        Assert.Equal(0, statistics.PendingTelemetry);
    }

    [Fact]
    public void AddBooleanTelemetry_ShouldStoreTelemetryAndUpdateStatistics()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var service = new TelemetryService(dataStore);

        var packet = new TelemetryPacket<bool>
        {
            DeviceIdentifier = "SENSOR-VALVE-001",
            SensorName = "Valve Sensor",
            Unit = "State",
            Value = true,
            Timestamp = DateTime.UtcNow
        };

        // Act
        service.AddBooleanTelemetry(packet);

        var statistics = service.GetStatistics();

        // Assert
        Assert.Single(dataStore.BooleanTelemetry);
        Assert.True(dataStore.BooleanTelemetry[0].Value);

        Assert.Equal(1, statistics.TelemetryGenerated);
        Assert.Equal(1, statistics.TelemetryTransmitted);
        Assert.Equal(1, statistics.TelemetryReceived);
        Assert.Equal(1, statistics.TotalRecordsStored);
        Assert.Equal(0, statistics.PendingTelemetry);
    }

    [Fact]
    public void AddTelemetry_ShouldUpdateDeviceTelemetryCounts()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var service = new TelemetryService(dataStore);

        var soilPacket = new TelemetryPacket<float>
        {
            DeviceIdentifier = "SENSOR-001",
            SensorName = "Soil Moisture Sensor",
            Unit = "%",
            Value = 40.0f,
            Timestamp = DateTime.UtcNow
        };

        var powerPacket = new TelemetryPacket<int>
        {
            DeviceIdentifier = "SENSOR-001",
            SensorName = "Power Sensor",
            Unit = "W",
            Value = 2500,
            Timestamp = DateTime.UtcNow
        };

        var valvePacket = new TelemetryPacket<bool>
        {
            DeviceIdentifier = "SENSOR-002",
            SensorName = "Valve Sensor",
            Unit = "State",
            Value = true,
            Timestamp = DateTime.UtcNow
        };

        // Act
        service.AddFloatTelemetry(soilPacket);
        service.AddIntegerTelemetry(powerPacket);
        service.AddBooleanTelemetry(valvePacket);

        var counts = service.GetDeviceTelemetryCounts();

        // Assert
        Assert.Equal(2, counts["SENSOR-001"]);
        Assert.Equal(1, counts["SENSOR-002"]);
    }

    [Fact]
    public void AddMultipleTelemetryTypes_ShouldUpdateOverallStatistics()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var service = new TelemetryService(dataStore);

        // Act
        service.AddFloatTelemetry(new TelemetryPacket<float>
        {
            DeviceIdentifier = "SENSOR-001",
            SensorName = "Soil Moisture Sensor",
            Unit = "%",
            Value = 35.0f,
            Timestamp = DateTime.UtcNow
        });

        service.AddIntegerTelemetry(new TelemetryPacket<int>
        {
            DeviceIdentifier = "SENSOR-002",
            SensorName = "Power Sensor",
            Unit = "W",
            Value = 3000,
            Timestamp = DateTime.UtcNow
        });

        service.AddBooleanTelemetry(new TelemetryPacket<bool>
        {
            DeviceIdentifier = "SENSOR-003",
            SensorName = "Valve Sensor",
            Unit = "State",
            Value = false,
            Timestamp = DateTime.UtcNow
        });

        var statistics = service.GetStatistics();

        // Assert
        Assert.Equal(3, statistics.TelemetryGenerated);
        Assert.Equal(3, statistics.TelemetryTransmitted);
        Assert.Equal(3, statistics.TelemetryReceived);
        Assert.Equal(3, statistics.TotalRecordsStored);
        Assert.Equal(0, statistics.PendingTelemetry);
    }

    [Fact]
    public void GetDeviceTelemetryCounts_ShouldReturnIndependentDictionary()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var service = new TelemetryService(dataStore);

        service.AddFloatTelemetry(new TelemetryPacket<float>
        {
            DeviceIdentifier = "SENSOR-001",
            SensorName = "Soil Moisture Sensor",
            Unit = "%",
            Value = 50.0f,
            Timestamp = DateTime.UtcNow
        });

        // Act
        var firstCounts = service.GetDeviceTelemetryCounts();
        firstCounts["SENSOR-001"] = 999;

        var secondCounts = service.GetDeviceTelemetryCounts();

        // Assert
        Assert.Equal(1, secondCounts["SENSOR-001"]);
    }
}