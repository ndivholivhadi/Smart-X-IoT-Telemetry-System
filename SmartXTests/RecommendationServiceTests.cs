
using System;
using System.Linq;
using System.Text.Json;
using SmartX.API.Data;
using SmartX.API.Models;
using SmartX.API.Services;
using Xunit;

namespace SmartX.Tests
{
    public class RecommendationServiceTests
    {
        private static (RecommendationService Service, SmartXDataStore Store)
            CreateService()
        {
            var store = new SmartXDataStore();
            var commandService = new CommandService(store);
            var recommendationService =
                new RecommendationService(store, commandService);

            return (recommendationService, store);
        }

        private static JsonDocument GetRecommendationsJson(
            RecommendationService service)
        {
            var json = JsonSerializer.Serialize(
                service.GetRecommendations());

            return JsonDocument.Parse(json);
        }

        [Fact]
        public void GetRecommendations_ShouldSuggestAction_WhenPowerRisesByAtLeast15Percent()
        {
            var (service, store) = CreateService();
            var start = DateTime.UtcNow.AddMinutes(-10);

            // Increase from 1000 W to 1200 W: a 20% increase.
            for (int i = 0; i < 5; i++)
            {
                store.StoreIntegerTelemetry(
                    new TelemetryPacket<int>
                    {
                        DeviceIdentifier = "POWER-001",
                        SensorName = "Power Meter",
                        Unit = "W",
                        Timestamp = start.AddMinutes(i),
                        Value = 1000 + (i * 50)
                    });
            }

            using var document = GetRecommendationsJson(service);

            var actions = document.RootElement
                .GetProperty("SuggestedActions")
                .EnumerateArray();

            Assert.Contains(actions, action =>
                action.GetProperty("DeviceIdentifier").GetString()
                    == "POWER-001"
                && action.GetProperty("SuggestedAction").GetString()
                    == "Investigate rising power consumption");
        }

        [Fact]
        public void GetRecommendations_ShouldNotSuggestRisingPower_WhenIncreaseIsBelow15Percent()
        {
            var (service, store) = CreateService();
            var start = DateTime.UtcNow.AddMinutes(-10);

            // Increase from 1000 W to 1100 W: a 10% increase.
            for (int i = 0; i < 5; i++)
            {
                store.StoreIntegerTelemetry(
                    new TelemetryPacket<int>
                    {
                        DeviceIdentifier = "POWER-002",
                        SensorName = "Power Meter",
                        Unit = "W",
                        Timestamp = start.AddMinutes(i),
                        Value = 1000 + (i * 25)
                    });
            }

            using var document = GetRecommendationsJson(service);

            var actions = document.RootElement
                .GetProperty("SuggestedActions")
                .EnumerateArray();

            Assert.DoesNotContain(actions, action =>
                action.GetProperty("DeviceIdentifier").GetString()
                    == "POWER-002"
                && action.GetProperty("SuggestedAction").GetString()
                    == "Investigate rising power consumption");
        }

        [Fact]
        public void GetRecommendations_ShouldNotSuggestRisingPower_WhenFewerThanThreeReadingsExist()
        {
            var (service, store) = CreateService();
            var start = DateTime.UtcNow.AddMinutes(-2);

            store.StoreIntegerTelemetry(
                new TelemetryPacket<int>
                {
                    DeviceIdentifier = "POWER-003",
                    SensorName = "Power Meter",
                    Unit = "W",
                    Timestamp = start,
                    Value = 1000
                });

            store.StoreIntegerTelemetry(
                new TelemetryPacket<int>
                {
                    DeviceIdentifier = "POWER-003",
                    SensorName = "Power Meter",
                    Unit = "W",
                    Timestamp = start.AddMinutes(1),
                    Value = 1500
                });

            using var document = GetRecommendationsJson(service);

            var actions = document.RootElement
                .GetProperty("SuggestedActions")
                .EnumerateArray();

            Assert.DoesNotContain(actions, action =>
                action.GetProperty("DeviceIdentifier").GetString()
                    == "POWER-003"
                && action.GetProperty("SuggestedAction").GetString()
                    == "Investigate rising power consumption");
        }

        [Fact]
        public void GetRecommendations_ShouldReportRepeatedTelemetrySearches()
        {
            var (service, store) = CreateService();
            var start = DateTime.UtcNow.AddMinutes(-5);

            for (int i = 0; i < 3; i++)
            {
                store.RecordTelemetrySearch(
                    new TelemetrySearchRecord
                    {
                        DeviceIdentifier = "POWER-004",
                        TelemetryCategory = "Power",
                        SearchedAt = start.AddMinutes(i)
                    });
            }

            using var document = GetRecommendationsJson(service);

            var root = document.RootElement;
            var actions = root.GetProperty("SuggestedActions")
                .EnumerateArray();

            Assert.Contains(actions, action =>
                action.GetProperty("DeviceIdentifier").GetString()
                    == "POWER-004"
                && action.GetProperty("SuggestedAction").GetString()
                    == "Review recurring telemetry investigations");

            var insights = root.GetProperty("AutomatedInsights")
                .EnumerateArray()
                .Select(insight => insight.GetString() ?? string.Empty);

            Assert.Contains(insights, insight =>
                insight.Contains(
                    "POWER-004 has been searched 3 times",
                    StringComparison.Ordinal));
        }
    }
}
