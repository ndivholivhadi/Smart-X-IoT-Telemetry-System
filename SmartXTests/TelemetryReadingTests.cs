using SmartX.API.Models;

namespace SmartX.Tests;

public class TelemetryReadingTests
{
    [Fact]
    public void AdditionOperator_ShouldAggregateTelemetryValues()
    {
        // Arrange
        var first = new TelemetryReading
        {
            DeviceIdentifier = "SENSOR-001",
            Value = 20,
            Unit = "%",
            Timestamp = DateTime.UtcNow
        };

        var second = new TelemetryReading
        {
            DeviceIdentifier = "SENSOR-002",
            Value = 30,
            Unit = "%",
            Timestamp = DateTime.UtcNow
        };

        // Act
        var result = first + second;

        // Assert
        Assert.Equal(50, result.Value);
        Assert.Equal("%", result.Unit);
        Assert.Equal("SENSOR-001 + SENSOR-002", result.DeviceIdentifier);
    }

    [Fact]
    public void SubtractionOperator_ShouldCalculateTelemetryDifference()
    {
        // Arrange
        var first = new TelemetryReading
        {
            DeviceIdentifier = "SENSOR-001",
            Value = 50,
            Unit = "%",
            Timestamp = DateTime.UtcNow
        };

        var second = new TelemetryReading
        {
            DeviceIdentifier = "SENSOR-002",
            Value = 20,
            Unit = "%",
            Timestamp = DateTime.UtcNow
        };

        // Act
        var result = first - second;

        // Assert
        Assert.Equal(30, result.Value);
        Assert.Equal("%", result.Unit);
    }
}