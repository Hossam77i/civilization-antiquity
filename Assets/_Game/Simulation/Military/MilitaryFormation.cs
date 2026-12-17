using System;

namespace Game.Simulation.Military
{
    public enum FormationType : byte
    {
        SpearmenInfantry = 0,
        ArcherSkirmishers = 1,
        ChariotBrigade = 2,
        RoyalGuardRetinue = 3
    }

    /// <summary>
    /// Discrete military unit formation.
    /// Military strength emerges from real human capital, officer leadership, training readiness,
    /// weapon equipment produced by workshops, morale, cohesion, and logistics.
    /// </summary>
    public sealed class MilitaryFormation
    {
        public uint FormationId { get; init; }
        public uint KingdomId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; init; }
        public FormationType FormationType { get; init; }
        public MilitaryBranch Branch { get; set; }

        // Command Structure
        public uint AssignedCommandNodeId { get; set; }

        // Human Capital Roster
        public uint RecruitsCount { get; set; }
        public uint TrainedSoldiersCount { get; set; }
        public uint VeteransCount { get; set; }
        public float OfficerSkillFactor { get; set; } // 1.0 = baseline, 2.0 = master strategist
        public float TrainingReadiness { get; set; }  // 0.0 to 1.0
        public float TechnologyCombatBonus { get; set; } // Additive fractional bonus from military techs (0.0+)

        // Equipment Armory
        public uint EquippedWeaponsCount { get; set; }
        public uint EquippedChariotsCount { get; set; }

        // Tactical & Physical Condition
        public float Morale { get; set; }             // 0.0 to 1.0
        public float Fatigue { get; set; }            // 0.0 (fresh) to 1.0 (exhausted)
        public float Cohesion { get; set; }           // 0.0 (shattered) to 1.0 (tight formation)
        public uint CasualtiesHistory { get; set; }

        // Logistical Supply Status
        public MilitarySupplyStatus Supply { get; set; }

        public uint TotalHeadcount => RecruitsCount + TrainedSoldiersCount + VeteransCount;

        public MilitaryFormation(
            uint formationId,
            uint kingdomId,
            uint settlementId,
            string name,
            FormationType type,
            uint recruits,
            uint trainedSoldiers,
            uint veterans,
            float officerSkill = 1.0f)
        {
            FormationId = formationId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            FormationType = type;
            Branch = MapTypeToBranch(type);
            AssignedCommandNodeId = 0;
            RecruitsCount = recruits;
            TrainedSoldiersCount = trainedSoldiers;
            VeteransCount = veterans;
            OfficerSkillFactor = Math.Max(0.5f, officerSkill);
            TrainingReadiness = 0.50f;
            EquippedWeaponsCount = 0;
            EquippedChariotsCount = 0;

            Morale = 0.85f;
            Fatigue = 0.05f;
            Cohesion = 0.90f;
            CasualtiesHistory = 0;
            Supply = new MilitarySupplyStatus();
        }

        private static MilitaryBranch MapTypeToBranch(FormationType type)
        {
            return type switch
            {
                FormationType.SpearmenInfantry => MilitaryBranch.Infantry,
                FormationType.ArcherSkirmishers => MilitaryBranch.Archers,
                FormationType.ChariotBrigade => MilitaryBranch.Chariotry,
                FormationType.RoyalGuardRetinue => MilitaryBranch.Guards,
                _ => MilitaryBranch.Infantry
            };
        }

        /// <summary>
        /// Executes weekly military drill.
        /// Promotes recruits into trained soldiers and calculates composite combat power.
        /// </summary>
        public void ExecuteWeeklyDrill()
        {
            if (RecruitsCount > 0)
            {
                // Officer skill accelerates recruit training
                uint promoted = (uint)Math.Min(RecruitsCount, Math.Max(1, (int)(RecruitsCount * 0.10f * OfficerSkillFactor)));
                RecruitsCount -= promoted;
                TrainedSoldiersCount += promoted;
            }

            // Equipment ratio check (e.g. Bronze weapons)
            float equipmentRatio = TotalHeadcount > 0 
                ? Math.Clamp((float)EquippedWeaponsCount / TotalHeadcount, 0f, 1f) 
                : 0f;

            // Readiness converges towards equipment and officer quality
            float targetReadiness = (0.40f * equipmentRatio) + (0.40f * Math.Min(1.0f, OfficerSkillFactor / 2f)) + (0.20f * (VeteransCount > 0 ? 1f : 0.5f));
            TrainingReadiness = (float)Math.Round((TrainingReadiness * 0.80f) + (targetReadiness * 0.20f), 3);

            // Rest recovers fatigue during regular drills
            RestAndReplenish(0.15f);
        }

        /// <summary>
        /// Calculates effective composite combat power.
        /// Unarmed recruits have near-zero combat power; trained, equipped veterans dominate.
        /// Fatigue, morale, and unit cohesion directly scale effectiveness.
        /// </summary>
        public float CalculateEffectiveCombatPower()
        {
            if (TotalHeadcount == 0) return 0f;

            float rawManpower = (RecruitsCount * 0.20f) + (TrainedSoldiersCount * 1.0f) + (VeteransCount * 2.5f);
            float equipmentMultiplier = (0.20f + 0.80f * ((float)EquippedWeaponsCount / TotalHeadcount));

            // Chariotry bonus if chariots equipped
            if (Branch == MilitaryBranch.Chariotry && EquippedChariotsCount > 0)
            {
                float chariotRatio = Math.Clamp((float)EquippedChariotsCount / (TotalHeadcount / 2f), 0.2f, 1.5f);
                equipmentMultiplier *= (0.8f + (0.6f * chariotRatio));
            }

            float fatigueModifier = Math.Max(0.20f, 1.0f - (Fatigue * 0.70f));
            float moraleModifier = Math.Max(0.10f, Morale);
            float cohesionModifier = Math.Max(0.20f, Cohesion);

            float power = rawManpower * equipmentMultiplier * TrainingReadiness * OfficerSkillFactor * (1.0f + Math.Max(0f, TechnologyCombatBonus)) * fatigueModifier * moraleModifier * cohesionModifier;
            return (float)Math.Round(power, 1);
        }

        /// <summary>
        /// Applies casualties causally: absorbs losses first from recruits, then trained soldiers, then veterans.
        /// Inflicts morale loss and cohesion disruption proportional to casualty percentage.
        /// </summary>
        public uint ApplyCasualties(uint count)
        {
            if (count == 0 || TotalHeadcount == 0) return 0;

            uint initialHeadcount = TotalHeadcount;
            uint actualCasualties = 0;

            // Recruits take first brunt
            uint recruitLoss = Math.Min(RecruitsCount, count);
            RecruitsCount -= recruitLoss;
            actualCasualties += recruitLoss;
            uint remaining = count - recruitLoss;

            // Trained soldiers next
            if (remaining > 0)
            {
                uint trainedLoss = Math.Min(TrainedSoldiersCount, remaining);
                TrainedSoldiersCount -= trainedLoss;
                actualCasualties += trainedLoss;
                remaining -= trainedLoss;
            }

            // Veterans last
            if (remaining > 0)
            {
                uint vetLoss = Math.Min(VeteransCount, remaining);
                VeteransCount -= vetLoss;
                actualCasualties += vetLoss;
            }

            CasualtiesHistory += actualCasualties;

            // Weapons damaged or dropped by fallen soldiers
            uint weaponsLost = (uint)Math.Min(EquippedWeaponsCount, actualCasualties);
            EquippedWeaponsCount -= weaponsLost;

            // Morale & Cohesion shock
            float lossPercentage = (float)actualCasualties / initialHeadcount;
            Morale = Math.Max(0.05f, (float)Math.Round(Morale - (lossPercentage * 1.2f), 3));
            Cohesion = Math.Max(0.10f, (float)Math.Round(Cohesion - (lossPercentage * 1.5f), 3));

            return actualCasualties;
        }

        public void ApplyBattleFatigue(float fatigueAmount)
        {
            Fatigue = Math.Min(1.0f, (float)Math.Round(Fatigue + fatigueAmount, 3));
        }

        public void RestAndReplenish(float restAmount)
        {
            Fatigue = Math.Max(0.0f, (float)Math.Round(Fatigue - restAmount, 3));
            Morale = Math.Min(1.0f, (float)Math.Round(Morale + (restAmount * 0.20f), 3));
            Cohesion = Math.Min(1.0f, (float)Math.Round(Cohesion + (restAmount * 0.25f), 3));
        }
    }
}
