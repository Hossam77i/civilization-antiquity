#nullable enable
using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Simulation.Campaign
{
    /// <summary>
    /// Directed Acyclic Graph (DAG) connecting historical civilization events with explicit causal edges.
    /// Supports historical retrospection, root-cause queries, and counterfactual branch evaluation.
    /// </summary>
    public sealed class HistoricalChronicleDag
    {
        private readonly CampaignState _state;
        private readonly Dictionary<uint, List<ChronicleDagEdge>> _outgoingEdges = new(512);
        private readonly Dictionary<uint, List<ChronicleDagEdge>> _incomingEdges = new(512);

        public HistoricalChronicleDag(CampaignState state)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
        }

        public IReadOnlyDictionary<uint, ChronicleDagNode> Nodes => _state.ChronicleNodes;
        public IReadOnlyList<ChronicleDagEdge> Edges => _state.ChronicleEdges;

        public ChronicleDagNode AddNode(
            HistoricalDate timestamp,
            uint polityId,
            string category,
            string title,
            string description,
            float significance = 0.5f,
            CrisisDomain? domain = null)
        {
            uint nodeId = _state.AllocateChronicleNodeId();
            var node = new ChronicleDagNode(nodeId, timestamp, polityId, category, title, description, significance)
            {
                AssociatedDomain = domain
            };

            _state.ChronicleNodes[nodeId] = node;
            _outgoingEdges[nodeId] = new List<ChronicleDagEdge>(4);
            _incomingEdges[nodeId] = new List<ChronicleDagEdge>(4);

            return node;
        }

        public ChronicleDagEdge AddEdge(
            uint sourceNodeId,
            uint targetNodeId,
            CausalRelationType relationType,
            float causalWeight = 1.0f,
            string explanation = "")
        {
            if (!_state.ChronicleNodes.TryGetValue(sourceNodeId, out var sourceNode))
                throw new ArgumentException($"Source chronicle node {sourceNodeId} not found.", nameof(sourceNodeId));

            if (!_state.ChronicleNodes.TryGetValue(targetNodeId, out var targetNode))
                throw new ArgumentException($"Target chronicle node {targetNodeId} not found.", nameof(targetNodeId));

            uint edgeId = _state.AllocateChronicleEdgeId();
            var edge = new ChronicleDagEdge(edgeId, sourceNodeId, targetNodeId, relationType, causalWeight, explanation);

            _state.ChronicleEdges.Add(edge);

            sourceNode.LedToNodeIds.Add(targetNodeId);
            targetNode.TriggeredByNodeIds.Add(sourceNodeId);

            if (!_outgoingEdges.TryGetValue(sourceNodeId, out var outList))
            {
                outList = new List<ChronicleDagEdge>(4);
                _outgoingEdges[sourceNodeId] = outList;
            }
            outList.Add(edge);

            if (!_incomingEdges.TryGetValue(targetNodeId, out var inList))
            {
                inList = new List<ChronicleDagEdge>(4);
                _incomingEdges[targetNodeId] = inList;
            }
            inList.Add(edge);

            return edge;
        }

        public ChronicleDagNode? GetNode(uint nodeId)
        {
            return _state.ChronicleNodes.TryGetValue(nodeId, out var node) ? node : null;
        }

        public IReadOnlyList<ChronicleDagEdge> GetOutgoingEdges(uint nodeId)
        {
            return _outgoingEdges.TryGetValue(nodeId, out var list) ? list : Array.Empty<ChronicleDagEdge>();
        }

        public IReadOnlyList<ChronicleDagEdge> GetIncomingEdges(uint nodeId)
        {
            return _incomingEdges.TryGetValue(nodeId, out var list) ? list : Array.Empty<ChronicleDagEdge>();
        }

        /// <summary>
        /// Backward BFS/DFS traversal returning all causal ancestors of a specific event node.
        /// </summary>
        public List<ChronicleDagNode> GetCausalAncestors(uint nodeId, int maxDepth = 12)
        {
            var ancestors = new List<ChronicleDagNode>();
            if (!_state.ChronicleNodes.ContainsKey(nodeId))
                return ancestors;

            var visited = new HashSet<uint>();
            var queue = new Queue<(uint id, int depth)>();
            queue.Enqueue((nodeId, 0));
            visited.Add(nodeId);

            while (queue.Count > 0)
            {
                var (currId, depth) = queue.Dequeue();
                if (depth >= maxDepth)
                    continue;

                if (_state.ChronicleNodes.TryGetValue(currId, out var node))
                {
                    for (int i = 0; i < node.TriggeredByNodeIds.Count; i++)
                    {
                        uint parentId = node.TriggeredByNodeIds[i];
                        if (visited.Add(parentId))
                        {
                            if (_state.ChronicleNodes.TryGetValue(parentId, out var parentNode))
                            {
                                ancestors.Add(parentNode);
                                queue.Enqueue((parentId, depth + 1));
                            }
                        }
                    }
                }
            }

            return ancestors;
        }

        /// <summary>
        /// Forward BFS/DFS traversal returning all downstream consequences of a specific event node.
        /// </summary>
        public List<ChronicleDagNode> GetCausalDescendants(uint nodeId, int maxDepth = 12)
        {
            var descendants = new List<ChronicleDagNode>();
            if (!_state.ChronicleNodes.ContainsKey(nodeId))
                return descendants;

            var visited = new HashSet<uint>();
            var queue = new Queue<(uint id, int depth)>();
            queue.Enqueue((nodeId, 0));
            visited.Add(nodeId);

            while (queue.Count > 0)
            {
                var (currId, depth) = queue.Dequeue();
                if (depth >= maxDepth)
                    continue;

                if (_state.ChronicleNodes.TryGetValue(currId, out var node))
                {
                    for (int i = 0; i < node.LedToNodeIds.Count; i++)
                    {
                        uint childId = node.LedToNodeIds[i];
                        if (visited.Add(childId))
                        {
                            if (_state.ChronicleNodes.TryGetValue(childId, out var childNode))
                            {
                                descendants.Add(childNode);
                                queue.Enqueue((childId, depth + 1));
                            }
                        }
                    }
                }
            }

            return descendants;
        }

        /// <summary>
        /// Identifies the lowest common causal ancestor (common root cause) between two events.
        /// </summary>
        public uint? FindCommonRootCause(uint nodeA, uint nodeB)
        {
            var ancestorsA = new HashSet<uint>(GetCausalAncestors(nodeA).ConvertAll(n => n.NodeId));
            if (ancestorsA.Contains(nodeB))
                return nodeB;

            var ancestorsB = GetCausalAncestors(nodeB);
            for (int i = 0; i < ancestorsB.Count; i++)
            {
                if (ancestorsA.Contains(ancestorsB[i].NodeId))
                    return ancestorsB[i].NodeId;
            }

            return null;
        }

        public void RebuildEdgeIndices()
        {
            _outgoingEdges.Clear();
            _incomingEdges.Clear();

            foreach (var node in _state.ChronicleNodes.Values)
            {
                _outgoingEdges[node.NodeId] = new List<ChronicleDagEdge>(4);
                _incomingEdges[node.NodeId] = new List<ChronicleDagEdge>(4);
            }

            for (int i = 0; i < _state.ChronicleEdges.Count; i++)
            {
                var edge = _state.ChronicleEdges[i];
                if (_outgoingEdges.TryGetValue(edge.SourceNodeId, out var outList))
                    outList.Add(edge);
                if (_incomingEdges.TryGetValue(edge.TargetNodeId, out var inList))
                    inList.Add(edge);
            }
        }

        public void ClearAll()
        {
            _outgoingEdges.Clear();
            _incomingEdges.Clear();
        }
    }
}
