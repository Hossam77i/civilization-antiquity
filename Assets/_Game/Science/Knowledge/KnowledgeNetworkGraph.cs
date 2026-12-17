using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Topological graph of potential knowledge transmission channels across agents, institutions, workshops, and settlements.
    /// Strictly models structural transmission capacity and friction; does NOT execute automatic diffusion.
    /// Stage 2.1-C-G-D Knowledge Networks & Transmission Infrastructure.
    /// </summary>
    public sealed class KnowledgeNetworkGraph
    {
        private readonly List<KnowledgeNetworkNode> _nodes = new(64);
        private readonly Dictionary<uint, KnowledgeNetworkNode> _nodesById = new(64);
        private readonly Dictionary<(byte HolderType, uint HolderId), KnowledgeNetworkNode> _nodesByHolder = new(64);

        private readonly List<KnowledgeNetworkEdge> _edges = new(128);
        private readonly Dictionary<uint, KnowledgeNetworkEdge> _edgesById = new(128);
        private readonly Dictionary<uint, List<KnowledgeNetworkEdge>> _outgoingEdges = new(64);
        private readonly Dictionary<(uint SourceId, uint TargetId), List<KnowledgeNetworkEdge>> _edgesByPair = new(128);

        private uint _nextNodeId;
        private uint _nextEdgeId;

        public IReadOnlyList<KnowledgeNetworkNode> Nodes => _nodes;
        public IReadOnlyList<KnowledgeNetworkEdge> Edges => _edges;
        public uint NextNodeId => _nextNodeId;
        public uint NextEdgeId => _nextEdgeId;

        public KnowledgeNetworkGraph(uint initialNodeId = 1, uint initialEdgeId = 1)
        {
            _nextNodeId = initialNodeId;
            _nextEdgeId = initialEdgeId;
        }

        #region Node Management

        public void RegisterNode(KnowledgeNetworkNode node, SimulationChronicle chronicle = null)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));

            if (_nodesById.ContainsKey(node.NodeId))
            {
                _nodesById[node.NodeId] = node;
                int idx = _nodes.FindIndex(n => n.NodeId == node.NodeId);
                if (idx >= 0) _nodes[idx] = node;
                _nodesByHolder[((byte)node.Holder.HolderType, node.Holder.HolderId)] = node;
                return;
            }

            _nodes.Add(node);
            _nodesById[node.NodeId] = node;
            _nodesByHolder[((byte)node.Holder.HolderType, node.Holder.HolderId)] = node;

            if (node.NodeId >= _nextNodeId)
                _nextNodeId = node.NodeId + 1;

            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    node.NodeId,
                    InternationalEventType.KnowledgeNetworkNodeRegistered,
                    node.KingdomId > 0 ? node.KingdomId : 1,
                    0,
                    (ushort)(node.SettlementId > 0 ? node.SettlementId : 1),
                    new HistoricalDate(-1500, 1, 1),
                    1,
                    $"Knowledge network node #{node.NodeId} registered for {node.Holder.HolderType} #{node.Holder.HolderId}.");
            }
        }

        public KnowledgeNetworkNode CreateNode(
            KnowledgeHolderRef holder,
            NetworkNodeType nodeType,
            uint kingdomId = 0,
            uint settlementId = 0,
            ushort territoryId = 0,
            string name = "",
            SimulationChronicle chronicle = null)
        {
            uint nId = _nextNodeId++;
            var node = new KnowledgeNetworkNode(nId, holder, nodeType, name, kingdomId, settlementId, territoryId);
            RegisterNode(node, chronicle);
            return node;
        }

        public KnowledgeNetworkNode CreateNode(
            KnowledgeHolderRef holder,
            NetworkNodeType nodeType,
            string name,
            uint kingdomId = 0,
            uint settlementId = 0,
            ushort territoryId = 0,
            SimulationChronicle chronicle = null)
        {
            return CreateNode(holder, nodeType, kingdomId, settlementId, territoryId, name, chronicle);
        }

        public KnowledgeNetworkNode GetNode(uint nodeId)
        {
            if (_nodesById.TryGetValue(nodeId, out var node)) return node;
            throw new KeyNotFoundException($"KnowledgeNetworkNode with ID #{nodeId} not found.");
        }

        public bool TryGetNode(uint nodeId, out KnowledgeNetworkNode node)
        {
            return _nodesById.TryGetValue(nodeId, out node);
        }

        public bool TryGetNodeForHolder(KnowledgeHolderType type, uint holderId, out KnowledgeNetworkNode node)
        {
            return _nodesByHolder.TryGetValue(((byte)type, holderId), out node);
        }

        public bool TryGetNodeForHolder(KnowledgeHolderRef holder, out KnowledgeNetworkNode node)
        {
            return TryGetNodeForHolder(holder.HolderType, holder.HolderId, out node);
        }

        #endregion

        #region Edge Management

        public void RegisterEdge(KnowledgeNetworkEdge edge, SimulationChronicle chronicle = null)
        {
            if (edge == null) throw new ArgumentNullException(nameof(edge));

            if (_edgesById.ContainsKey(edge.EdgeId))
            {
                _edgesById[edge.EdgeId] = edge;
                int idx = _edges.FindIndex(e => e.EdgeId == edge.EdgeId);
                if (idx >= 0) _edges[idx] = edge;
                return;
            }

            _edges.Add(edge);
            _edgesById[edge.EdgeId] = edge;

            if (!_outgoingEdges.TryGetValue(edge.SourceNodeId, out var outList))
            {
                outList = new List<KnowledgeNetworkEdge>(4);
                _outgoingEdges[edge.SourceNodeId] = outList;
            }
            outList.Add(edge);

            var pairKey = (edge.SourceNodeId, edge.TargetNodeId);
            if (!_edgesByPair.TryGetValue(pairKey, out var pairList))
            {
                pairList = new List<KnowledgeNetworkEdge>(2);
                _edgesByPair[pairKey] = pairList;
            }
            pairList.Add(edge);

            if (edge.EdgeId >= _nextEdgeId)
                _nextEdgeId = edge.EdgeId + 1;

            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    edge.EdgeId,
                    InternationalEventType.KnowledgeNetworkEdgeCreated,
                    1,
                    0,
                    1,
                    edge.HistoricalStartDate,
                    1,
                    $"Knowledge network edge #{edge.EdgeId} ({edge.EdgeType}) established between #{edge.SourceNodeId} and #{edge.TargetNodeId}.");
            }
        }

        public KnowledgeNetworkEdge CreateEdge(
            uint sourceNodeId,
            uint targetNodeId,
            NetworkEdgeType edgeType,
            float distanceKm = 100f,
            float routeQuality = 0.5f,
            float contactFrequency = 12f,
            float languageCompatibility = 0.8f,
            float institutionalCompatibility = 0.7f,
            float transmissionCapacity = 0.6f,
            float reliability = 0.75f,
            HistoricalDate startDate = default,
            SimulationChronicle chronicle = null)
        {
            uint eId = _nextEdgeId++;
            var edge = new KnowledgeNetworkEdge(
                eId,
                sourceNodeId,
                targetNodeId,
                edgeType,
                distanceKm,
                routeQuality,
                contactFrequency,
                languageCompatibility,
                institutionalCompatibility,
                transmissionCapacity,
                reliability,
                startDate);

            RegisterEdge(edge, chronicle);
            return edge;
        }

        public KnowledgeNetworkEdge GetEdge(uint edgeId)
        {
            if (_edgesById.TryGetValue(edgeId, out var edge)) return edge;
            throw new KeyNotFoundException($"KnowledgeNetworkEdge with ID #{edgeId} not found.");
        }

        public bool TryGetEdge(uint edgeId, out KnowledgeNetworkEdge edge)
        {
            return _edgesById.TryGetValue(edgeId, out edge);
        }

        public bool TryGetEdge(uint sourceId, uint targetId, out KnowledgeNetworkEdge edge)
        {
            if (_edgesByPair.TryGetValue((sourceId, targetId), out var list) && list.Count > 0)
            {
                edge = list[0];
                return true;
            }
            edge = null;
            return false;
        }

        public IReadOnlyList<KnowledgeNetworkEdge> GetOutgoingEdges(uint nodeId)
        {
            if (_outgoingEdges.TryGetValue(nodeId, out var list))
                return list;
            return Array.Empty<KnowledgeNetworkEdge>();
        }

        public IReadOnlyList<KnowledgeNetworkEdge> GetEdgesBetween(uint sourceId, uint targetId)
        {
            if (_edgesByPair.TryGetValue((sourceId, targetId), out var list))
                return list;
            return Array.Empty<KnowledgeNetworkEdge>();
        }

        #endregion

        #region Path & Connectivity Queries

        public float CalculateTransmissionFriction(uint edgeId)
        {
            return TryGetEdge(edgeId, out var e) ? e.CalculateTransmissionFriction() : 1.0f;
        }

        public float CalculateTransmissionPotential(uint edgeId)
        {
            return TryGetEdge(edgeId, out var e) && e.IsActive ? e.CalculateTransmissionPotential() : 0.0f;
        }

        /// <summary>
        /// Calculates the minimum transmission friction across direct edges between two nodes.
        /// Returns 1.0f (maximum friction) if no connection exists.
        /// </summary>
        public float CalculateDirectFriction(uint sourceNodeId, uint targetNodeId)
        {
            var edges = GetEdgesBetween(sourceNodeId, targetNodeId);
            if (edges.Count == 0) return 1.0f;

            float minFriction = 1.0f;
            for (int i = 0; i < edges.Count; i++)
            {
                var e = edges[i];
                if (!e.IsActive) continue;
                float f = e.CalculateTransmissionFriction();
                if (f < minFriction) minFriction = f;
            }
            return minFriction;
        }

        public float FindShortestFrictionPath(uint sourceNodeId, uint targetNodeId)
        {
            if (sourceNodeId == targetNodeId) return 0f;
            if (!_nodesById.ContainsKey(sourceNodeId) || !_nodesById.ContainsKey(targetNodeId))
                return float.MaxValue;

            var dist = new Dictionary<uint, float>();
            var visited = new HashSet<uint>();
            var pq = new PriorityQueue<uint, float>();

            dist[sourceNodeId] = 0f;
            pq.Enqueue(sourceNodeId, 0f);

            while (pq.Count > 0)
            {
                var u = pq.Dequeue();
                if (visited.Contains(u)) continue;
                visited.Add(u);

                if (u == targetNodeId) return dist[u];

                float currentDist = dist[u];

                if (_outgoingEdges.TryGetValue(u, out var edges))
                {
                    for (int i = 0; i < edges.Count; i++)
                    {
                        var edge = edges[i];
                        if (!edge.IsActive) continue;
                        if (TryGetNode(edge.TargetNodeId, out var tgt) && !tgt.IsActive) continue;

                        float friction = edge.CalculateTransmissionFriction();
                        float newDist = currentDist + friction;

                        if (!dist.TryGetValue(edge.TargetNodeId, out float existingDist) || newDist < existingDist)
                        {
                            dist[edge.TargetNodeId] = newDist;
                            pq.Enqueue(edge.TargetNodeId, newDist);
                        }
                    }
                }
            }

            return dist.TryGetValue(targetNodeId, out float finalDist) ? finalDist : float.MaxValue;
        }

        public bool AreNodesConnected(uint sourceNodeId, uint targetNodeId)
        {
            return FindShortestFrictionPath(sourceNodeId, targetNodeId) < float.MaxValue;
        }

        /// <summary>
        /// Calculates cross-polity potential connectivity between two kingdoms based on active inter-polity edges.
        /// </summary>
        public float CalculatePolityConnectivity(uint kingdomA, uint kingdomB)
        {
            if (kingdomA == kingdomB) return 1.0f;

            int activeCount = 0;
            float totalPotential = 0f;

            for (int i = 0; i < _edges.Count; i++)
            {
                var e = _edges[i];
                if (!e.IsActive) continue;

                if (TryGetNode(e.SourceNodeId, out var src) && TryGetNode(e.TargetNodeId, out var tgt))
                {
                    if ((src.KingdomId == kingdomA && tgt.KingdomId == kingdomB) ||
                        (src.KingdomId == kingdomB && tgt.KingdomId == kingdomA))
                    {
                        activeCount++;
                        totalPotential += e.CalculateTransmissionPotential();
                    }
                }
            }

            return activeCount > 0 ? Math.Clamp(totalPotential / activeCount, 0.0f, 1.0f) : 0.0f;
        }

        #endregion

        #region State Persistence

        public void RestoreState(
            uint nextNodeId,
            uint nextEdgeId,
            IEnumerable<KnowledgeNetworkNode> nodes,
            IEnumerable<KnowledgeNetworkEdge> edges)
        {
            _nextNodeId = Math.Max(1, nextNodeId);
            _nextEdgeId = Math.Max(1, nextEdgeId);

            _nodes.Clear();
            _nodesById.Clear();
            _nodesByHolder.Clear();
            _edges.Clear();
            _edgesById.Clear();
            _outgoingEdges.Clear();
            _edgesByPair.Clear();

            if (nodes != null)
            {
                foreach (var n in nodes)
                    RegisterNode(n);
            }

            if (edges != null)
            {
                foreach (var e in edges)
                    RegisterEdge(e);
            }
        }

        public void ClearAll()
        {
            _nodes.Clear();
            _nodesById.Clear();
            _nodesByHolder.Clear();
            _edges.Clear();
            _edgesById.Clear();
            _outgoingEdges.Clear();
            _edgesByPair.Clear();
            _nextNodeId = 1;
            _nextEdgeId = 1;
        }

        #endregion
    }
}
