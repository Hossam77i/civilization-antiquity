using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Geopolitics
{
    public sealed class RegionalTheater
    {
        public RegionalSystemId RegionId { get; init; }
        public string Name { get; init; }

        public uint DominantHegemonActorId { get; set; }
        public float RegionalStabilityScore { get; set; } // 0.0f = violent chaos, 1.0f = pax imperia
        public float ConflictIntensity { get; set; }      // 0.0f = calm, 1.0f = total war
        public int TotalSettlementsCount { get; set; }
        public int TotalActiveStandingArmies { get; set; }

        public RegionalTheater(RegionalSystemId id, string name)
        {
            RegionId = id;
            Name = name;
            DominantHegemonActorId = 0;
            RegionalStabilityScore = 0.75f;
            ConflictIntensity = 0.10f;
            TotalSettlementsCount = 3;
            TotalActiveStandingArmies = 500;
        }
    }

    /// <summary>
    /// Manages the distinct regional theaters of the ancient Near East and Mediterranean.
    /// Evaluates regional hegemony, polarity, and conflict intensity.
    /// </summary>
    public sealed class RegionalSystemManager
    {
        private readonly Dictionary<RegionalSystemId, RegionalTheater> _regions = new();

        public IReadOnlyDictionary<RegionalSystemId, RegionalTheater> Regions => _regions;

        public RegionalSystemManager()
        {
            InitializeTheaters();
        }

        public void Clear()
        {
            _regions.Clear();
            InitializeTheaters();
        }

        private void InitializeTheaters()
        {
            _regions[RegionalSystemId.NileValley] = new RegionalTheater(RegionalSystemId.NileValley, "Nile Valley & Delta");
            _regions[RegionalSystemId.Levant] = new RegionalTheater(RegionalSystemId.Levant, "Levantine Corridor & Canaan");
            _regions[RegionalSystemId.Mesopotamia] = new RegionalTheater(RegionalSystemId.Mesopotamia, "Tigris-Euphrates River Basin");
            _regions[RegionalSystemId.Aegean] = new RegionalTheater(RegionalSystemId.Aegean, "Aegean Archipelago & Peloponnese");
            _regions[RegionalSystemId.Anatolia] = new RegionalTheater(RegionalSystemId.Anatolia, "Anatolian Plateau");
            _regions[RegionalSystemId.Nubia] = new RegionalTheater(RegionalSystemId.Nubia, "Nubian Cataracts & Upper Nile");
            _regions[RegionalSystemId.WesternDesert] = new RegionalTheater(RegionalSystemId.WesternDesert, "Libyan Oases & Western Marches");
        }

        public RegionalTheater GetRegion(RegionalSystemId regionId)
        {
            if (_regions.TryGetValue(regionId, out var theater))
            {
                return theater;
            }
            return null;
        }

        /// <summary>
        /// Periodic evaluation of regional balance of power and stability.
        /// </summary>
        public void StepMonthly(SimulationWorld world, MasterGeopoliticsSystem geopolitics)
        {
            if (world == null || geopolitics == null) return;

            foreach (var kvp in _regions)
            {
                var region = kvp.Value;
                var actorsInRegion = new List<GeopoliticalActor>();

                var all = geopolitics.AllActors;
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i].PrimaryRegion == region.RegionId)
                    {
                        actorsInRegion.Add(all[i]);
                    }
                }

                if (actorsInRegion.Count == 0) continue;

                // Sort by composite power
                actorsInRegion.Sort((a, b) => b.PowerProfile.AggregateCompositePower.CompareTo(a.PowerProfile.AggregateCompositePower));

                var topActor = actorsInRegion[0];
                float topPower = topActor.PowerProfile.AggregateCompositePower;
                float secondPower = actorsInRegion.Count > 1 ? actorsInRegion[1].PowerProfile.AggregateCompositePower : 0.05f;

                // Hegemony criteria: top actor possesses >= 1.45x power of second strongest and > 0.40 total
                if (topPower > 0.40f && topPower >= secondPower * 1.45f)
                {
                    region.DominantHegemonActorId = topActor.ActorId;
                }
                else
                {
                    region.DominantHegemonActorId = 0; // Balance of power / multipolar
                }

                // Check conflict intensity in this region
                int activeWarsInRegion = 0;
                for (int w = 0; w < geopolitics.Wars.Wars.Count; w++)
                {
                    var war = geopolitics.Wars.Wars[w];
                    if (!war.IsActive) continue;
                    var agg = geopolitics.GetActor(war.AggressorActorId);
                    var def = geopolitics.GetActor(war.DefenderActorId);
                    if ((agg != null && agg.PrimaryRegion == region.RegionId) ||
                        (def != null && def.PrimaryRegion == region.RegionId))
                    {
                        activeWarsInRegion++;
                    }
                }

                region.ConflictIntensity = Math.Clamp(activeWarsInRegion * 0.35f, 0.0f, 1.0f);
                region.RegionalStabilityScore = Math.Clamp(1.0f - region.ConflictIntensity, 0.05f, 0.98f);
            }
        }
    }
}
