using SmartX.API.Data;
using SmartX.API.Models;
using SmartX.API.Services;

namespace SmartX.Tests;

public class TelemetrySearchServiceTests
{
    [Fact]
    public void SearchSoilMoisture_ShouldReturnMatchingRecords()
    {
        // Arrange
        var dataStore = new SmartXDataStore();

        dataStore.FloatTelemetry.Add(new TelemetryPacket<float>
        {
            DeviceIdentifier = "SENSOR-001",
            SensorName = "Soil Moisture Sensor",
            Unit = "%",
            Value = 35.5f,
            Timestamp = DateTime.UtcNow
        });

        dataStore.FloatTelemetry.Add(new TelemetryPacket<float>
        {
            DeviceIdentifier = "SENSOR-002",
            SensorName = "Soil Moisture Sensor",
            Unit = "%",
            Value = 42.0f,
            Timestamp = DateTime.UtcNow
        });

        dataStore.FloatTelemetry.Add(new TelemetryPacket<float>
        {
            DeviceIdentifier = "SENSOR-001",
            SensorName = "Soil Moisture Sensor",
            Unit = "%",
            Value = 28.5f,
            Timestamp = DateTime.UtcNow
        });

        var service = new TelemetrySearchService(dataStore);

        // Act
        var result = service.SearchSoilMoisture("SENSOR-001");

        // Assert
        Assert.Equal("SENSOR-001", result.DeviceIdentifier);
        Assert.Equal(2, result.ResultsFound);
        Assert.Equal(2, result.Results.Count);
        Assert.Equal("LINQ filtering", result.SearchAlgorithm);
    }

    [Fact]
    public void SearchSoilMoisture_ShouldBeCaseInsensitive()
    {
        // Arrange
        var dataStore = new SmartXDataStore();

        dataStore.FloatTelemetry.Add(new TelemetryPacket<float>
        {
            DeviceIdentifier = "SENSOR-ABC",
            SensorName = "Soil Moisture Sensor",
            Unit = "%",
            Value = 45.0f,
            Timestamp = DateTime.UtcNow
        });

        var service = new TelemetrySearchService(dataStore);

        // Act
        var result = service.SearchSoilMoisture("sensor-abc");

        // Assert
        Assert.Equal(1, result.ResultsFound);
        Assert.Single(result.Results);
    }

    [Fact]
    public void SearchPower_ShouldReturnMatchingRecords()
    {
        // Arrange
        var dataStore = new SmartXDataStore();

        dataStore.IntegerTelemetry.Add(new TelemetryPacket<int>
        {
            DeviceIdentifier = "SENSOR-POWER-001",
            SensorName = "Power Sensor",
            Unit = "W",
            Value = 2500,
            Timestamp = DateTime.UtcNow
        });

        dataStore.IntegerTelemetry.Add(new TelemetryPacket<int>
        {
            DeviceIdentifier = "SENSOR-POWER-002",
            SensorName = "Power Sensor",
            Unit = "W",
            Value = 3500,
            Timestamp = DateTime.UtcNow
        });

        var service = new TelemetrySearchService(dataStore);

        // Act
        var result = service.SearchPower("SENSOR-POWER-001");

        // Assert
        Assert.Equal("SENSOR-POWER-001", result.DeviceIdentifier);
        Assert.Equal(1, result.ResultsFound);
        Assert.Equal(2500, result.Results[0].Value);
        Assert.Equal("LINQ filtering", result.SearchAlgorithm);
    }

    [Fact]
    public void SearchValve_ShouldReturnMatchingRecords()
    {
        // Arrange
        var dataStore = new SmartXDataStore();

        dataStore.BooleanTelemetry.Add(new TelemetryPacket<bool>
        {
            DeviceIdentifier = "SENSOR-VALVE-001",
            SensorName = "Valve Sensor",
            Unit = "State",
            Value = true,
            Timestamp = DateTime.UtcNow
        });

        dataStore.BooleanTelemetry.Add(new TelemetryPacket<bool>
        {
            DeviceIdentifier = "SENSOR-VALVE-002",
            SensorName = "Valve Sensor",
            Unit = "State",
            Value = false,
            Timestamp = DateTime.UtcNow
        });

        var service = new TelemetrySearchService(dataStore);

        // Act
        var result = service.SearchValve("SENSOR-VALVE-001");

        // Assert
        Assert.Equal("SENSOR-VALVE-001", result.DeviceIdentifier);
        Assert.Equal(1, result.ResultsFound);
        Assert.True(result.Results[0].Value);
        Assert.Equal("LINQ filtering", result.SearchAlgorithm);
    }

    [Fact]
    public void SearchSoilMoisture_ShouldReturnZeroResults_WhenDeviceDoesNotExist()
    {
        // Arrange
        var dataStore = new SmartXDataStore();

        dataStore.FloatTelemetry.Add(new TelemetryPacket<float>
        {
            DeviceIdentifier = "SENSOR-001",
            SensorName = "Soil Moisture Sensor",
            Unit = "%",
            Value = 40.0f,
            Timestamp = DateTime.UtcNow
        });

        var service = new TelemetrySearchService(dataStore);

        // Act
        var result = service.SearchSoilMoisture("SENSOR-999");

        // Assert
        Assert.Equal(0, result.ResultsFound);
        Assert.Empty(result.Results);
    }

    [Fact]
    public void SearchSoilMoisture_ShouldRecordSearchTime()
    {
        // Arrange
        var dataStore = new SmartXDataStore();

        dataStore.FloatTelemetry.Add(new TelemetryPacket<float>
        {
            DeviceIdentifier = "SENSOR-001",
            SensorName = "Soil Moisture Sensor",
            Unit = "%",
            Value = 30.0f,
            Timestamp = DateTime.UtcNow
        });

        var service = new TelemetrySearchService(dataStore);

        // Act
        var result = service.SearchSoilMoisture("SENSOR-001");

        // Assert
        Assert.True(result.SearchTimeMicroseconds >= 0);
    }
}