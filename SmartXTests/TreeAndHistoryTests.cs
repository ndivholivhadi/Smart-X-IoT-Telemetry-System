using SmartX.API.Data;
using SmartX.API.Models;
using SmartX.API.Structures;

namespace SmartX.Tests
{
    public class TreeAndHistoryTests
    {
        private static TelemetryPacket<float> Packet(string device, DateTime time, float value)
            => new() { DeviceIdentifier = device, SensorName = "Soil", Unit = "%", Timestamp = time, Value = value };

        [Fact]
        public void AvlTree_InOrder_ShouldReturnKeysSortedWhateverTheInsertOrder()
        {
            var tree = new AvlTree<int, int>();
            var random = new Random(42);

            foreach (var n in Enumerable.Range(0, 500).OrderBy(_ => random.Next()))
                tree.Insert(n, n);

            Assert.Equal(Enumerable.Range(0, 500), tree.InOrder());
            Assert.Equal(500, tree.Count);
        }

        [Fact]
        public void AvlTree_ShouldStayBalanced_EvenWhenInsertedInSortedOrder()
        {
            // A plain BST would become a 10,000-deep linked list here.
            var tree = new AvlTree<int, int>();

            for (int i = 0; i < 10_000; i++)
                tree.Insert(i, i);

            // An AVL tree's height is at most about 1.44 * log2(n).
            Assert.InRange(tree.Height, 14, 20);
        }

        [Fact]
        public void AvlTree_Range_ShouldReturnOnlyKeysInsideTheInclusiveRange()
        {
            var tree = new AvlTree<int, int>();

            for (int i = 0; i < 100; i++)
                tree.Insert(i * 2, i * 2);          // 0, 2, 4 ... 198

            var result = tree.Range(10, 20);

            Assert.Equal(new[] { 10, 12, 14, 16, 18, 20 }, result);
            Assert.Empty(tree.Range(500, 600));
            Assert.Empty(tree.Range(21, 21));
        }

        [Fact]
        public void AvlTree_Remove_ShouldDeleteKeyAndKeepBalance()
        {
            var tree = new AvlTree<int, int>();

            for (int i = 0; i < 1000; i++)
                tree.Insert(i, i);

            for (int i = 0; i < 1000; i += 2)
                Assert.True(tree.Remove(i));

            Assert.False(tree.Remove(0));
            Assert.Equal(500, tree.Count);
            Assert.Equal(Enumerable.Range(0, 1000).Where(n => n % 2 == 1), tree.InOrder());
            Assert.InRange(tree.Height, 9, 14);
        }

        [Fact]
        public void AvlTree_TryRemoveMin_ShouldRemoveTheOldestEntry()
        {
            var tree = new AvlTree<int, string>();
            tree.Insert(5, "five");
            tree.Insert(1, "one");
            tree.Insert(9, "nine");

            Assert.True(tree.TryRemoveMin(out var value));
            Assert.Equal("one", value);
            Assert.Equal(2, tree.Count);
        }

        [Fact]
        public void HistoryIndex_ShouldKeepOnlyTheNewestReadings_WhenOverTheCap()
        {
            var index = new DeviceHistoryIndex<float>(maxPerDevice: 100);
            var start = new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc);

            for (int i = 0; i < 250; i++)
                index.Add(Packet("D1", start.AddSeconds(i), i));

            var kept = index.ForDevice("D1");

            Assert.Equal(100, kept.Count);
            Assert.Equal(150f, kept.First().Value);     // the oldest 150 were evicted
            Assert.Equal(249f, kept.Last().Value);
        }

        [Fact]
        public void HistoryIndex_ShouldKeepDevicesSeparate_SoOneBusyDeviceCannotEvictAnother()
        {
            var index = new DeviceHistoryIndex<float>(maxPerDevice: 10);
            var start = DateTime.UtcNow;

            index.Add(Packet("QUIET", start, 1));

            for (int i = 0; i < 100; i++)
                index.Add(Packet("BUSY", start.AddSeconds(i), i));

            Assert.Equal(1, index.CountFor("QUIET"));
            Assert.Equal(10, index.CountFor("BUSY"));
            Assert.Equal(2, index.DeviceCount);
        }

        [Fact]
        public void HistoryIndex_Range_ShouldFilterByDeviceAndTime()
        {
            var index = new DeviceHistoryIndex<float>(1000);
            var start = new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);

            for (int i = 0; i < 240; i++)            // one reading a minute for 4 hours
            {
                index.Add(Packet("NODE-A", start.AddMinutes(i), i));
                index.Add(Packet("NODE-B", start.AddMinutes(i), -i));
            }

            // 14:00 to 16:00 for Node A. Readings run 12:00-15:59, so 14:00-15:59 = 120 readings.
            var window = index.Range("NODE-A",
                new DateTime(2026, 11, 1, 14, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 11, 1, 16, 0, 0, DateTimeKind.Utc));

            Assert.Equal(120, window.Count);
            Assert.All(window, p => Assert.Equal("NODE-A", p.DeviceIdentifier));
            Assert.Equal(120f, window.First().Value);
            Assert.Equal(239f, window.Last().Value);
        }

        [Fact]
        public void HistoryIndex_ShouldKeepReadingsThatShareATimestamp()
        {
            var index = new DeviceHistoryIndex<float>(100);
            var time = DateTime.UtcNow;

            index.Add(Packet("D", time, 1));
            index.Add(Packet("D", time, 2));
            index.Add(Packet("D", time, 3));

            Assert.Equal(new float[] { 1, 2, 3 }, index.ForDevice("D").Select(p => p.Value).ToArray());
            Assert.Equal(3, index.Range("D", time, time).Count);
        }

        [Fact]
        public void DataStore_ShouldBoundHistory_AndAnswerRangeQueries()
        {
            var store = new SmartXDataStore();
            var start = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

            for (int i = 0; i < SmartXDataStore.MaxHistoryPerDevice + 200; i++)
                store.StoreFloatTelemetry(Packet("D", start.AddSeconds(i), i));

            Assert.Equal(SmartXDataStore.MaxHistoryPerDevice, store.GetFloatTelemetryHistorySnapshot("D").Count);

            var range = store.GetFloatTelemetryRange("D", start.AddSeconds(500), start.AddSeconds(509));
            Assert.Equal(10, range.Count);
        }

        [Fact]
        public void DataStore_ShouldFindSensorsByIdentifierOrMac_AndGenerateStableMacs()
        {
            var store = new SmartXDataStore();
            var sensor = new Sensor { DeviceIdentifier = "ESP32-777", Zone = "Z", DeploymentLocation = "L" };

            store.Sensors.Add(sensor);
            store.IndexSensor(sensor);

            Assert.True(SmartXDataStore.IsValidMac(sensor.MacAddress));
            Assert.Equal(SmartXDataStore.GenerateMacAddress("ESP32-777"), sensor.MacAddress);   // stable
            Assert.Same(sensor, store.FindSensor("esp32-777"));
            Assert.Same(sensor, store.FindSensor(sensor.MacAddress.ToLowerInvariant()));
            Assert.Same(sensor, store.FindSensor(sensor.MacAddress.Replace(':', '-')));
            Assert.Null(store.FindSensor("nope"));
        }
    }
}
