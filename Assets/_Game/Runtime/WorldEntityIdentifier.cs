using Game.Presentation.Selection;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Tagging component attached to visual GameObjects in the Unity scene.
    /// Invariant: GameObject identity is NEVER the source of simulation identity.
    /// This component merely stores the stable, deterministic simulation entity ID.
    /// </summary>
    public sealed class WorldEntityIdentifier : MonoBehaviour
    {
        [SerializeField] private SelectionEntityType _entityType;
        [SerializeField] private uint _simulationEntityId;
        [SerializeField] private uint _secondaryId;
        [SerializeField] private string _categoryTag = string.Empty;

        public SelectionEntityType EntityType => _entityType;
        public uint SimulationEntityId => _simulationEntityId;
        public uint SecondaryId => _secondaryId;
        public string CategoryTag => _categoryTag;

        public void Bind(SelectionEntityType entityType, uint simulationEntityId, uint secondaryId = 0, string categoryTag = "")
        {
            _entityType = entityType;
            _simulationEntityId = simulationEntityId;
            _secondaryId = secondaryId;
            _categoryTag = categoryTag ?? string.Empty;
        }
    }
}
