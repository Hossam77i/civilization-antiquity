using System;
using System.Collections.Generic;

namespace Game.Simulation.Strategy
{
    /// <summary>
    /// Governs national statecraft priorities across all civilizational domains.
    /// Strictly abides by the core principle: priorities do NOT magically buff simulation numbers.
    /// Instead, priorities govern ministerial focus, budget preferences, and resource contention.
    /// </summary>
    public sealed class NationalPriorityProfile
    {
        public uint KingdomId { get; init; }

        private readonly Dictionary<StrategicDomain, StrategicPriorityLevel> _priorities = new(16);

        public event Action OnPrioritiesChanged;

        public NationalPriorityProfile(uint kingdomId = 1)
        {
            KingdomId = kingdomId;
            InitializeDefaults();
        }

        private void InitializeDefaults()
        {
            // Balanced historical baseline
            _priorities[StrategicDomain.Agriculture] = StrategicPriorityLevel.High;
            _priorities[StrategicDomain.Economy] = StrategicPriorityLevel.Moderate;
            _priorities[StrategicDomain.Trade] = StrategicPriorityLevel.Moderate;
            _priorities[StrategicDomain.Infrastructure] = StrategicPriorityLevel.Moderate;
            _priorities[StrategicDomain.Military] = StrategicPriorityLevel.Moderate;
            _priorities[StrategicDomain.Diplomacy] = StrategicPriorityLevel.Moderate;
            _priorities[StrategicDomain.Science] = StrategicPriorityLevel.Moderate;
            _priorities[StrategicDomain.Technology] = StrategicPriorityLevel.Moderate;
            _priorities[StrategicDomain.Culture] = StrategicPriorityLevel.Moderate;
            _priorities[StrategicDomain.Health] = StrategicPriorityLevel.High;
            _priorities[StrategicDomain.Population] = StrategicPriorityLevel.Moderate;
            _priorities[StrategicDomain.Urbanization] = StrategicPriorityLevel.Moderate;
            _priorities[StrategicDomain.Maritime] = StrategicPriorityLevel.Low;
            _priorities[StrategicDomain.Security] = StrategicPriorityLevel.High;
            _priorities[StrategicDomain.Administration] = StrategicPriorityLevel.High;
            _priorities[StrategicDomain.GreatProjects] = StrategicPriorityLevel.Moderate;
        }

        public StrategicPriorityLevel GetPriority(StrategicDomain domain)
        {
            return _priorities.TryGetValue(domain, out var lvl) ? lvl : StrategicPriorityLevel.Moderate;
        }

        public float GetPriorityWeight(StrategicDomain domain)
        {
            return GetPriority(domain) switch
            {
                StrategicPriorityLevel.Paramount => 1.0f,
                StrategicPriorityLevel.High => 0.75f,
                StrategicPriorityLevel.Moderate => 0.50f,
                _ => 0.25f
            };
        }

        public void SetPriority(StrategicDomain domain, StrategicPriorityLevel level)
        {
            _priorities[domain] = level;
            OnPrioritiesChanged?.Invoke();
        }

        public IReadOnlyDictionary<StrategicDomain, StrategicPriorityLevel> GetAllPriorities() => _priorities;

        /// <summary>
        /// Analyzes systemic opportunity costs and tradeoffs created by elevated priorities.
        /// When one domain is prioritized, other domains face labor, fiscal, or security deprivations.
        /// </summary>
        public List<TradeoffReport> EvaluateActiveTradeoffs()
        {
            var tradeoffs = new List<TradeoffReport>(4);

            var milLvl = GetPriority(StrategicDomain.Military);
            var agLvl = GetPriority(StrategicDomain.Agriculture);
            var projLvl = GetPriority(StrategicDomain.GreatProjects);
            var sciLvl = GetPriority(StrategicDomain.Science);
            var tradeLvl = GetPriority(StrategicDomain.Trade);

            // 1. Military vs Agrarian Labor Contention
            if (milLvl >= StrategicPriorityLevel.High && agLvl <= StrategicPriorityLevel.Moderate)
            {
                tradeoffs.Add(new TradeoffReport(
                    TradeoffType.LaborDeficit,
                    "Military Conscription vs Harvest Labor",
                    "Elevated military recruitment pulls young men from agricultural cohorts, depressing harvest mobilization capacity."
                ));
            }

            // 2. Monumental Expenditure vs Fiscal Reserves
            if (projLvl >= StrategicPriorityLevel.High)
            {
                tradeoffs.Add(new TradeoffReport(
                    TradeoffType.FiscalStrain,
                    "Monumental Architecture vs Treasury Buffers",
                    "Massive stone quarrying and artisan stipends consume royal silver debens, leaving the crown vulnerable to sudden revenue deficits."
                ));
            }

            // 3. Trade Specialization vs External Vulnerability
            if (tradeLvl >= StrategicPriorityLevel.High)
            {
                tradeoffs.Add(new TradeoffReport(
                    TradeoffType.MilitaryExposure,
                    "Commercial Openness vs Border Security",
                    "Foreign merchant corridors attract maritime piracy and desert raiding, requiring constant patrol subsidies."
                ));
            }

            // 4. Heavy Science Endowment vs Immediate Consumption
            if (sciLvl >= StrategicPriorityLevel.High)
            {
                tradeoffs.Add(new TradeoffReport(
                    TradeoffType.FiscalStrain,
                    "Academic Endowments vs Civic Maintenance",
                    "Sponsoring scholar stipends and papyrus scrolls ties up working capital with long gestation periods."
                ));
            }

            return tradeoffs;
        }
    }

    /// <summary>
    /// Concrete systemic tradeoff identified by national priority contention.
    /// </summary>
    public sealed record TradeoffReport(TradeoffType Type, string Name, string Description);
}
