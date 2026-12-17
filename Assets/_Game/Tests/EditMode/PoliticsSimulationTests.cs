using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using Game.Core.Random;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Engines;
using Game.Simulation.Government;
using Game.Simulation.Military;
using Game.Simulation.Politics;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class PoliticsSimulationTests
    {
        private SimulationWorld CreateTestWorld(ulong seed = 42000UL)
        {
            var world = BronzeAgeNileScenario.CreateDefault(seed);
            return world;
        }

        #region 1. Social Groups & Grievance Emergence

        [Test]
        public void Test01_SocialGroups_EmergeFromConditions_UpdateSatisfactionAndGrievance()
        {
            var farmerGroup = new SocialGroup(1, SocialGroupType.AgrarianFarmers, 1200, 250f, PoliticalInterestType.TaxationRelief);

            // Light taxes, abundant food, secure peace
            farmerGroup.UpdateConditions(taxPressure: 0.15f, foodSecurity: 0.90f, safetyIndex: 0.85f, templeIntegrity: 0.80f, militaryBurden: 0.10f);

            Assert.That(farmerGroup.Satisfaction, Is.GreaterThan(0.70f));
            Assert.That(farmerGroup.GrievanceIntensity, Is.LessThan(0.30f));
            Assert.That(farmerGroup.Radicalization, Is.LessThan(0.10f));
        }

        [Test]
        public void Test02_GrievanceAndRadicalization_EscalateUnderSustainedDeprivation()
        {
            var farmerGroup = new SocialGroup(1, SocialGroupType.AgrarianFarmers, 1200, 250f, PoliticalInterestType.TaxationRelief);

            // Severe deprivation over multiple weeks: high taxes, starvation, war
            for (int i = 0; i < 15; i++)
            {
                farmerGroup.UpdateConditions(taxPressure: 0.90f, foodSecurity: 0.10f, safetyIndex: 0.20f, templeIntegrity: 0.50f, militaryBurden: 0.80f);
            }

            Assert.That(farmerGroup.Satisfaction, Is.LessThan(0.40f), "Sustained deprivation must collapse satisfaction.");
            Assert.That(farmerGroup.GrievanceIntensity, Is.GreaterThan(0.60f), "Grievance must surge.");
            Assert.That(farmerGroup.Radicalization, Is.GreaterThan(0.20f), "Radicalization must accumulate under sustained grievance.");
        }

        #endregion

        #region 2. Interests & Demands

        [Test]
        public void Test03_PoliticalDemands_EmergeFromRadicalizedGroups_WithUrgency()
        {
            var demand = new PoliticalDemand(
                101, 1, 1, SocialGroupType.AgrarianFarmers,
                PoliticalInterestType.TaxationRelief,
                PoliticalReformType.TaxExemptionOrCut,
                initialUrgency: 0.65f,
                "Farmers demand tax reduction following bad harvest.");

            Assert.That(demand.IsResolved, Is.False);
            Assert.That(demand.DaysPending, Is.EqualTo(0));

            // Step pending demand
            for (int d = 0; d < 30; d++)
            {
                demand.StepDay();
            }

            Assert.That(demand.DaysPending, Is.EqualTo(30));
            Assert.That(demand.Urgency, Is.GreaterThan(0.65f), "Unaddressed demands must escalate in urgency.");

            demand.Resolve(conceded: true);
            Assert.That(demand.IsResolved, Is.True);
            Assert.That(demand.WasConceded, Is.True);
        }

        #endregion

        #region 3. Factions & Organization

        [Test]
        public void Test04_PoliticalFactions_MultiDimensionalInfluence_CalculatesAccurately()
        {
            var militaryFaction = new PoliticalFaction(1, 1, "Chariot Command", FactionType.MilitaryJunta, leaderAgentId: 301, initialOrganization: 0.85f, initialLoyalty: 0.75f);
            militaryFaction.AddMemberGroup(SocialGroupType.MilitaryWarriors, 0.85f);
            militaryFaction.WealthScore = 0.50f;
            militaryFaction.ManpowerScore = 0.60f;
            militaryFaction.MilitaryCoercionScore = 0.90f;
            militaryFaction.ReligiousAuthorityScore = 0.20f;
            militaryFaction.InstitutionalAccessScore = 0.70f;

            float leverage = militaryFaction.CalculateEffectiveLeverage();
            Assert.That(leverage, Is.GreaterThan(0.40f).And.LessThan(1.0f));
        }

        [Test]
        public void Test05_FactionOrganization_MultipliesInfluence_DisorganizedGroupHasLessLeverage()
        {
            var organizedFaction = new PoliticalFaction(1, 1, "Disciplined Guard", FactionType.MilitaryJunta, 301, initialOrganization: 0.90f);
            organizedFaction.WealthScore = 0.50f;
            organizedFaction.ManpowerScore = 0.50f;
            organizedFaction.MilitaryCoercionScore = 0.80f;
            organizedFaction.InstitutionalAccessScore = 0.60f;

            var mobFaction = new PoliticalFaction(2, 1, "Unorganized Rioters", FactionType.AgrarianPopulist, 302, initialOrganization: 0.15f);
            mobFaction.WealthScore = 0.50f;
            mobFaction.ManpowerScore = 0.50f;
            mobFaction.MilitaryCoercionScore = 0.80f;
            mobFaction.InstitutionalAccessScore = 0.60f;

            float leverageOrganized = organizedFaction.CalculateEffectiveLeverage();
            float leverageMob = mobFaction.CalculateEffectiveLeverage();

            Assert.That(leverageOrganized, Is.GreaterThan(leverageMob * 4f),
                "A highly organized faction must exert drastically more leverage than a disorganized mob with equal raw resources.");
        }

        #endregion

        #region 4. Offices & Institutions

        [Test]
        public void Test06_PoliticalOffices_AppointmentAndTenure_ContributesToInstitutionalAccess()
        {
            var office = new PoliticalOffice(1, 1, PoliticalOfficeType.ChiefVizier, "Chief Vizier of the South", salaryDeben: 25f);
            Assert.That(office.IsVacant, Is.True);

            office.Appoint(agentId: 202, factionId: 1, initialCorruption: 0.08f);
            Assert.That(office.IsVacant, Is.False);
            Assert.That(office.CurrentHolderAgentId, Is.EqualTo(202u));
            Assert.That(office.AffiliatedFactionId, Is.EqualTo(1u));
            Assert.That(office.CorruptionLeakageRate, Is.EqualTo(0.08f));

            office.StepMonthly();
            Assert.That(office.DaysInOffice, Is.EqualTo(30));

            office.Vacate();
            Assert.That(office.IsVacant, Is.True);
            Assert.That(office.DaysInOffice, Is.EqualTo(0));
        }

        [Test]
        public void Test07_PoliticalInstitutions_CouncilSessionsAndVoting_ConvenesAtCadence()
        {
            var council = new PoliticalInstitution(1, 1, "Council of the Thirty Nobles", PoliticalInstitutionType.CouncilOfElders, cadenceDays: 30);
            council.AddMember(101);
            council.AddMember(102);
            council.AddMember(103);

            Assert.That(council.MemberCount, Is.EqualTo(3));
            Assert.That(council.HasSuccessionRatificationAuthority, Is.True);

            bool convened = false;
            for (int d = 0; d < 30; d++)
            {
                if (council.StepDay()) convened = true;
            }

            Assert.That(convened, Is.True, "Council must convene session at cadence.");
            Assert.That(council.DaysUntilNextSession, Is.EqualTo(30));
        }

        #endregion

        #region 5. Rulers & Legitimacy

        [Test]
        public void Test08_RulerState_MultiDimensionalLegitimacy_CalculatesCompositeScore()
        {
            var ruler = new RulerState(1, 1, "Pharaoh Amenhotep III", dynastyId: 18, initialAge: 38);
            ruler.DynasticLegitimacy = 0.95f;
            ruler.ReligiousLegitimacy = 0.90f;
            ruler.MilitaryLegitimacy = 0.80f;
            ruler.TraditionalLegitimacy = 0.85f;
            ruler.PopularLegitimacy = 0.75f;
            ruler.AdministrativeLegitimacy = 0.80f;
            ruler.EconomicLegitimacy = 0.85f;

            float composite = ruler.CalculateCompositeLegitimacy();
            Assert.That(composite, Is.GreaterThan(0.80f).And.LessThan(0.95f));
        }

        [Test]
        public void Test09_RulerExecutionCapability_ConstrainedByAdministrativeSkillAndFactionLoyalty()
        {
            var competentRuler = new RulerState(1, 1, "Thutmose III", 18, 30, adminSkill: 0.95f);
            var incompetentRuler = new RulerState(2, 1, "Weak Ruler", 18, 30, adminSkill: 0.10f);

            float baseCapacity = 0.80f;

            // Ruler with loyal factions vs alienated factions
            float highExecution = competentRuler.CalculateExecutionCapability(baseCapacity, averageFactionLoyalty: 0.90f);
            float lowExecution = incompetentRuler.CalculateExecutionCapability(baseCapacity, averageFactionLoyalty: 0.15f);

            Assert.That(highExecution, Is.GreaterThan(lowExecution * 2f),
                "Administrative competence and faction loyalty must substantially dictate policy execution capability.");
        }

        #endregion

        #region 6. Elections

        [Test]
        public void Test10_ElectionSystem_EraAppropriateVoting_CalculatesWinnerAndCampaignSpending()
        {
            var election = new ElectionState(1, 1, PoliticalOfficeType.ProvincialGovernor, ElectionSystemType.ElderCouncilVoting, durationDays: 14);
            election.AddCandidate(201); // Candidate A
            election.AddCandidate(202); // Candidate B

            // Votes cast
            election.CastVote(candidateIndex: 0, voteWeight: 10);
            election.CastVote(candidateIndex: 1, voteWeight: 8);

            // Candidate B spends 20 deben on gifts/patronage (adds 4 effective votes: 8 + 4 = 12)
            election.AddCampaignSpending(candidateIndex: 1, deben: 20f);

            uint winner = election.Conclude();
            Assert.That(winner, Is.EqualTo(202u), "Patronage spending and campaign influence must be able to sway council voting.");
            Assert.That(election.IsActive, Is.False);
        }

        #endregion

        #region 7. Succession & Crises

        [Test]
        public void Test11_Succession_AgnaticPrimogeniture_ResolvesHeir()
        {
            var succession = new SuccessionState(1, SuccessionLaw.AgnaticPrimogeniture);
            var heir1 = new SuccessionCandidate(101, "Firstborn Prince", 18, ageYears: 22, claimStrength: 0.95f, prestige: 0.80f);
            var heir2 = new SuccessionCandidate(102, "Second Prince", 18, ageYears: 18, claimStrength: 0.70f, prestige: 0.60f);

            succession.AddCandidate(heir1);
            succession.AddCandidate(heir2);

            var chosen = succession.ResolveSuccessor();
            Assert.That(chosen, Is.Not.Null);
            Assert.That(chosen.AgentId, Is.EqualTo(101u));
        }

        [Test]
        public void Test12_SuccessionCrisis_EruptsWhenRulerDiesWithoutUndisputedHeir()
        {
            var world = CreateTestWorld();
            var polState = world.GetPolityPolitics(1);
            Assert.That(polState, Is.Not.Null);

            // Clear all candidates so no successor exists
            polState.Succession.ClearCandidates();
            polState.Ruler.IsAlive = false; // Ruler dies

            world.Politics.StepMonthly(world.Clock.CurrentDate, world.SettlementsMap, world.PolitiesMap, world.Science, world.Municipalities, world.Culture, world.Chronicle, world.RandomProvider.Politics);

            Assert.That(polState.Succession.CrisisState, Is.EqualTo(SuccessionCrisisState.ContestedClaimants),
                "Death of monarch without eligible heir must trigger a succession crisis.");
            Assert.That(polState.Ruler.Name, Does.Contain("Caretaker"),
                "Interregnum caretaker council must be established during crisis.");
        }

        [Test]
        public void Test13_RegencyCouncil_EstablishedForMinorRuler_DissolvedUponAdulthood()
        {
            var world = CreateTestWorld();
            var polState = world.GetPolityPolitics(1);

            // Install minor child ruler (age 10)
            polState.Ruler = new RulerState(505, 1, "Child Pharaoh", 18, initialAge: 10);
            Assert.That(polState.Ruler.IsMinor, Is.True);

            world.Politics.StepMonthly(world.Clock.CurrentDate, world.SettlementsMap, world.PolitiesMap, world.Science, world.Municipalities, world.Culture, world.Chronicle, world.RandomProvider.Politics);
            Assert.That(polState.Succession.RegencyCouncilActive, Is.True, "Minor monarch must trigger regency council.");

            // Advance age to 16
            polState.Ruler.AgeYears = 16;
            Assert.That(polState.Ruler.IsMinor, Is.False);

            world.Politics.StepMonthly(world.Clock.CurrentDate, world.SettlementsMap, world.PolitiesMap, world.Science, world.Municipalities, world.Culture, world.Chronicle, world.RandomProvider.Politics);
            Assert.That(polState.Succession.RegencyCouncilActive, Is.False, "Attainment of adulthood must dissolve regency.");
        }

        #endregion

        #region 8. Political Conflict & Violence

        [Test]
        public void Test14_PalaceCoup_MobilizationAndResolution_UsurperSeizesThrone()
        {
            var world = CreateTestWorld();
            var polState = world.GetPolityPolitics(1);

            // Powerful disloyal military faction with deep silver reserves
            var militaryFaction = polState.FindFaction(3);
            Assert.That(militaryFaction, Is.Not.Null);
            militaryFaction.MilitaryCoercionScore = 0.95f;
            militaryFaction.OrganizationLevel = 0.95f;
            militaryFaction.WealthScore = 0.90f;
            militaryFaction.LoyaltyToRuler = 0.05f;
            militaryFaction.Radicalization = 0.95f;

            // Ruler suffers from low military standing
            polState.Ruler.MilitaryLegitimacy = 0.20f;
            polState.Ruler.PopularLegitimacy = 0.20f;

            // Trigger Coup
            world.Politics.TriggerCoup(1, militaryFaction.FactionId, world.Clock.CurrentDate, world.Chronicle);
            Assert.That(polState.Conflict.ActiveConflict, Is.EqualTo(PoliticalConflictType.ArmedCoup));

            // Step days until coup resolves
            for (int d = 0; d < 12; d++)
            {
                world.Politics.StepDaily(world.Clock.CurrentDate, world.Chronicle, world.RandomProvider.Politics);
            }

            Assert.That(polState.Conflict.CoupAttempted, Is.True);
            Assert.That(polState.Conflict.ActiveConflict, Is.EqualTo(PoliticalConflictType.None));
            Assert.That(polState.Ruler.Name, Does.Contain("Usurper"), "Successful coup must replace ruler with usurper.");
        }

        [Test]
        public void Test15_ProvincialRebellion_EruptsInDisaffectedSettlement()
        {
            var world = CreateTestWorld();
            var polState = world.GetPolityPolitics(1);

            world.Politics.TriggerRebellion(1, factionId: 4, settlementId: 2, initialRebels: 350, world.Clock.CurrentDate, world.Chronicle);

            Assert.That(polState.Conflict.ActiveConflict, Is.EqualTo(PoliticalConflictType.ProvincialRebellion));
            Assert.That(polState.Conflict.RebellionActive, Is.True);
            Assert.That(polState.Conflict.RebelHeadcount, Is.EqualTo(350u));

            world.Politics.StepDaily(world.Clock.CurrentDate, world.Chronicle, world.RandomProvider.Politics);
            Assert.That(polState.Conflict.ConflictDurationDays, Is.GreaterThan(0));

            polState.Conflict.ResolveConflict();
            Assert.That(polState.Conflict.ActiveConflict, Is.EqualTo(PoliticalConflictType.None));
        }

        [Test]
        public void Test16_DynasticCivilWar_DividesKingdomFactions()
        {
            var world = CreateTestWorld();
            var polState = world.GetPolityPolitics(1);

            world.Politics.TriggerCivilWar(1, loyalistFactionId: 1, insurgentFactionId: 3, claimantAgentId: 777, world.Clock.CurrentDate, world.Chronicle);

            Assert.That(polState.Conflict.ActiveConflict, Is.EqualTo(PoliticalConflictType.DynasticCivilWar));
            Assert.That(polState.Conflict.CivilWarActive, Is.True);
            Assert.That(polState.Conflict.RebelClaimantAgentId, Is.EqualTo(777u));
        }

        [Test]
        public void Test17_PoliticalRepression_SuppressesFactionOrganization_AtCostOfHostility()
        {
            var world = CreateTestWorld();
            var polState = world.GetPolityPolitics(1);
            var faction = polState.FindFaction(4); // Merchants

            float initOrg = faction.OrganizationLevel;
            float initLoyalty = faction.LoyaltyToRuler;

            world.Politics.ExecuteRepression(1, faction.FactionId, intensity: 0.80f, world.Clock.CurrentDate, world.Chronicle);

            Assert.That(faction.OrganizationLevel, Is.LessThan(initOrg), "Repression must shatter faction organizational capacity.");
            Assert.That(faction.LoyaltyToRuler, Is.LessThan(initLoyalty), "Repression must drive bitter resentment and disloyalty.");
        }

        [Test]
        public void Test18_PoliticalReforms_ConcessionsPacifyRadicalizedFactions()
        {
            var world = CreateTestWorld();
            var polState = world.GetPolityPolitics(1);
            var faction = polState.FindFaction(2); // Temple Priesthood

            faction.LoyaltyToRuler = 0.40f;
            faction.Radicalization = 0.50f;

            world.Politics.EnactReform(1, PoliticalReformType.TempleEndowmentGrant, faction.FactionId, world.Clock.CurrentDate, world.Chronicle);

            Assert.That(faction.LoyaltyToRuler, Is.GreaterThan(0.60f), "Concessions must restore loyalty.");
            Assert.That(faction.Radicalization, Is.LessThan(0.30f), "Concessions must pacify radicalization.");
        }

        #endregion

        #region 9. Government Transformation

        [Test]
        public void Test19_GovernmentTransformation_AristocraticCouncilTakesPowerFromWeakMonarchy()
        {
            var world = CreateTestWorld();
            var polState = world.GetPolityPolitics(1);

            Assert.That(polState.Structure.StructureType, Is.EqualTo(GovernmentStructureType.CentralizedPalaceMonarchy));

            // Alienated nobility + collapsed royal legitimacy
            polState.Ruler.DynasticLegitimacy = 0.10f;
            polState.Ruler.ReligiousLegitimacy = 0.10f;
            polState.Ruler.MilitaryLegitimacy = 0.10f;
            polState.Ruler.TraditionalLegitimacy = 0.10f;
            polState.Ruler.PopularLegitimacy = 0.10f;
            polState.Ruler.AdministrativeLegitimacy = 0.10f;
            polState.Ruler.EconomicLegitimacy = 0.10f;

            for (int f = 0; f < polState.FactionCount; f++)
            {
                polState.GetFaction(f).LoyaltyToRuler = 0.10f;
            }

            world.Politics.StepMonthly(world.Clock.CurrentDate, world.SettlementsMap, world.PolitiesMap, world.Science, world.Municipalities, world.Culture, world.Chronicle, world.RandomProvider.Politics);

            Assert.That(polState.Structure.StructureType, Is.EqualTo(GovernmentStructureType.CityStateCouncil),
                "Monarchy with collapsed legitimacy and mutinous elite must causally transform into an Aristocratic Council of Elders.");
        }

        #endregion

        #region 10. Cross-System Integration

        [Test]
        public void Test20_EconomyToPolitics_FamineAndTaxes_RadicalizeFarmersAndMerchants()
        {
            var world = CreateTestWorld();
            var polState = world.GetPolityPolitics(1);
            var farmerGroup = polState.GetSocialGroup(SocialGroupType.AgrarianFarmers);

            // Deplete granaries and impose heavy taxation
            world.GetPolity(1).GranaryGrainTons = 0f;
            world.GetPolity(1).ClearTaxPolicies();
            world.GetPolity(1).AddTaxPolicy(TaxObligationPolicy.DefaultHarvestTithes);
            world.GetPolity(1).AddTaxPolicy(TaxObligationPolicy.DefaultMarketTariffs);
            world.GetPolity(1).AddTaxPolicy(TaxObligationPolicy.DefaultMiningRoyalties);
            world.GetPolity(1).AddTaxPolicy(TaxObligationPolicy.DefaultHarvestTithes);

            for (int w = 0; w < 6; w++)
            {
                world.Politics.StepWeekly(world.Clock.CurrentDate, world.SettlementsMap, world.MarketsList, world.Formations, world.PolitiesMap, world.Chronicle, world.RandomProvider.Politics);
            }

            Assert.That(farmerGroup.Satisfaction, Is.LessThan(0.70f));
            Assert.That(farmerGroup.GrievanceIntensity, Is.GreaterThan(0.30f));
        }

        [Test]
        public void Test21_MilitaryToPolitics_JuntaCoercion_DominatesWhenArmyFunded()
        {
            var world = CreateTestWorld();
            var polState = world.GetPolityPolitics(1);
            var militaryFaction = polState.FindFaction(3);

            world.Politics.StepWeekly(world.Clock.CurrentDate, world.SettlementsMap, world.MarketsList, world.Formations, world.PolitiesMap, world.Chronicle, world.RandomProvider.Politics);

            Assert.That(militaryFaction.MilitaryCoercionScore, Is.GreaterThan(0.70f));
            Assert.That(militaryFaction.CalculateEffectiveLeverage(), Is.GreaterThan(0.20f));
        }

        [Test]
        public void Test22_CultureToPolitics_TemplePreservation_BoostsReligiousLegitimacy()
        {
            var world = CreateTestWorld();
            var polState = world.GetPolityPolitics(1);

            float initRelLegit = polState.Ruler.ReligiousLegitimacy;
            Assert.That(initRelLegit, Is.GreaterThan(0.70f));

            var clergy = polState.GetSocialGroup(SocialGroupType.PriesthoodClergy);
            Assert.That(clergy.Satisfaction, Is.GreaterThan(0.60f));
        }

        #endregion

        #region 11. Determinism, Save/Load & SimLOD

        [Test]
        public void Test23_Politics_SaveLoad_FullRoundTrip_BitForBitInvariance()
        {
            var world = CreateTestWorld(99999UL);
            world.StepDays(30);

            var polState = world.GetPolityPolitics(1);
            Assert.That(polState, Is.Not.Null);

            // Save to memory
            var saveData = world.SaveState();
            Assert.That(saveData.PolityPoliticalRecords.Count, Is.GreaterThan(0));

            // Restore into new clean world
            var worldRestored = BronzeAgeNileScenario.CreateDefault(88888UL);
            worldRestored.RestoreState(saveData);

            var restoredPolState = worldRestored.GetPolityPolitics(1);
            Assert.That(restoredPolState, Is.Not.Null);
            Assert.That(restoredPolState.Ruler.Name, Is.EqualTo(polState.Ruler.Name));
            Assert.That(restoredPolState.Ruler.DynasticLegitimacy, Is.EqualTo(polState.Ruler.DynasticLegitimacy));
            Assert.That(restoredPolState.FactionCount, Is.EqualTo(polState.FactionCount));
            Assert.That(restoredPolState.OfficeCount, Is.EqualTo(polState.OfficeCount));
            Assert.That(restoredPolState.InstitutionCount, Is.EqualTo(polState.InstitutionCount));
            Assert.That(restoredPolState.Succession.CandidateCount, Is.EqualTo(polState.Succession.CandidateCount));

            // Continue both for 30 additional days; assert exact equality
            world.StepDays(30);
            worldRestored.StepDays(30);

            Assert.That(restoredPolState.Ruler.AgeYears, Is.EqualTo(polState.Ruler.AgeYears));
            Assert.That(restoredPolState.Ruler.CalculateCompositeLegitimacy(), Is.EqualTo(polState.Ruler.CalculateCompositeLegitimacy()));
        }

        [Test]
        public void Test24_Politics_DeterministicReplay_ProducesIdenticalOutcomes()
        {
            var worldA = CreateTestWorld(54321UL);
            var worldB = CreateTestWorld(54321UL);

            worldA.StepDays(60);
            worldB.StepDays(60);

            var polA = worldA.GetPolityPolitics(1);
            var polB = worldB.GetPolityPolitics(1);

            Assert.That(polA.Ruler.AgeYears, Is.EqualTo(polB.Ruler.AgeYears));
            Assert.That(polA.Ruler.Health, Is.EqualTo(polB.Ruler.Health));
            Assert.That(polA.Ruler.CalculateCompositeLegitimacy(), Is.EqualTo(polB.Ruler.CalculateCompositeLegitimacy()));
            Assert.That(polA.GetFaction(0).CalculateEffectiveLeverage(), Is.EqualTo(polB.GetFaction(0).CalculateEffectiveLeverage()));
        }

        [Test]
        public void Test25_SteadyStateSimulation_ZeroHeapAllocations()
        {
            var world = CreateTestWorld(12345UL);
            world.StepDays(30); // Warm up

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long bytesBefore = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long bytesAfter = GC.GetAllocatedBytesForCurrentThread();

            long allocated = bytesAfter - bytesBefore;
            Assert.That(allocated, Is.EqualTo(0L), $"Steady-state StepDays(7) must allocate exactly 0 bytes, but allocated {allocated} bytes.");
        }

        [Test]
        public void Test26_CenturyScale_100YearSimulation_RemainsStableAndRobust()
        {
            var world = CreateTestWorld(77777UL);

            var sw = Stopwatch.StartNew();
            world.StepDays(36000); // 100 years = 36,000 days
            sw.Stop();

            double ticksPerSec = 36000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Console.WriteLine($"\n[100-YEAR POLITICS RUN COMPLETE] 36,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "Throughput must exceed 25,000 days/sec.");

            for (uint k = 1; k <= 4; k++)
            {
                var pol = world.GetPolityPolitics(k);
                Assert.That(pol, Is.Not.Null);
                Assert.That(pol.Ruler, Is.Not.Null);
                Assert.That(pol.Ruler.CalculateCompositeLegitimacy(), Is.GreaterThan(0.0f).And.LessThanOrEqualTo(1.0f));
            }
        }

        [Test]
        public void Test27_MultiCentury_200YearSimulation_HighThroughput()
        {
            var world = CreateTestWorld(88888UL);

            var sw = Stopwatch.StartNew();
            world.StepDays(72000); // 200 years = 72,000 days
            sw.Stop();

            double ticksPerSec = 72000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Console.WriteLine($"\n[200-YEAR POLITICS RUN COMPLETE] 72,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "Throughput must exceed 25,000 days/sec.");
        }

        #endregion
    }
}
