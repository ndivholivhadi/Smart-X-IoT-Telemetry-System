using Microsoft.Extensions.Configuration;
using SmartX.API.Data;
using SmartX.API.Models;
using SmartX.API.Services;
using System.Text.Json;

namespace SmartX.Tests
{
    public class QueueAndPredictionTests
    {
        private static TelemetryPacket<float> Soil(string device, float value)
            => new() { DeviceIdentifier = device, SensorName = "Soil", Unit = "%", Timestamp = DateTime.UtcNow, Value = value };

        // ---------- telemetry queue + consumer ----------

        [Fact]
        public void QueuedMode_ShouldHoldTelemetryInTheQueueUntilTheConsumerRuns()
        {
            var store = new SmartXDataStore();
            var service = new TelemetryService(store, new AnomalyDetectionService(store), processInline: false);

            service.AddFloatTelemetry(Soil("D", 50));
            service.AddFloatTelemetry(Soil("D", 51));

            Assert.Equal(2, service.GetStatistics().PendingTelemetry);
            Assert.Empty(service.GetFloatTelemetry());

            int processed = service.ProcessPendingTelemetry();

            Assert.Equal(2, processed);
            Assert.Equal(0, service.GetStatistics().PendingTelemetry);
            Assert.Equal(2, service.GetFloatTelemetry().Count());
        }

        [Fact]
        public void QueuedMode_ShouldProcessPacketsInArrivalOrder()
        {
            var store = new SmartXDataStore();
            var service = new TelemetryService(store, new AnomalyDetectionService(store), processInline: false);

            for (int i = 1; i <= 5; i++)
                service.AddFloatTelemetry(Soil("D", i * 10));

            service.ProcessPendingTelemetry();

            Assert.Equal(new float[] { 10, 20, 30, 40, 50 }, service.GetFloatTelemetry().Select(p => p.Value).ToArray());
        }

        [Fact]
        public void QueuedMode_ShouldProcessInBatches_SoAHugeBacklogDoesNotBlock()
        {
            var store = new SmartXDataStore();
            var service = new TelemetryService(store, new AnomalyDetectionService(store), processInline: false);

            for (int i = 0; i < 25; i++)
                service.AddFloatTelemetry(Soil("D", 50));

            Assert.Equal(10, service.ProcessPendingTelemetry(maxPerQueue: 10));
            Assert.Equal(15, service.GetStatistics().PendingTelemetry);
        }

        [Fact]
        public void QueuedMode_ShouldStillRaiseAlertsWhenTheConsumerProcessesACriticalReading()
        {
            var store = new SmartXDataStore();
            var anomaly = new AnomalyDetectionService(store);
            var service = new TelemetryService(store, anomaly, processInline: false);

            service.AddFloatTelemetry(Soil("D", 5));          // below the 20% critical threshold
            Assert.Empty(anomaly.GetAlerts());

            service.ProcessPendingTelemetry();

            Assert.Single(anomaly.GetAlerts());
        }

        [Fact]
        public async Task IngestionWorker_ShouldDrainTheQueueOnItsOwn()
        {
            var store = new SmartXDataStore();
            var service = new TelemetryService(store, new AnomalyDetectionService(store), processInline: false);
            var worker = new TelemetryIngestionWorker(service,
                Microsoft.Extensions.Logging.Abstractions.NullLogger<TelemetryIngestionWorker>.Instance);

            await worker.StartAsync(CancellationToken.None);

            for (int i = 0; i < 20; i++)
                service.AddFloatTelemetry(Soil("D", 50));

            for (int wait = 0; wait < 40 && service.GetStatistics().PendingTelemetry > 0; wait++)
                await Task.Delay(50);

            await worker.StopAsync(CancellationToken.None);

            Assert.Equal(0, service.GetStatistics().PendingTelemetry);
            Assert.Equal(20, service.GetFloatTelemetry().Count());
        }

        // ---------- command queue consumer ----------

        [Fact]
        public async Task CommandWorker_ShouldExecuteQueuedCommandsWithoutAnyoneClicking()
        {
            var store = new SmartXDataStore();
            var sensor = new Sensor { DeviceIdentifier = "PUMP-1", Zone = "Z", DeploymentLocation = "L" };
            store.Sensors.Add(sensor);
            store.IndexSensor(sensor);

            var commands = new CommandService(store);
            var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["CommandProcessing:IntervalSeconds"] = "1",
                    ["CommandProcessing:AutoProcess"] = "true"
                })
                .Build();

            var worker = new CommandProcessingWorker(commands, config,
                Microsoft.Extensions.Logging.Abstractions.NullLogger<CommandProcessingWorker>.Instance);

            commands.SubmitCommand("PUMP-1", CommandService.TogglePump);
            commands.SubmitCommand("PUMP-1", CommandService.ToggleRelay);

            await worker.StartAsync(CancellationToken.None);

            for (int wait = 0; wait < 60 && commands.GetPendingCommands().Any(); wait++)
                await Task.Delay(100);

            await worker.StopAsync(CancellationToken.None);

            Assert.Empty(commands.GetPendingCommands());
            Assert.True(commands.GetHistory().All(c => c.Status == "Executed"));
        }

        [Fact]
        public void CommandService_ShouldLeaveCommandsQueuedWhenAutoProcessIsOff()
        {
            var store = new SmartXDataStore();
            var sensor = new Sensor { DeviceIdentifier = "PUMP-1", Zone = "Z", DeploymentLocation = "L" };
            store.Sensors.Add(sensor);
            store.IndexSensor(sensor);

            var commands = new CommandService(store) { AutoProcess = false };
            commands.SubmitCommand("PUMP-1", CommandService.TogglePump);

            Assert.Single(commands.GetPendingCommands());
            Assert.False(commands.AutoProcess);
        }

        // ---------- sequence learning ----------

        private static TelemetrySearchRecord Search(string device, DateTime at, string category = "SoilMoisture")
            => new() { DeviceIdentifier = device, TelemetryCategory = category, SearchedAt = at };

        private static CommandRecord Command(string type, string device, DateTime at)
            => new() { DeviceIdentifier = device, CommandType = type, CreatedAt = at };

        [Fact]
        public void Sequences_ShouldPredictTheNextAction_WithNoAlertAtAll()
        {
            var t0 = new DateTime(2026, 11, 1, 9, 0, 0, DateTimeKind.Utc);
            var analyser = new ActionPatternAnalyser();

            // Twice in separate sessions: search PUMP-A, then toggle its pump.
            var searches = new[] { Search("PUMP-A", t0), Search("PUMP-A", t0.AddHours(1)), Search("PUMP-A", t0.AddHours(2)) };
            var commands = new[]
            {
                Command("TogglePump", "PUMP-A", t0.AddMinutes(1)),
                Command("TogglePump", "PUMP-A", t0.AddHours(1).AddMinutes(1))
            };

            var transitions = analyser.BuildSequenceTransitions(searches, commands);
            var recent = analyser.GetRecentActions(searches, commands);     // the third search
            var prediction = Assert.Single(analyser.PredictNext(transitions, recent));

            Assert.Equal("TogglePump", prediction.NextType);
            Assert.Equal("PUMP-A", prediction.NextDevice);
            Assert.Equal(2, prediction.Count);
            Assert.Equal(1.0, prediction.Probability);
        }

        [Fact]
        public void Sequences_ShouldNotPredictFromAPatternSeenOnlyOnce()
        {
            var t0 = DateTime.UtcNow.AddHours(-3);
            var analyser = new ActionPatternAnalyser();
            var searches = new[] { Search("A", t0), Search("A", t0.AddHours(1)) };
            var commands = new[] { Command("TogglePump", "A", t0.AddMinutes(1)) };

            var transitions = analyser.BuildSequenceTransitions(searches, commands);

            Assert.Empty(analyser.PredictNext(transitions, analyser.GetRecentActions(searches, commands)));
        }

        [Fact]
        public void Sequences_TwoActionContextShouldBeatOneActionHabit()
        {
            var t0 = new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc);
            var analyser = new ActionPatternAnalyser();
            var searches = new List<TelemetrySearchRecord>();
            var commands = new List<CommandRecord>();

            // After "search X then search A" the operator always toggles the PUMP;
            // after "search Y then search A" they always toggle the RELAY.
            for (int i = 0; i < 2; i++)
            {
                var x = t0.AddHours(i * 2);
                searches.Add(Search("X", x)); searches.Add(Search("A", x.AddMinutes(1)));
                commands.Add(Command("TogglePump", "P1", x.AddMinutes(2)));

                var y = t0.AddHours(i * 2 + 1);
                searches.Add(Search("Y", y)); searches.Add(Search("A", y.AddMinutes(1)));
                commands.Add(Command("ToggleRelay", "R1", y.AddMinutes(2)));
            }

            var transitions = analyser.BuildSequenceTransitions(searches, commands);

            // The one-action habit "after A" is a 50/50 split, so it is ambiguous...
            var afterA = analyser.PredictNext(transitions, new[] { "Searched|A" });
            Assert.Equal(2, afterA.Count);

            // ...but the two-action sequence is not.
            var afterXA = Assert.Single(analyser.PredictNext(transitions, new[] { "Searched|X", "Searched|A" }));
            Assert.Equal("TogglePump", afterXA.NextType);
        }

        [Fact]
        public void Sequences_ShouldNotLinkActionsSeparatedByALongPause()
        {
            var t0 = new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc);
            var analyser = new ActionPatternAnalyser();
            var searches = new[] { Search("A", t0), Search("A", t0.AddHours(5)) };
            var commands = new[] { Command("TogglePump", "A", t0.AddHours(3)), Command("TogglePump", "A", t0.AddHours(8)) };

            var transitions = analyser.BuildSequenceTransitions(searches, commands);

            Assert.Empty(transitions);       // every action is in its own session
        }

        [Fact]
        public void Recommendations_ShouldSuggestTheLearnedNextStep_WithoutAnyAlert()
        {
            var store = new SmartXDataStore();
            var commands = new CommandService(store);
            var service = new RecommendationService(store, commands);
            var t0 = DateTime.UtcNow.AddHours(-4);

            // Search ESP32-001, then trace ESP32-009's route. Done twice, then search ESP32-001 again.
            store.RecordTelemetrySearch(Search("ESP32-001", t0));
            store.RecordTelemetrySearch(Search("ESP32-009", t0.AddMinutes(1), "Route"));
            store.RecordTelemetrySearch(Search("ESP32-001", t0.AddHours(1)));
            store.RecordTelemetrySearch(Search("ESP32-009", t0.AddHours(1).AddMinutes(1), "Route"));
            store.RecordTelemetrySearch(Search("ESP32-001", t0.AddHours(2)));

            var json = JsonSerializer.Serialize(service.GetRecommendations());
            using var doc = JsonDocument.Parse(json);

            var actions = doc.RootElement.GetProperty("SuggestedActions").EnumerateArray()
                .Select(a => a.GetProperty("SuggestedAction").GetString())
                .ToList();

            Assert.Contains("Trace the mesh route for ESP32-009", actions);
        }
    }
}
