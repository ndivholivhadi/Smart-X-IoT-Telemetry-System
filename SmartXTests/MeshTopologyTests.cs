using SmartX.API.Data;
using SmartX.API.Models;
using SmartX.API.Services;
using SmartX.API.Structures;

namespace SmartX.Tests
{
    public class MeshTopologyTests
    {

        private static MeshGraph SmallGraph()
        {
            var g = new MeshGraph();

            foreach (var id in new[] { "GW", "A", "B", "C" })
                g.AddNode(new MeshNode { Id = id, Mac = id, IsGateway = id == "GW" });

            g.AddEdge("GW", "A", 5);
            g.AddEdge("A", "B", 5);
            g.AddEdge("GW", "C", 20);
            g.AddEdge("C", "B", 1);
            return g;
        }

        [Fact]
        public void Graph_ShouldRejectSelfLinksDuplicatesAndUnknownNodes()
        {
            var g = SmallGraph();

            Assert.False(g.AddEdge("A", "A", 1));
            Assert.False(g.AddEdge("A", "GW", 1));       // already linked (either direction)
            Assert.False(g.AddEdge("A", "NOPE", 1));
            Assert.Equal(4, g.Edges.Count());
        }

        [Fact]
        public void Bfs_ShouldFindTheFewestHops()
        {
            var bfs = SmallGraph().BreadthFirstSearch("GW", healthyOnly: true);

            Assert.Equal(0, bfs["GW"].Hops);
            Assert.Equal(1, bfs["A"].Hops);
            Assert.Equal(1, bfs["C"].Hops);
            Assert.Equal(2, bfs["B"].Hops);
            Assert.Equal(new[] { "B", "A", "GW" }, MeshGraph.PathFromBfs(bfs, "B")!.Take(3).Where(x => x != "C").ToArray());
        }

        [Fact]
        public void Bfs_ShouldNotPassThroughOfflineNodes()
        {
            var g = SmallGraph();
            g.GetNode("A")!.Status = SensorStatus.Offline;

            var bfs = g.BreadthFirstSearch("GW", healthyOnly: true);

            Assert.False(bfs.ContainsKey("A"));
            Assert.Equal(2, bfs["B"].Hops);          // still reachable, now through C
            Assert.Equal("C", bfs["B"].Parent);
        }

        [Fact]
        public void Bfs_ShouldReportDevicesCutOffFromTheGateway()
        {
            var g = SmallGraph();
            g.GetNode("A")!.Status = SensorStatus.Offline;
            g.GetNode("C")!.Status = SensorStatus.Offline;

            var bfs = g.BreadthFirstSearch("GW", healthyOnly: true);

            Assert.False(bfs.ContainsKey("B"));
            Assert.Single(bfs);                      // only the gateway
        }

        [Fact]
        public void Prim_ShouldPickTheCheapestLinksThatConnectEveryNode()
        {
            var tree = SmallGraph().Prim("GW", healthyOnly: true);

            // GW-A (5) + A-B (5) + B-C (1) = 11. The 20 link is not needed.
            Assert.Equal(3, tree.Edges.Count);
            Assert.Equal(11, tree.TotalCost);
            Assert.Equal(new[] { "B", "A", "GW" }, tree.PathToRoot("B")!.ToArray());
            Assert.Equal(new[] { "C", "B", "A", "GW" }, tree.PathToRoot("C")!.ToArray());
        }

        [Fact]
        public void Prim_ShouldHealAroundADownNode()
        {
            var g = SmallGraph();
            g.GetNode("A")!.Status = SensorStatus.Offline;

            var tree = g.Prim("GW", healthyOnly: true);

            Assert.False(tree.Contains("A"));
            Assert.Equal(new[] { "B", "C", "GW" }, tree.PathToRoot("B")!.ToArray());
            Assert.Equal(21, tree.TotalCost);
        }

        // ------------------------------------------------------------------

        private static (MeshTopologyService Service, SmartXDataStore Store) CreateNetwork()
        {
            var store = new SmartXDataStore();

            void Add(string id, string zone, SensorCategory cat = SensorCategory.Environmental)
            {
                var s = new Sensor { DeviceIdentifier = id, Zone = zone, DeploymentLocation = "Farm", Category = cat };
                store.Sensors.Add(s);
                store.IndexSensor(s);
            }

            Add("N-01", "Zone A"); Add("N-02", "Zone A"); Add("N-03", "Zone A");
            Add("N-04", "Zone B"); Add("N-05", "Zone B");
            Add("N-06", "Zone C");

            return (new MeshTopologyService(store), store);
        }

        [Fact]
        public void Topology_ShouldModelEverySensorAsAVertexPlusTheGateway()
        {
            var (service, _) = CreateNetwork();

            var snapshot = service.GetSnapshot();

            Assert.Equal(7, snapshot.Nodes.Count);
            Assert.Equal(6, snapshot.ReachableCount);
            Assert.Empty(snapshot.DownNodes);
            Assert.Empty(snapshot.StrandedNodes);
            Assert.Empty(snapshot.Reroutes);
        }

        [Fact]
        public void Topology_MstShouldHaveExactlyVMinusOneEdges_AndNeverCostMoreThanAllLinks()
        {
            var (service, _) = CreateNetwork();

            var snapshot = service.GetSnapshot();
            var mstEdges = snapshot.Edges.Where(e => e.InMst).ToList();

            Assert.Equal(snapshot.Nodes.Count - 1, mstEdges.Count);
            Assert.True(snapshot.Edges.Count > mstEdges.Count, "A mesh has more links than its spanning tree.");
            Assert.Equal(mstEdges.Sum(e => e.Cost), snapshot.MstTotalCost);
        }

        [Fact]
        public void Topology_LinkCostsShouldBeRepeatable()
        {
            Assert.Equal(MeshTopologyService.LinkCost("N-01", "N-02"), MeshTopologyService.LinkCost("N-02", "N-01"));
            Assert.InRange(MeshTopologyService.LinkCost("N-01", "N-02"), 5, 50);
        }

        [Fact]
        public void Topology_ShouldRerouteTrafficAroundADownNode()
        {
            var (service, store) = CreateNetwork();

            // N-04 is the first node in Zone B, so it is Zone B's link to the gateway.
            store.FindSensor("N-04")!.Status = SensorStatus.Offline;

            var snapshot = service.GetSnapshot();

            Assert.Contains("N-04", snapshot.DownNodes);

            var down = snapshot.Reroutes.Single(r => r.Node == "N-04");
            Assert.Equal("Down", down.State);

            // N-05 sat behind N-04 in the design. It must now have a different, working route.
            var rerouted = snapshot.Reroutes.FirstOrDefault(r => r.Node == "N-05");

            if (rerouted != null)
            {
                Assert.Equal("Rerouted", rerouted.State);
                Assert.NotNull(rerouted.NewPath);
                Assert.DoesNotContain("N-04", rerouted.NewPath!);
                Assert.Equal("GATEWAY-01", rerouted.NewPath!.Last());
            }

            Assert.True(snapshot.Nodes.Single(n => n.Id == "N-05").Reachable);
        }

        [Fact]
        public void Topology_ShouldReportAnIsolatedNode_WhenEveryRouteIsDown()
        {
            var store = new SmartXDataStore();

            foreach (var id in new[] { "SOLO-1", "SOLO-2" })
            {
                var s = new Sensor { DeviceIdentifier = id, Zone = "Only", DeploymentLocation = "L" };
                store.Sensors.Add(s);
                store.IndexSensor(s);
            }

            var service = new MeshTopologyService(store);

            // One zone of two sensors: only SOLO-1 can reach the gateway.
            store.FindSensor("SOLO-1")!.Status = SensorStatus.Offline;

            var snapshot = service.GetSnapshot();

            Assert.Contains("SOLO-2", snapshot.StrandedNodes);
            Assert.Equal("Isolated", snapshot.Reroutes.Single(r => r.Node == "SOLO-2").State);
        }

        [Fact]
        public void TraceRoute_ShouldAcceptAnIdentifierOrAMacAddress_AndGiveTheSameAnswer()
        {
            var (service, store) = CreateNetwork();
            var sensor = store.FindSensor("N-02")!;

            var byId = service.TraceRoute("N-02");
            var byMac = service.TraceRoute(sensor.MacAddress);

            Assert.True(byId.Found);
            Assert.True(byMac.Found);
            Assert.Equal(byId.PowerEfficientPath, byMac.PowerEfficientPath);
            Assert.Equal("N-02", byMac.NodeId);
            Assert.Equal("GATEWAY-01", byId.PowerEfficientPath.Last());
            Assert.Equal(byId.FewestHopsPath.Count - 1, byId.Hops);
            Assert.True(byId.PowerCost > 0);
        }

        [Fact]
        public void TraceRoute_ShouldSayWhenTheDeviceDoesNotExist()
        {
            var (service, _) = CreateNetwork();

            var trace = service.TraceRoute("not-a-device");

            Assert.False(trace.Found);
            Assert.Contains("not-a-device", trace.Message);
        }

        [Fact]
        public void TraceRoute_ShouldBeLoggedSoThePredictiveEngineCanLearnFromIt()
        {
            var (service, store) = CreateNetwork();

            service.TraceRoute("N-03");

            var record = Assert.Single(store.GetSearchHistorySnapshot());
            Assert.Equal("N-03", record.DeviceIdentifier);
            Assert.Equal("Route", record.TelemetryCategory);
        }

        [Fact]
        public void Connectivity_ShouldListConnectedDownAndUnreachableDevices()
        {
            var (service, store) = CreateNetwork();
            store.FindSensor("N-06")!.Status = SensorStatus.Offline;

            var report = service.GetConnectivity();

            Assert.Equal("GATEWAY-01", report.Root);
            Assert.Equal(5, report.Connected.Count);
            Assert.Contains("N-06", report.Down);
            Assert.True(report.Connected.All(c => c.Hops >= 1));
        }
    }
}
