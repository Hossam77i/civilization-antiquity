namespace Game.International.SimLOD
{
    /// <summary>
    /// Explicit categorization of simulation state variables across multi-tier SimLOD transitions.
    /// Determines whether a variable undergoes strict mathematical conservation, statistical aggregation,
    /// dynamic derivation, copy duplication, or event-driven updates.
    /// </summary>
    public enum StatePreservationCategory : byte
    {
        /// <summary>
        /// Strict mathematical conservation: sum(LOD 0 elements) == LOD 1 aggregate.
        /// Applies to physical mass, money/bullion, workforce headcount, and stockpiled goods.
        /// Zero free energy / zero spontaneous creation.
        /// </summary>
        Conserved = 0,

        /// <summary>
        /// Statistical aggregation into macro totals or distributions at higher LODs.
        /// Applies to regional stability, territory moisture averages, and unrest pressure.
        /// </summary>
        Aggregated = 1,

        /// <summary>
        /// Recomputed on-the-fly from underlying state; never serialized.
        /// Applies to instantaneous market prices, Dijkstra route distances, and visual snapshot buffers.
        /// </summary>
        Derived = 2,

        /// <summary>
        /// Replicable across multiple actors without destroying the original.
        /// Applies to knowledge, technical blueprints, and intelligence assets.
        /// Secrecy and exclusivity degrade as dissemination widens.
        /// </summary>
        Copyable = 3,

        /// <summary>
        /// Transient or stochastic environmental indicators that do not preserve sums.
        /// Applies to local daily temperature fluctuations and transient market rumors.
        /// </summary>
        NonConserved = 4,

        /// <summary>
        /// Causal discrete milestone transitions triggered strictly by simulation events.
        /// Applies to contract breaches, war declarations, palace coups, and project dedications.
        /// </summary>
        EventDriven = 5
    }
}
