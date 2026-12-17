using System;
using System.Collections.Generic;
using Game.Gameplay.Content;
using Game.Gameplay.Decisions;
using Game.Gameplay.Objectives;
using Game.Gameplay.Saves;
using Game.Gameplay.Scenarios;
using Game.Gameplay.Tutorial;
using Game.Presentation.Commands;
using Game.Presentation.Notifications;
using Game.Presentation.World;
using Game.Runtime;
using Game.Simulation.World;
using Game.Time;

namespace Game.Gameplay.Campaign
{
    /// <summary>
    /// Master gameplay lifecycle coordinator orchestrating:
    /// Menu -> Scenario Selection -> Active Campaign -> Decisions -> Objectives -> Victory/Defeat -> Summary.
    /// Operates strictly as a presentation/gameplay layer driving simulation through validated commands.
    /// </summary>
    public sealed class CampaignLifecycleCoordinator
    {
        public PlayerCampaignState CampaignState { get; } = new();
        public CampaignObjectiveEngine ObjectiveEngine { get; } = new();
        public ScenarioRegistry Scenarios => ScenarioRegistry.Instance;
        public TutorialProgressionSystem Tutorial { get; } = new();
        public PlayerDecisionQueue Decisions { get; } = new();
        public EnhancedSaveLoadManager SaveManager { get; } = new();
        public HistoricalEventEngine Events { get; } = new();
        public ContentRegistry Content => ContentRegistry.Instance;

        private SimulationWorld _activeWorld;

        public bool HasActiveCampaign => CampaignState != null && CampaignState.IsActive;

        public bool EnableAutosave { get; set; } = true;

        public event Action<PlayerCampaignState> OnCampaignStarted;
        public event Action<PlayerCampaignState> OnCampaignConcluded;
        public event Action<CampaignObjective> OnObjectiveCompleted;
        public event Action<string> OnMilestoneReached;

        public void StartNewCampaign(
            string scenarioId,
            CampaignDifficulty difficulty,
            SimulationWorld world,
            CivilizationPresentationRoot presentation)
        {
            _activeWorld = world;
            var scenario = Scenarios.GetScenario(scenarioId);
            CampaignState.InitializeFromScenario(scenario, difficulty);
            Tutorial.Reset();
            Decisions.Clear();
            Events.Reset();

            Events.OnHistoricalEventTriggered -= OnHistoricalEventTriggeredHandler;
            Events.OnHistoricalEventTriggered += OnHistoricalEventTriggeredHandler;

            if (world != null)
            {
                WorldActorGenerator.InitializeWorldActors(world, Content, CampaignState.PlayerKingdomId);
            }

            // Trigger scenario start autosave
            if (EnableAutosave && world != null && presentation != null)
            {
                SaveManager.SaveCampaign(world, presentation, CampaignState, SaveSlotType.Autosave);
            }

            OnCampaignStarted?.Invoke(CampaignState);
        }

        private void OnHistoricalEventTriggeredHandler(HistoricalEventDefinition evt)
        {
            if (_activeWorld != null)
            {
                HandleHistoricalEvent(evt, _activeWorld);
            }
        }

        public void PauseCampaign()
        {
            if (CampaignState.Status == CampaignLifecycleStatus.Active)
            {
                CampaignState.Status = CampaignLifecycleStatus.Paused;
            }
        }

        public void ResumeCampaign()
        {
            if (CampaignState.Status == CampaignLifecycleStatus.Paused)
            {
                CampaignState.Status = CampaignLifecycleStatus.Active;
            }
        }

        /// <summary>
        /// Daily gameplay update stepped by CivilizationPresentationRoot.Time.
        /// Strictly zero managed heap allocations in steady-state execution.
        /// </summary>
        public void OnDayStepped(SimulationWorld world, CivilizationPresentationRoot presentation, HistoricalDate newDate)
        {
            if (!CampaignState.IsActive || world == null) return;

            CampaignState.CurrentDate = newDate;
            CampaignState.ElapsedDays++;

            // Monthly evaluation (Day 1 of each month)
            if (newDate.Day == 1)
            {
                EvaluateMonthly(world, presentation, newDate);
            }
        }

        private void EvaluateMonthly(SimulationWorld world, CivilizationPresentationRoot presentation, HistoricalDate newDate)
        {
            // Track prior objective completion status
            for (int i = 0; i < CampaignState.Objectives.Count; i++)
            {
                var obj = CampaignState.Objectives[i];
                var priorStatus = obj.Status;

                // Evaluate
                obj.Evaluate(world, CampaignState.PlayerKingdomId);

                if (priorStatus != ObjectiveStatus.Completed && obj.Status == ObjectiveStatus.Completed)
                {
                    OnObjectiveCompleted?.Invoke(obj);
                    CampaignState.RecordMilestone($"Objective Completed: {obj.Title}");
                    OnMilestoneReached?.Invoke(obj.Title);
                }
            }

            // Evaluate victory / defeat state
            var priorLifecycle = CampaignState.Status;
            ObjectiveEngine.EvaluateCampaign(CampaignState, world);

            if (priorLifecycle == CampaignLifecycleStatus.Active && CampaignState.IsConcluded)
            {
                OnCampaignConcluded?.Invoke(CampaignState);

                if (EnableAutosave && presentation != null)
                {
                    SaveManager.SaveCampaign(world, presentation, CampaignState, SaveSlotType.Autosave);
                }
            }

            // Evaluate Historical Condition Events
            Events.StepMonthly(world, Content, CampaignState.PlayerKingdomId);

            // Annual autosave (Month 1, Day 1)
            if (newDate.Month == 1 && EnableAutosave && presentation != null && CampaignState.IsActive)
            {
                SaveManager.SaveCampaign(world, presentation, CampaignState, SaveSlotType.Autosave);
            }
        }

        public void TriggerInaugurationDecision(SimulationWorld world, uint kingdomId)
        {
            if (world == null) return;
            var polity = world.GetPolity(kingdomId);
            uint capitalId = polity?.CapitalSettlementId ?? 1;
            var currentDate = world.Clock.CurrentDate;

            var choices = new List<DecisionChoice>
            {
                new DecisionChoice
                {
                    ChoiceIndex = 0,
                    Title = "Disburse Grain to Citizens (50T)",
                    Description = "Release emergency grain reserves to feed basin families and reduce bazaar prices.",
                    KnownEffects = "Public Discontent -10%, Dynastic Legitimacy +5%.",
                    EstimatedRisks = "Consumes 50 tons of royal granary stock.",
                    GrainCostTons = 50f,
                    CommandToExecute = new EmergencyGrainReleaseCommand(
                        1001, kingdomId, kingdomId, currentDate, capitalId, 50f)
                },
                new DecisionChoice
                {
                    ChoiceIndex = 1,
                    Title = "Dredge Basin Irrigation Canals (100S)",
                    Description = "Mobilize corvée work crews to clear Nile silt feeder canals around the capital.",
                    KnownEffects = "Canal ditch network established; Parcel fertility and moisture retention boosted.",
                    EstimatedRisks = "Treasury expenditure of 100 Silver Deben.",
                    SilverCostDeben = 100f,
                    CommandToExecute = new AuthorizeIrrigationCanalCommand(
                        1002, kingdomId, kingdomId, currentDate, capitalId, 100f)
                },
                new DecisionChoice
                {
                    ChoiceIndex = 2,
                    Title = "Recruit 25 Theban Vanguard Soldiers (100S)",
                    Description = "Enroll and equip 25 shock infantry warriors with bronze khopesh swords.",
                    KnownEffects = "Garrison strength +25 warriors; Frontier deterrence increased.",
                    EstimatedRisks = "Treasury recruitment bonus of 100 Silver Deben.",
                    SilverCostDeben = 100f,
                    CommandToExecute = new RecruitSoldiersCommand(
                        1003, kingdomId, kingdomId, currentDate, 1, 25)
                }
            };

            Decisions.EnqueueDecision(
                "Pharaonic Inauguration: Crown Priority",
                "As Pharaoh ascends the Golden Throne at Thebes, the Vizier and Nomarchs request the royal will: which pillar of the Two Lands shall receive the crown's initial investment?",
                NotificationSeverity.Informational,
                choices);
        }

        public void TriggerDroughtReliefDecision(SimulationWorld world, uint settlementId)
        {
            var choices = new List<DecisionChoice>
            {
                new DecisionChoice
                {
                    ChoiceIndex = 0,
                    Title = "Release Royal Granary Stores",
                    Description = "Open palace reserve grain to distribute emergency rations to citizens.",
                    KnownEffects = "Reduces royal grain stores; prevents malnutrition and mortality.",
                    EstimatedRisks = "Leaves lower reserves for future crop failures.",
                    GrainCostTons = 100f
                },
                new DecisionChoice
                {
                    ChoiceIndex = 1,
                    Title = "Conserve Grain for the Palace",
                    Description = "Maintain strict granary reserves; let local bazaars adjust prices.",
                    KnownEffects = "Preserves royal granary tons; reduces palace expenditures.",
                    EstimatedRisks = "High public discontent; risk of starvation and riots."
                }
            };

            Decisions.EnqueueDecision(
                "Nile Basin Drought Relief",
                "Low seasonal inundation has constrained crop yields. Local elders in the settlement appeal for royal aid.",
                NotificationSeverity.Critical,
                choices);
        }

        public void HandleHistoricalEvent(HistoricalEventDefinition evt, SimulationWorld world)
        {
            if (evt == null || world == null) return;

            var polity = world.GetPolity(CampaignState.PlayerKingdomId);
            uint capitalId = polity?.CapitalSettlementId ?? 1;
            var currentDate = world.Clock.CurrentDate;

            List<DecisionChoice> choices;

            switch (evt.EventId)
            {
                case "EVENT_LOW_NILE_FLOOD":
                case "EVENT_NILOMETER_DROUGHT_CRISIS":
                    choices = new List<DecisionChoice>
                    {
                        new DecisionChoice
                        {
                            ChoiceIndex = 0,
                            Title = "Open Pharaonic Granaries (50T Grain)",
                            Description = "Release emergency grain reserves to feed basin farmers and lower bazaar prices.",
                            KnownEffects = "Public Discontent -15%, Sovereign Legitimacy +10%.",
                            EstimatedRisks = "Consumes 50 tons of royal grain reserve.",
                            GrainCostTons = 50f,
                            CommandToExecute = new EmergencyGrainReleaseCommand(
                                1001, CampaignState.PlayerKingdomId, CampaignState.PlayerKingdomId, currentDate, capitalId, 50f)
                        },
                        new DecisionChoice
                        {
                            ChoiceIndex = 1,
                            Title = "Sponsor Emergency Canal Dredging (150 Deben)",
                            Description = "Fund corvée canal work crews to clear feeder dikes and divert deep river currents.",
                            KnownEffects = "Expands irrigation access, preserves future crop harvests.",
                            EstimatedRisks = "Treasury expense of 150 silver deben.",
                            SilverCostDeben = 150f,
                            CommandToExecute = new AuthorizeIrrigationCanalCommand(
                                1002, CampaignState.PlayerKingdomId, CampaignState.PlayerKingdomId, currentDate, capitalId, 150f)
                        },
                        new DecisionChoice
                        {
                            ChoiceIndex = 2,
                            Title = "Enforce Strict Granary Rationing",
                            Description = "Conserve the royal storehouses for the palace; let market spot prices ration food.",
                            KnownEffects = "Zero treasury or grain expenditure.",
                            EstimatedRisks = "Public Discontent +20%, Sovereign Legitimacy -10%."
                        }
                    };
                    break;

                case "EVENT_LIBU_WESTERN_RAID":
                    choices = new List<DecisionChoice>
                    {
                        new DecisionChoice
                        {
                            ChoiceIndex = 0,
                            Title = "Mobilize Western Frontier Garrison (100 Deben)",
                            Description = "Equip spearmen and composite archers to patrol the Canopic Delta marshes.",
                            KnownEffects = "Frontier stability restored, Libu clans deterred.",
                            EstimatedRisks = "Treasury cost 100 deben.",
                            SilverCostDeben = 100f,
                            CommandToExecute = new RecruitSoldiersCommand(
                                1003, CampaignState.PlayerKingdomId, CampaignState.PlayerKingdomId, currentDate, 1, 50)
                        },
                        new DecisionChoice
                        {
                            ChoiceIndex = 1,
                            Title = "Tribute Grain Treaty to Libu Sheikhs (30T Grain)",
                            Description = "Negotiate safe passage and peaceful grazing rights in exchange for emergency grain allotments.",
                            KnownEffects = "Averts conflict without military casualties.",
                            EstimatedRisks = "Loss of 30 tons grain.",
                            GrainCostTons = 30f,
                            CommandToExecute = new EmergencyGrainReleaseCommand(
                                1004, CampaignState.PlayerKingdomId, CampaignState.PlayerKingdomId, currentDate, capitalId, 30f)
                        },
                        new DecisionChoice
                        {
                            ChoiceIndex = 2,
                            Title = "Fortify Delta Gate Bastions (80 Deben)",
                            Description = "Shore up defensive mudbrick gatehouses along trade routes.",
                            KnownEffects = "Settlement public order +10%.",
                            EstimatedRisks = "Expense of 80 silver deben.",
                            SilverCostDeben = 80f,
                            CommandToExecute = new RepairInfrastructureCommand(
                                1005, CampaignState.PlayerKingdomId, CampaignState.PlayerKingdomId, currentDate, 1, 80f)
                        }
                    };
                    break;

                case "EVENT_DEIR_EL_MEDINA_STRIKE":
                    choices = new List<DecisionChoice>
                    {
                        new DecisionChoice
                        {
                            ChoiceIndex = 0,
                            Title = "Deliver Grain Arrears (40T Grain)",
                            Description = "Immediately release back-pay rations of emmer wheat and barley to the royal artisans.",
                            KnownEffects = "Tomb construction resumes immediately, Discontent -20%.",
                            EstimatedRisks = "Consumes 40 tons grain.",
                            GrainCostTons = 40f,
                            CommandToExecute = new EmergencyGrainReleaseCommand(
                                1006, CampaignState.PlayerKingdomId, CampaignState.PlayerKingdomId, currentDate, capitalId, 40f)
                        },
                        new DecisionChoice
                        {
                            ChoiceIndex = 1,
                            Title = "Distribute Linen & Fish Rations (60 Deben)",
                            Description = "Offer high-grade temple linen and dried fish to placate the striking workforce.",
                            KnownEffects = "Partial strike resolution, Discontent -10%.",
                            EstimatedRisks = "Cost of 60 silver deben.",
                            SilverCostDeben = 60f
                        },
                        new DecisionChoice
                        {
                            ChoiceIndex = 2,
                            Title = "Deploy Medjay Police to Clear Temples",
                            Description = "Send royal Medjay guards to order workers back to their quarters.",
                            KnownEffects = "Zero material expenditure.",
                            EstimatedRisks = "Sovereign Legitimacy -15%, Public Discontent +25%."
                        }
                    };
                    break;

                case "EVENT_SEA_PEOPLES_INVASION":
                    choices = new List<DecisionChoice>
                    {
                        new DecisionChoice
                        {
                            ChoiceIndex = 0,
                            Title = "Deploy Pharaonic War Galleys (150 Deben)",
                            Description = "Engage Sherden and Lukka ships in the river mouths with ramming galleys and archers.",
                            KnownEffects = "Total coastal defense victory, Public Discontent -10%.",
                            EstimatedRisks = "Expense of 150 silver deben.",
                            SilverCostDeben = 150f,
                            CommandToExecute = new RecruitSoldiersCommand(
                                1007, CampaignState.PlayerKingdomId, CampaignState.PlayerKingdomId, currentDate, 1, 75)
                        },
                        new DecisionChoice
                        {
                            ChoiceIndex = 1,
                            Title = "Entrench Marshland Archer Bastions (100 Deben)",
                            Description = "Station Medjay archers among the papyrus reeds to ambush landing parties.",
                            KnownEffects = "Defends coastal settlements, Public Order +15%.",
                            EstimatedRisks = "Expense of 100 silver deben.",
                            SilverCostDeben = 100f,
                            CommandToExecute = new RepairInfrastructureCommand(
                                1008, CampaignState.PlayerKingdomId, CampaignState.PlayerKingdomId, currentDate, 1, 100f)
                        },
                        new DecisionChoice
                        {
                            ChoiceIndex = 2,
                            Title = "Evacuate Delta Ports Inland",
                            Description = "Fall back to fortified inland nomarchy capitals.",
                            KnownEffects = "Avoids military confrontation.",
                            EstimatedRisks = "Maritime trade disrupted, Legitimacy -12%, Discontent +18%."
                        }
                    };
                    break;

                case "EVENT_CYPRIOT_COPPER_BOOM":
                    choices = new List<DecisionChoice>
                    {
                        new DecisionChoice
                        {
                            ChoiceIndex = 0,
                            Title = "Subsidize Bronze Foundries (120 Deben)",
                            Description = "Purchase incoming Alashiyan copper oxhide ingots for weaponsmiths.",
                            KnownEffects = "Workshop throughput boosted +25%, military combat power +20.",
                            EstimatedRisks = "Expense of 120 silver deben.",
                            SilverCostDeben = 120f,
                            CommandToExecute = new SubsidizeIndustryCommand(
                                1009, CampaignState.PlayerKingdomId, CampaignState.PlayerKingdomId, currentDate, 1, 120f)
                        },
                        new DecisionChoice
                        {
                            ChoiceIndex = 1,
                            Title = "Impose Maritime Customs Tariffs",
                            Description = "Levy a 15% import tariff on Cypriot merchant vessels docking at Pelusium.",
                            KnownEffects = "Treasury revenue +250 silver deben.",
                            EstimatedRisks = "Foreign merchant grievance +5%."
                        },
                        new DecisionChoice
                        {
                            ChoiceIndex = 2,
                            Title = "Consecrate Copper Offerings to Amun (50 Deben)",
                            Description = "Dedicate sacred bronze doors and ceremonial cauldrons at Karnak.",
                            KnownEffects = "Sovereign Legitimacy +20%, Stability +5%.",
                            EstimatedRisks = "Expense of 50 silver deben.",
                            SilverCostDeben = 50f
                        }
                    };
                    break;

                default:
                    choices = new List<DecisionChoice>
                    {
                        new DecisionChoice
                        {
                            ChoiceIndex = 0,
                            Title = "Issue Royal Decree & Allocate Palace Funds (50 Deben)",
                            Description = $"Mobilize state administrators to address the consequences of '{evt.Title}'.",
                            KnownEffects = "Stabilizes realm order, Sovereign Legitimacy +10%.",
                            EstimatedRisks = "Treasury cost 50 silver deben.",
                            SilverCostDeben = 50f
                        },
                        new DecisionChoice
                        {
                            ChoiceIndex = 1,
                            Title = "Observe Restraint & Trust Local Nomarchs",
                            Description = "Delegate governance to provincial governors without expending royal treasury.",
                            KnownEffects = "Preserves royal capital.",
                            EstimatedRisks = "Nomarch autonomy increases; minor public grievance."
                        }
                    };
                    break;
            }

            Decisions.EnqueueDecision(
                evt.Title,
                $"{evt.Description}\n\nHistorical Chronicle: {evt.ChronicleNarrative}",
                NotificationSeverity.Critical,
                choices);
        }
    }
}
