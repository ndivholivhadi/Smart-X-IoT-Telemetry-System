using Microsoft.AspNetCore.Mvc;
using SmartX.API.Controllers;
using SmartX.API.Data;
using SmartX.API.Models;
using SmartX.API.Services;

namespace SmartX.Tests;

public class TelemetryControllerTests
{
    [Fact]
    public void AddSoilMoisture_ShouldReturnOkWithPacket()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var telemetryService = new TelemetryService(dataStore);
        var controller = new TelemetryController(telemetryService);

        var packet = new TelemetryPacket<float>
        {
            DeviceIdentifier = "SENSOR-001",
            SensorName = "Soil Moisture Sensor",
            Unit = "%",
            Value = 45.5f,
            Timestamp = DateTime.UtcNow
        };

        // Act
        var result = controller.AddSoilMoisture(packet);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Same(packet, okResult.Value);

        Assert.Single(dataStore.FloatTelemetry);
    }

    [Fact]
    public void AddPower_ShouldReturnOkWithPacket()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var telemetryService = new TelemetryService(dataStore);
        var controller = new TelemetryController(telemetryService);

        var packet = new TelemetryPacket<int>
        {
            DeviceIdentifier = "SENSOR-002",
            SensorName = "Power Sensor",
            Unit = "W",
            Value = 3500,
            Timestamp = DateTime.UtcNow
        };

        // Act
        var result = controller.AddPower(packet);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);

        Assert.Same(packet, okResult.Value);
        Assert.Single(dataStore.IntegerTelemetry);
    }

    [Fact]
    public void AddValveState_ShouldReturnOkWithPacket()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var telemetryService = new TelemetryService(dataStore);
        var controller = new TelemetryController(telemetryService);

        var packet = new TelemetryPacket<bool>
        {
            DeviceIdentifier = "SENSOR-003",
            SensorName = "Valve Sensor",
            Unit = "State",
            Value = true,
            Timestamp = DateTime.UtcNow
        };

        // Act
        var result = controller.AddValveState(packet);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);

        Assert.Same(packet, okResult.Value);
        Assert.Single(dataStore.BooleanTelemetry);
    }

    [Fact]
    public void GetSoilMoisture_ShouldReturnOkWithTelemetry()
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

        var controller = new TelemetryController(telemetryService);

        // Act
        var result = controller.GetSoilMoisture();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var telemetry = Assert.IsAssignableFrom<IEnumerable<TelemetryPacket<float>>>(
            okResult.Value);

        Assert.Single(telemetry);
    }

    [Fact]
    public void GetPower_ShouldReturnOkWithTelemetry()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var telemetryService = new TelemetryService(dataStore);

        telemetryService.AddIntegerTelemetry(new TelemetryPacket<int>
        {
            DeviceIdentifier = "SENSOR-002",
            SensorName = "Power Sensor",
            Unit = "W",
            Value = 2500,
            Timestamp = DateTime.UtcNow
        });

        var controller = new TelemetryController(telemetryService);

        // Act
        var result = controller.GetPower();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var telemetry = Assert.IsAssignableFrom<IEnumerable<TelemetryPacket<int>>>(
            okResult.Value);

        Assert.Single(telemetry);
    }

    [Fact]
    public void GetValveState_ShouldReturnOkWithTelemetry()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var telemetryService = new TelemetryService(dataStore);

        telemetryService.AddBooleanTelemetry(new TelemetryPacket<bool>
        {
            DeviceIdentifier = "SENSOR-003",
            SensorName = "Valve Sensor",
            Unit = "State",
            Value = true,
            Timestamp = DateTime.UtcNow
        });

        var controller = new TelemetryController(telemetryService);

        // Act
        var result = controller.GetValveState();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var telemetry = Assert.IsAssignableFrom<IEnumerable<TelemetryPacket<bool>>>(
            okResult.Value);

        Assert.Single(telemetry);
    }

    [Fact]
    public void GetSoilMoistureHistory_ShouldFilterByDeviceIdentifier()
    {
        // Arrange
        var dataStore = new SmartXDataStore();
        var telemetryService = new TelemetryService(dataStore);

        telemetryService.AddFloatTelemetry(new TelemetryPacket<float>
        {
            DeviceIdentifier = "SENSOR-001",
            SensorName = "Soil Moisture Sensor",
            Unit = "%",
            Value = 30.0f,
            Timestamp = DateTime.UtcNow.AddMinutes(-2)
        });

        telemetryService.AddFloatTelemetry(new TelemetryPacket<float>
        {
            DeviceIdentifier = "SENSOR-002",
            SensorName = "Soil Moisture Sensor",
            Unit = "%",
            Value = 50.0f,
            Timestamp = DateTime.UtcNow.AddMinutes(-1)
        });

        var controller = new TelemetryController(telemetryService);

        // Act
        var result = controller.GetSoilMoistureHistory("SENSOR-001");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var history = Assert.IsAssignableFrom<IEnumerable<TelemetryPacket<float>>>(
            okResult.Value);

        var records = history.ToList();

        Assert.Single(records);
        Assert.Equal("SENSOR-001", records[0].DeviceIdentifier);
    }
}