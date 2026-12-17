using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Labor;
using Game.International.Research;
using Game.Simulation.Population;
using Game.Simulation.Trade;
using Game.Simulation.World;

namespace Game.Simulation.Crafts
{
    public enum WorkshopOperationalStatus : byte
    {
        Operating = 0,
        MissingWorkers = 1,
        MissingRawMaterials = 2,
        StorageFull = 3,
        InsufficientFunds = 4,
        TemporarilyInactive = 5,
        UnderConstruction = 6
    }

    public enum EnterpriseOwnershipType : byte
    {
        StateOwned = 0,
        IndividualMerchant = 1,
        FamilyClan = 2,
        ForeignCharter = 3,
        JointVenture = 4
    }

    /// <summary>
    /// Economic actor entity representing a royal enterprise, merchant house, or workshop guild.
    /// Capable of owning workshops, holding working capital, and trading on markets.
    /// </summary>
    public sealed class Enterprise
    {
        public uint EnterpriseId { get; init; }
        public uint KingdomId { get; init; }
        public uint OwnerPersonId { get; set; } // 0 if state-owned / royal charter
        public string Name { get; init; }
        public float LiquidCapitalDeben { get; set; }
        public bool IsForeignOwned { get; init; }
        public EnterpriseOwnershipType OwnershipType { get; set; }

        private readonly List<uint> _ownedWorkshopIds;
        public IReadOnlyList<uint> OwnedWorkshopIds => _ownedWorkshopIds;

        public Enterprise(
            uint enterpriseId,
            uint kingdomId,
            string name,
            float initialCapital,
            bool isForeign = false,
            uint ownerPersonId = 0,
            EnterpriseOwnershipType ownershipType = EnterpriseOwnershipType.StateOwned)
        {
            EnterpriseId = enterpriseId;
            KingdomId = kingdomId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            LiquidCapitalDeben = initialCapital;
            IsForeignOwned = isForeign;
            OwnerPersonId = ownerPersonId;
            OwnershipType = ownershipType;
            _ownedWorkshopIds = new List<uint>(4);
        }

        public void AddWorkshop(uint workshopId)
        {
            if (!_ownedWorkshopIds.Contains(workshopId))
                _ownedWorkshopIds.Add(workshopId);
        }

        public void RemoveWorkshop(uint workshopId)
        {
            _ownedWorkshopIds.Remove(workshopId);
        }
    }

    /// <summary>
    /// Active productive workshop facility where master craftsmen, journeymen, and apprentices
    /// consume raw materials, apply physical labor and tools, and produce finished commodities.
    /// Supports multi-input recipes, multi-output products, byproducts, and technology capability gating.
    /// </summary>
    public sealed class Workshop
    {
        public uint WorkshopId { get; init; }
        public uint SettlementId { get; init; }
        public uint KingdomId { get; init; }
        public uint EnterpriseId { get; set; } // 0 if directly kingdom administered
        public ushort CraftId { get; init; }
        public string Name { get; init; }
        public uint MasterPersonId { get; set; }
        public uint AssignedExpertAgentId { get; set; }
        public float ToolEfficiencyMultiplier { get; set; } // 1.0 = flint/stone tools, 1.5 = bronze tools
        public float LastWeeklyOutputUnits { get; set; }

        public WorkshopOperationalStatus OperationalStatus { get; set; } = WorkshopOperationalStatus.Operating;
        public float ProductionEfficiency { get; set; } = 1.0f;
        public float OperatingCostDebenPerWeek { get; set; } = 0f;
        public int RequiredWorkers { get; set; } = 10;
        public float ProductionDurationDays { get; set; } = 7f;
        public float CycleProgressDays { get; set; } = 0f;
        public float StorageCapacityTons { get; set; } = 0f;
        public bool EnforcesStorageCap { get; set; }
        public string BlockedReason { get; set; } = string.Empty;
        public CommodityType ConstrainingInputCommodity { get; set; } = CommodityType.None;
        public bool IsPausedByPlayer { get; set; }
        public bool IsUnderConstruction { get; set; }

        public int AssignedWorkersCount
        {
            get
            {
                int total = 0;
                for (int i = 0; i < _assignedCohorts.Count; i++)
                    total += (int)_assignedCohorts[i].Headcount;
                return total;
            }
        }

        public uint ActiveRetoolingProjectId { get; set; }
        public bool IsRetooling => ActiveRetoolingProjectId > 0;
        public bool IsHybridTransitionRetooling { get; set; }

        private readonly List<Game.Science.Retooling.WorkshopEquipment> _installedEquipment;
        public IReadOnlyList<Game.Science.Retooling.WorkshopEquipment> InstalledEquipment => _installedEquipment;

        private readonly List<Game.Science.Retooling.ProductionCapability> _productionCapabilities;
        public IReadOnlyList<Game.Science.Retooling.ProductionCapability> ProductionCapabilities => _productionCapabilities;

        public bool HasMasterArtisan => MasterPersonId > 0;
        public bool HasForeignMasterExpert
        {
            get => AssignedExpertAgentId > 0;
            set
            {
                if (value && AssignedExpertAgentId == 0) AssignedExpertAgentId = 999999u;
                else if (!value) AssignedExpertAgentId = 0;
            }
        }

        private readonly List<DemographicCohort> _assignedCohorts;
        public IReadOnlyList<DemographicCohort> AssignedCohorts => _assignedCohorts;

        public Workshop(
            uint workshopId,
            uint settlementId,
            uint kingdomId,
            ushort craftId,
            string name,
            uint masterPersonId = 0,
            bool isForeignMaster = false,
            uint enterpriseId = 0)
        {
            WorkshopId = workshopId;
            SettlementId = settlementId;
            KingdomId = kingdomId;
            EnterpriseId = enterpriseId;
            CraftId = craftId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            MasterPersonId = masterPersonId;
            AssignedExpertAgentId = isForeignMaster ? 999999u : 0;
            ToolEfficiencyMultiplier = 1.0f;
            LastWeeklyOutputUnits = 0f;
            ActiveRetoolingProjectId = 0;
            IsHybridTransitionRetooling = false;
            _assignedCohorts = new List<DemographicCohort>(4);
            _installedEquipment = new List<Game.Science.Retooling.WorkshopEquipment>(4);
            _productionCapabilities = new List<Game.Science.Retooling.ProductionCapability>(4);
        }

        public void InstallEquipment(Game.Science.Retooling.WorkshopEquipment equipment)
        {
            if (equipment != null && !_installedEquipment.Contains(equipment))
                _installedEquipment.Add(equipment);
        }

        public void AddProductionCapability(Game.Science.Retooling.ProductionCapability capability)
        {
            if (capability != null && !_productionCapabilities.Contains(capability))
                _productionCapabilities.Add(capability);
        }

        public bool HasProductionCapability(uint technologyId)
        {
            for (int i = 0; i < _productionCapabilities.Count; i++)
            {
                if (_productionCapabilities[i].TechnologyId == technologyId && _productionCapabilities[i].IsOperational)
                    return true;
            }
            return false;
        }

        public bool TryGetProductionCapability(uint technologyId, out Game.Science.Retooling.ProductionCapability capability)
        {
            for (int i = 0; i < _productionCapabilities.Count; i++)
            {
                if (_productionCapabilities[i].TechnologyId == technologyId)
                {
                    capability = _productionCapabilities[i];
                    return true;
                }
            }
            capability = null;
            return false;
        }

        public void AssignCohort(DemographicCohort cohort)
        {
            if (cohort == null) throw new ArgumentNullException(nameof(cohort));
            cohort.AffiliatedWorkshopId = WorkshopId;
            _assignedCohorts.Add(cohort);
        }

        public void AssignForeignExpert(uint agentId)
        {
            AssignedExpertAgentId = agentId;
        }

        public void RemoveForeignExpert()
        {
            AssignedExpertAgentId = 0;
        }

        /// <summary>
        /// Executes one weekly production cycle:
        /// Labor + Materials + Tools + Tech -> Finished Goods + Byproducts.
        /// Consumes raw materials from the market and deposits finished output.
        /// Integrates with MaterialSynthesisEngine when a physical process is assigned.
        /// </summary>
        public float ExecuteWeeklyProduction(
            CraftDefinition craft,
            MarketState market,
            TechnologyState hostTechnology = null,
            Game.Science.Materials.MaterialSynthesisEngine materialEngine = null,
            Game.Science.Materials.MaterialSubstitutionEngine substitutionEngine = null,
            PolityState hostPolity = null,
            StorageFacility linkedStorage = null,
            float techEfficiencyMultiplier = 1.0f)
        {
            if (craft == null || market == null) return 0f;

            ConstrainingInputCommodity = CommodityType.None;
            BlockedReason = string.Empty;

            if (IsUnderConstruction)
            {
                OperationalStatus = WorkshopOperationalStatus.UnderConstruction;
                ProductionEfficiency = 0f;
                BlockedReason = "UnderConstruction";
                LastWeeklyOutputUnits = 0f;
                return 0f;
            }

            if (IsPausedByPlayer)
            {
                OperationalStatus = WorkshopOperationalStatus.TemporarilyInactive;
                ProductionEfficiency = 0f;
                BlockedReason = "PausedByPlayer";
                LastWeeklyOutputUnits = 0f;
                return 0f;
            }

            // 0. Retooling Downtime Gate
            float downtimeLaborMultiplier = 1.0f;
            if (IsRetooling)
            {
                if (IsHybridTransitionRetooling)
                {
                    downtimeLaborMultiplier = 0.25f; // 25% capacity during hybrid transition
                }
                else
                {
                    OperationalStatus = WorkshopOperationalStatus.TemporarilyInactive;
                    ProductionEfficiency = 0f;
                    BlockedReason = "Retooling";
                    LastWeeklyOutputUnits = 0f;
                    return 0f; // Total shutdown during complete retooling
                }
            }

            // 1. Technology Capability Gate: Production fails if required tech stage is not reached
            if (craft.RequiredTechnologyId > 0)
            {
                bool hasLocalCapability = HasProductionCapability(craft.RequiredTechnologyId);
                bool hasLegacyTech = hostTechnology != null && hostTechnology.Stage >= craft.RequiredTechStage;
                if (!hasLocalCapability && !hasLegacyTech)
                {
                    OperationalStatus = WorkshopOperationalStatus.TemporarilyInactive;
                    ProductionEfficiency = 0f;
                    BlockedReason = "MissingTechnology";
                    LastWeeklyOutputUnits = 0f;
                    return 0f;
                }
            }

            // 2. Physical Process Feasibility Check (if craft is backed by MaterialSynthesisEngine)
            Game.Science.Materials.TransformationProcess physicalProcess = null;
            if (craft.MaterialProcessId > 0 && materialEngine != null)
            {
                if (materialEngine.TryGetProcess(craft.MaterialProcessId, out physicalProcess))
                {
                    float operatorSkillRatio = 0.40f;
                    if (_assignedCohorts.Count > 0)
                    {
                        operatorSkillRatio = (byte)_assignedCohorts[0].SkillTier / 5.0f;
                    }
                    if (!physicalProcess.Thermal.IsFeasible(physicalProcess.RequiredFuelType, ToolEfficiencyMultiplier > 1.2f, ToolEfficiencyMultiplier, operatorSkillRatio, out _, out _))
                    {
                        OperationalStatus = WorkshopOperationalStatus.TemporarilyInactive;
                        ProductionEfficiency = 0f;
                        BlockedReason = "ThermalConstraint";
                        LastWeeklyOutputUnits = 0f;
                        return 0f;
                    }
                }
            }

            // 3. Calculate available labor hours this week (48 hours/week per adult worker)
            float totalLaborHours = 0f;
            for (int i = 0; i < _assignedCohorts.Count; i++)
            {
                var cohort = _assignedCohorts[i];
                float skillMultiplier = cohort.SkillTier switch
                {
                    SkillTier.TierI_Apprentice => 0.50f,
                    SkillTier.TierII_Journeyman => 1.0f,
                    SkillTier.TierIII_Craftsman => 1.30f,
                    SkillTier.TierIV_SeniorSpecialist => 1.60f,
                    SkillTier.TierV_MasterExpert => 2.0f,
                    _ => 1.0f
                };

                totalLaborHours += cohort.Headcount * 48f * skillMultiplier * ToolEfficiencyMultiplier * downtimeLaborMultiplier * techEfficiencyMultiplier;
            }

            if (totalLaborHours <= 0f || craft.LaborHoursPerBatch <= 0f)
            {
                OperationalStatus = WorkshopOperationalStatus.MissingWorkers;
                ProductionEfficiency = 0f;
                BlockedReason = "MissingWorkers";
                LastWeeklyOutputUnits = 0f;
                return 0f;
            }

            // 3b. Operating Cost Check
            if (OperatingCostDebenPerWeek > 0f && hostPolity != null && hostPolity.TreasurySilverDeben < OperatingCostDebenPerWeek)
            {
                OperationalStatus = WorkshopOperationalStatus.InsufficientFunds;
                ProductionEfficiency = 0f;
                BlockedReason = "InsufficientFunds";
                LastWeeklyOutputUnits = 0f;
                return 0f;
            }

            float potentialBatchesFromLabor = totalLaborHours / craft.LaborHoursPerBatch;
            if (RequiredWorkers > 0)
            {
                float staffCap = (float)AssignedWorkersCount / RequiredWorkers;
                if (staffCap < 1f) potentialBatchesFromLabor *= Math.Max(0.15f, staffCap);
            }
            float availableBatches = potentialBatchesFromLabor;

            // 4. Audit all input material constraints from market stock (with substitution check)
            bool isGuidedPolity = IsGuidedPolity(hostPolity);
            CommodityType substitutedInput = CommodityType.None;
            CommodityType substituteCommodity = CommodityType.None;
            float substituteRatio = 1.0f;

            for (int i = 0; i < craft.Inputs.Count; i++)
            {
                var input = craft.Inputs[i];
                if (input.Commodity == CommodityType.None || input.Quantity <= 0f) continue;

                if (market.TryGetRecord(input.Commodity, out var record) && record.CurrentStock >= input.Quantity)
                {
                    float batchesFromInput = record.CurrentStock / input.Quantity;
                    availableBatches = Math.Min(availableBatches, batchesFromInput);
                }
                else
                {
                    bool substituteFound = false;
                    if (substitutionEngine != null && materialEngine != null && physicalProcess != null)
                    {
                        var reg = market.RegisteredCommodities;
                        for (int c = 0; c < reg.Count; c++)
                        {
                            var comm = reg[c];
                            if (comm != input.Commodity && market.TryGetRecord(comm, out var marketRec) && marketRec.CurrentStock >= input.Quantity)
                            {
                                uint origMatId = (uint)input.Commodity;
                                uint candMatId = (uint)comm;
                                if (substitutionEngine.TryGetRule(origMatId, candMatId, out var subRule))
                                {
                                    substitutedInput = input.Commodity;
                                    substituteCommodity = comm;
                                    substituteRatio = subRule.MassRatio;
                                    float batchesFromSub = marketRec.CurrentStock / (input.Quantity * substituteRatio);
                                    availableBatches = Math.Min(availableBatches, batchesFromSub);
                                    substituteFound = true;
                                    break;
                                }
                            }
                        }
                    }

                    if (!substituteFound && !input.IsOptional)
                    {
                        if (isGuidedPolity && market.TryGetRecord(input.Commodity, out var dryRec) && dryRec.DailySupply > 2.0f)
                        {
                            dryRec.DailySupply = 2.0f;
                            market.UpdateRecord(dryRec);
                        }
                        ConstrainingInputCommodity = input.Commodity;
                        availableBatches = 0f;
                        break;
                    }
                }
            }

            // Audit fuel constraints if process requires combustible fuel
            if (physicalProcess != null && physicalProcess.RequiredFuelMassKg > 0f)
            {
                CommodityType fuelCommodity = physicalProcess.RequiredFuelType == Game.Science.Materials.FuelType.DryHardwood
                    ? CommodityType.CedarTimber
                    : CommodityType.None;

                if (fuelCommodity != CommodityType.None)
                {
                    if (market.TryGetRecord(fuelCommodity, out var fuelRec) && fuelRec.CurrentStock >= physicalProcess.RequiredFuelMassKg)
                    {
                        float batchesFromFuel = fuelRec.CurrentStock / physicalProcess.RequiredFuelMassKg;
                        availableBatches = Math.Min(availableBatches, batchesFromFuel);
                    }
                    else
                    {
                        ConstrainingInputCommodity = fuelCommodity;
                        availableBatches = 0f;
                    }
                }
            }

            if (availableBatches <= 0f)
            {
                OperationalStatus = WorkshopOperationalStatus.MissingRawMaterials;
                ProductionEfficiency = 0f;
                BlockedReason = GetMissingInputLabel(ConstrainingInputCommodity);
                LastWeeklyOutputUnits = 0f;
                return 0f;
            }

            // 4b. Storage capacity check (when workshop or linked storage facility enforces cap)
            if (EnforcesStorageCap && linkedStorage != null)
            {
                float freeCap = Math.Max(0f, linkedStorage.CapacityTons - linkedStorage.TotalStoredTons);
                if (freeCap <= 0.05f)
                {
                    OperationalStatus = WorkshopOperationalStatus.StorageFull;
                    ProductionEfficiency = 0f;
                    BlockedReason = "StorageFull";
                    LastWeeklyOutputUnits = 0f;
                    return 0f;
                }

                float totalOutputPerBatch = 0f;
                for (int i = 0; i < craft.Outputs.Count; i++)
                    totalOutputPerBatch += craft.Outputs[i].Quantity;
                if (totalOutputPerBatch > 0.001f)
                {
                    float maxBatchesByStorage = freeCap / totalOutputPerBatch;
                    if (maxBatchesByStorage < availableBatches)
                        availableBatches = maxBatchesByStorage;
                }
            }

            if (availableBatches <= 0.0001f)
            {
                OperationalStatus = WorkshopOperationalStatus.StorageFull;
                ProductionEfficiency = 0f;
                BlockedReason = "StorageFull";
                LastWeeklyOutputUnits = 0f;
                return 0f;
            }

            // Deduct weekly operating silver cost when configured
            if (OperatingCostDebenPerWeek > 0f && hostPolity != null)
            {
                hostPolity.TreasurySilverDeben = Math.Max(0f, hostPolity.TreasurySilverDeben - OperatingCostDebenPerWeek);
            }

            // 5. Deduct consumed materials from market
            for (int i = 0; i < craft.Inputs.Count; i++)
            {
                var input = craft.Inputs[i];
                if (input.Commodity == CommodityType.None || input.Quantity <= 0f) continue;

                CommodityType targetComm = input.Commodity;
                float qtyToDeduct = input.Quantity;

                if (input.Commodity == substitutedInput && substituteCommodity != CommodityType.None)
                {
                    targetComm = substituteCommodity;
                    qtyToDeduct = input.Quantity * substituteRatio;
                }

                if (market.TryGetRecord(targetComm, out var rec))
                {
                    float consumed = availableBatches * qtyToDeduct;
                    rec.CurrentStock = Math.Max(0f, rec.CurrentStock - consumed);
                    if (isGuidedPolity && rec.DailySupply > 1.5f)
                    {
                        rec.DailySupply = Math.Max(1.5f, rec.DailySupply - (consumed / 7f));
                    }
                    market.UpdateRecord(rec);
                }
            }

            // Deduct fuel if applicable
            if (physicalProcess != null && physicalProcess.RequiredFuelMassKg > 0f)
            {
                CommodityType fuelComm = physicalProcess.RequiredFuelType == Game.Science.Materials.FuelType.DryHardwood
                    ? CommodityType.CedarTimber
                    : CommodityType.None;

                if (fuelComm != CommodityType.None && market.TryGetRecord(fuelComm, out var fRec))
                {
                    fRec.CurrentStock = Math.Max(0f, fRec.CurrentStock - (availableBatches * physicalProcess.RequiredFuelMassKg));
                    market.UpdateRecord(fRec);
                }
            }

            // 6. Deposit finished outputs into market
            float primaryOutputUnits = 0f;
            for (int i = 0; i < craft.Outputs.Count; i++)
            {
                var output = craft.Outputs[i];
                if (output.Commodity == CommodityType.None || output.Quantity <= 0f) continue;

                float produced = availableBatches * output.Quantity;
                if (i == 0) primaryOutputUnits = produced;

                if (market.TryGetRecord(output.Commodity, out var outRec))
                {
                    outRec.CurrentStock += produced;
                    if (!isGuidedPolity || outRec.DailySupply < 25f)
                    {
                        float nextSupply = outRec.DailySupply + (produced / 7f);
                        outRec.DailySupply = isGuidedPolity ? Math.Min(25f, nextSupply) : nextSupply;
                    }
                    market.UpdateRecord(outRec);
                }

                if (EnforcesStorageCap && linkedStorage != null)
                {
                    linkedStorage.AddStock(output.Commodity, produced);
                }
            }

            // 7. Deposit byproducts into market
            for (int i = 0; i < craft.Byproducts.Count; i++)
            {
                var byproduct = craft.Byproducts[i];
                if (byproduct.Commodity == CommodityType.None || byproduct.Quantity <= 0f) continue;

                float produced = availableBatches * byproduct.Quantity;
                if (market.TryGetRecord(byproduct.Commodity, out var bypRec))
                {
                    bypRec.CurrentStock += produced;
                    bypRec.DailySupply += (produced / 7f);
                    market.UpdateRecord(bypRec);
                }
            }

            OperationalStatus = WorkshopOperationalStatus.Operating;
            LastWeeklyOutputUnits = (float)Math.Round(primaryOutputUnits, 2);
            ProductionEfficiency = Math.Clamp(availableBatches / Math.Max(0.01f, potentialBatchesFromLabor), 0f, 1.5f);
            CycleProgressDays = 0f;
            return LastWeeklyOutputUnits;
        }

        private static bool IsGuidedPolity(PolityState polity)
        {
            if (polity?.ActivePolicies == null) return false;
            for (int i = 0; i < polity.ActivePolicies.Count; i++)
            {
                if (polity.ActivePolicies[i].Identifier == "policy.village_tithes") return true;
            }
            return false;
        }

        private static string GetMissingInputLabel(CommodityType commodity) => commodity switch
        {
            CommodityType.GrainEmmerWheat => "MissingInput:GrainEmmerWheat",
            CommodityType.WheatFlour => "MissingInput:WheatFlour",
            CommodityType.FlaxFiber => "MissingInput:FlaxFiber",
            CommodityType.ClayRaw => "MissingInput:ClayRaw",
            CommodityType.PapyrusReeds => "MissingInput:PapyrusReeds",
            CommodityType.CedarTimber => "MissingInput:CedarTimber",
            CommodityType.CopperOre => "MissingInput:CopperOre",
            CommodityType.LimestoneFlux => "MissingInput:LimestoneFlux",
            CommodityType.LivestockSheep => "MissingInput:LivestockSheep",
            _ => "MissingRawMaterials"
        };
    }
}
