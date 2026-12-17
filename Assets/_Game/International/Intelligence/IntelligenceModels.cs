using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.International.Intelligence
{
    /// <summary>
    /// Configurable volatility profiles mapping information categories to mathematical decay rates.
    /// Eliminates a single universal decay constant by acknowledging that tactical troop movements
    /// obsolesce far faster than fortress architecture or long-established metallurgical techniques.
    /// </summary>
    public static class InformationVolatilityProfile
    {
        public static float GetBaseDecayRate(IntelligenceCategory category)
        {
            return category switch
            {
                IntelligenceCategory.MilitaryReadiness => 0.035f,            // Very high volatility
                IntelligenceCategory.EconomicGranaryReserves => 0.025f,      // High volatility
                IntelligenceCategory.AgriculturalHarvestEstimates => 0.020f, // High volatility
                IntelligenceCategory.PoliticalConspiracies => 0.015f,        // Medium volatility
                IntelligenceCategory.DiplomaticAlliances => 0.010f,          // Medium volatility
                IntelligenceCategory.InfrastructureVulnerabilities => 0.003f,// Low volatility
                IntelligenceCategory.TechnologicalBlueprints => 0.001f,      // Very low volatility
                _ => 0.015f
            };
        }

        public static float GetBaseDecayRate(InformationVolatilityTier tier)
        {
            return tier switch
            {
                InformationVolatilityTier.VeryHigh => 0.045f,
                InformationVolatilityTier.High => 0.025f,
                InformationVolatilityTier.Medium => 0.010f,
                InformationVolatilityTier.Low => 0.003f,
                InformationVolatilityTier.Static => 0.0005f,
                _ => 0.015f
            };
        }
    }

    /// <summary>
    /// Active state of an individual espionage operative or covert scout.
    /// </summary>
    public sealed class AgentState
    {
        public uint AgentId { get; init; }
        public uint OriginKingdomId { get; init; }
        public uint CurrentTerritoryId { get; set; }
        public string Codename { get; init; }
        public byte EspionageSkill { get; set; }       // 1..100
        public byte Stealth { get; set; }              // 1..100
        public byte Deception { get; set; }            // 1..100
        public byte LocalKnowledge { get; set; }       // 1..100
        public byte Loyalty { get; set; }              // 1..100
        public byte CoverQuality { get; set; }         // 1..100 (e.g., wine merchant, traveling scribe)
        public ushort ExperienceDays { get; set; }
        public bool IsExposed { get; set; }
        public bool IsCaptured { get; set; }

        public AgentState(
            uint agentId,
            uint originKingdomId,
            uint initialTerritoryId,
            string codename,
            byte skill,
            byte stealth,
            byte deception,
            byte cover)
        {
            AgentId = agentId;
            OriginKingdomId = originKingdomId;
            CurrentTerritoryId = initialTerritoryId;
            Codename = codename ?? throw new ArgumentNullException(nameof(codename));
            EspionageSkill = skill;
            Stealth = stealth;
            Deception = deception;
            LocalKnowledge = 20; // Starts low in foreign territory
            Loyalty = 90;
            CoverQuality = cover;
            ExperienceDays = 0;
            IsExposed = false;
            IsCaptured = false;
        }

        public void GainExperience(ushort days)
        {
            ushort previousExp = ExperienceDays;
            ExperienceDays += days;

            int skillIncrements = (ExperienceDays / 90) - (previousExp / 90);
            if (skillIncrements > 0 && EspionageSkill < 100)
            {
                EspionageSkill = (byte)Math.Min(100, EspionageSkill + skillIncrements);
            }

            int localKnowledgeIncrements = ((ExperienceDays / 30) - (previousExp / 30)) * 2;
            if (localKnowledgeIncrements > 0 && LocalKnowledge < 100)
            {
                LocalKnowledge = (byte)Math.Min(100, LocalKnowledge + localKnowledgeIncrements);
            }
        }
    }

    /// <summary>
    /// Intelligence dossier generated from reconnaissance, informant reports, or captured documents.
    /// Confidence decays over time according to category volatility, accelerated by disruptive events.
    /// </summary>
    public sealed class IntelligenceReport
    {
        public uint ReportId { get; init; }
        public uint OriginKingdomId { get; init; }
        public uint TargetKingdomId { get; init; }
        public IntelligenceCategory Category { get; init; }
        public string SummaryHeadline { get; init; }
        public float EstimatedQuantityMin { get; init; }
        public float EstimatedQuantityMax { get; init; }
        public float InitialConfidenceRatio { get; init; } // 0.0 to 1.0 (e.g. 0.85 = 85%)
        public SourceReliability Reliability { get; init; }
        public HistoricalDate ReportDate { get; init; }
        public byte SecrecyClassification { get; init; } // 0=Unclassified, 1=Restricted, 2=Secret

        public IntelligenceReport(
            uint reportId,
            uint originKingdomId,
            uint targetKingdomId,
            IntelligenceCategory category,
            string summary,
            float estimateMin,
            float estimateMax,
            float initialConfidence,
            SourceReliability reliability,
            HistoricalDate reportDate)
        {
            ReportId = reportId;
            OriginKingdomId = originKingdomId;
            TargetKingdomId = targetKingdomId;
            Category = category;
            SummaryHeadline = summary ?? throw new ArgumentNullException(nameof(summary));
            EstimatedQuantityMin = estimateMin;
            EstimatedQuantityMax = estimateMax;
            InitialConfidenceRatio = Math.Clamp(initialConfidence, 0.05f, 1.0f);
            Reliability = reliability;
            ReportDate = reportDate;
            SecrecyClassification = 2;
        }

        /// <summary>
        /// Exponential confidence decay: Confidence(t) = Initial * e^(-effectiveLambda * DaysElapsed).
        /// If a recent disruptive event occurred (e.g. mobilization, coup, battle), decay accelerates.
        /// </summary>
        public float CalculateDecayedConfidence(
            HistoricalDate currentDate, 
            bool recentDisruptiveEvent = false, 
            float eventDecayMultiplier = 2.5f)
        {
            long elapsedDays = currentDate.AbsoluteDayIndex - ReportDate.AbsoluteDayIndex;
            if (elapsedDays <= 0) return InitialConfidenceRatio;

            float baseLambda = InformationVolatilityProfile.GetBaseDecayRate(Category);
            float effectiveLambda = recentDisruptiveEvent ? (baseLambda * eventDecayMultiplier) : baseLambda;

            double decayed = InitialConfidenceRatio * Math.Exp(-effectiveLambda * elapsedDays);
            return (float)Math.Round(Math.Clamp(decayed, 0.05, 1.0), 3);
        }

        /// <summary>
        /// Explicit decay rate overload for targeted tests and custom volatility overrides.
        /// </summary>
        public float CalculateDecayedConfidence(HistoricalDate currentDate, float dailyDecayRate)
        {
            long elapsedDays = currentDate.AbsoluteDayIndex - ReportDate.AbsoluteDayIndex;
            if (elapsedDays <= 0) return InitialConfidenceRatio;

            double decayed = InitialConfidenceRatio * Math.Exp(-dailyDecayRate * elapsedDays);
            return (float)Math.Round(Math.Clamp(decayed, 0.05, 1.0), 3);
        }
    }

    /// <summary>
    /// Discrete actor-held information commodity tracked by origin, provenance, and dissemination.
    /// Information is copyable across multiple actors, but secrecy degrades as dissemination widens.
    /// </summary>
    public sealed class InformationAsset
    {
        public uint AssetId { get; init; }
        public string SubjectTitle { get; init; }
        public IntelligenceCategory Category { get; init; }
        public uint OriginalSourceKingdomId { get; init; }
        public InformationAcquisitionMethod AcquisitionMethod { get; init; }
        public HistoricalDate AcquisitionDate { get; init; }
        public float ConfidenceRatio { get; set; }  // 0.0 to 1.0
        public float CompletenessRatio { get; set; } // 0.0 to 1.0
        public float SecrecyRatio { get; set; }      // 0.0 to 1.0 (1.0 = strictly clandestine, 0.0 = public knowledge)
        public uint PrimaryHolderId { get; set; }
        public HistoricalDate LastVerificationDate { get; set; }

        private readonly HashSet<uint> _knownHolders;
        public IReadOnlyCollection<uint> KnownHolders => _knownHolders;

        public InformationAsset(
            uint assetId,
            string subject,
            IntelligenceCategory category,
            uint sourceKingdomId,
            InformationAcquisitionMethod method,
            HistoricalDate acqDate,
            float confidence,
            float completeness,
            float secrecy,
            uint initialHolderId)
        {
            AssetId = assetId;
            SubjectTitle = subject ?? throw new ArgumentNullException(nameof(subject));
            Category = category;
            OriginalSourceKingdomId = sourceKingdomId;
            AcquisitionMethod = method;
            AcquisitionDate = acqDate;
            ConfidenceRatio = Math.Clamp(confidence, 0f, 1f);
            CompletenessRatio = Math.Clamp(completeness, 0f, 1f);
            SecrecyRatio = Math.Clamp(secrecy, 0f, 1f);
            PrimaryHolderId = initialHolderId;
            LastVerificationDate = acqDate;
            _knownHolders = new HashSet<uint> { initialHolderId };
        }

        public bool IsPossessedBy(uint actorId) => _knownHolders.Contains(actorId);

        /// <summary>
        /// Registers a copy transfer to a purchasing actor.
        /// The seller retains their copy, while secrecy decreases with the number of holders.
        /// </summary>
        public void RegisterTransferToBuyer(uint buyerId)
        {
            if (_knownHolders.Add(buyerId))
            {
                float disseminationFactor = 1f / (1f + (0.35f * (_knownHolders.Count - 1)));
                SecrecyRatio = (float)Math.Round(Math.Clamp(SecrecyRatio * disseminationFactor, 0.05f, 1f), 3);
            }
        }
    }

    /// <summary>
    /// Listing on the Information Market.
    /// Enforces provenance: only actors who actually possess an information asset can list it for sale.
    /// </summary>
    public sealed class InformationMarketListing
    {
        public uint ListingId { get; init; }
        public uint SellerEntityId { get; init; }
        public InformationAsset Asset { get; init; }
        public IntelligenceReport Report { get; init; }
        public float AskingPriceDeben { get; init; }
        public bool IsSold { get; set; }

        public InformationMarketListing(uint listingId, uint sellerId, InformationAsset asset, float priceDeben)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));
            if (!asset.IsPossessedBy(sellerId))
            {
                throw new InvalidOperationException($"Actor {sellerId} cannot list information asset {asset.AssetId} which they do not possess.");
            }
            ListingId = listingId;
            SellerEntityId = sellerId;
            Asset = asset;
            AskingPriceDeben = priceDeben;
            IsSold = false;
        }

        // Backwards-compatible constructor for report-based listings
        public InformationMarketListing(uint listingId, uint sellerId, IntelligenceReport report, float priceDeben)
        {
            ListingId = listingId;
            SellerEntityId = sellerId;
            Report = report ?? throw new ArgumentNullException(nameof(report));
            AskingPriceDeben = priceDeben;
            IsSold = false;
        }

        public bool TryPurchase(uint buyerId, float offeredPriceDeben, out string failureReason)
        {
            if (IsSold)
            {
                failureReason = "Listing has already been concluded.";
                return false;
            }
            if (offeredPriceDeben < AskingPriceDeben)
            {
                failureReason = $"Offered price ({offeredPriceDeben}) is below asking price ({AskingPriceDeben}).";
                return false;
            }

            IsSold = true;
            if (Asset != null)
            {
                Asset.RegisterTransferToBuyer(buyerId);
            }

            failureReason = null;
            return true;
        }
    }

    /// <summary>
    /// Pure mathematical evaluator for contested counterintelligence and espionage operations.
    /// </summary>
    public static class CounterintelligenceContest
    {
        public static CounterintelligenceOutcome EvaluateContest(
            byte agentSkill,
            byte coverQuality,
            byte localKnowledge,
            ushort preparationDays,
            byte defenderCounterIntelCapacity,
            byte defenderGarrisonAlertness,
            byte defenderInformantDensity,
            byte defenderBorderControlTier)
        {
            float prepFactor = Math.Min(30f, preparationDays * 0.5f);

            float attackerScore = (agentSkill * 0.35f) + 
                                  (coverQuality * 0.30f) + 
                                  (localKnowledge * 0.20f) + 
                                  prepFactor;

            float defenderScore = (defenderCounterIntelCapacity * 0.40f) + 
                                  (defenderGarrisonAlertness * 0.25f) + 
                                  (defenderInformantDensity * 0.20f) + 
                                  (defenderBorderControlTier * 0.15f);

            float deltaMargin = attackerScore - defenderScore;

            if (deltaMargin >= 20f)
                return CounterintelligenceOutcome.UndetectedCompleteSuccess;
            if (deltaMargin >= -10f)
                return CounterintelligenceOutcome.PartialSuccessCompromised;
            if (deltaMargin >= -30f)
                return CounterintelligenceOutcome.MissionFailedEscape;

            return CounterintelligenceOutcome.AgentCapturedAndExposed;
        }
    }

    public sealed class ForeignDestabilizationOperation
    {
        public uint OperationId { get; init; }
        public uint SponsorKingdomId { get; init; }
        public uint TargetKingdomId { get; init; }
        public uint TargetTerritoryId { get; init; }
        public float MonthlyFinancingDeben { get; set; }
        public float AccumulatedUnrestInjected { get; set; }
        public bool IsInterceptedByInternalSecurity { get; set; }
        public bool IsActive { get; set; }

        public ForeignDestabilizationOperation(
            uint opId,
            uint sponsorId,
            uint targetKingdomId,
            uint territoryId,
            float monthlyFinancing)
        {
            OperationId = opId;
            SponsorKingdomId = sponsorId;
            TargetKingdomId = targetKingdomId;
            TargetTerritoryId = territoryId;
            MonthlyFinancingDeben = monthlyFinancing;
            AccumulatedUnrestInjected = 0f;
            IsInterceptedByInternalSecurity = false;
            IsActive = true;
        }
    }
}
