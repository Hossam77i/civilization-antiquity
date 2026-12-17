using System;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Bilateral trust relationship between two knowledge-bearing institutions, polities, or workshops.
    /// Stage 2.1-C-G-F: Secrecy, Trust & Access Control.
    /// Serves as the foundation for future diplomatic and intelligence layers (Stage 2.7).
    /// Pure domain entity; zero UnityEngine dependencies.
    /// </summary>
    public sealed class InstitutionalTrustRelation
    {
        public uint TrustId { get; init; }
        public KnowledgeHolderRef HolderA { get; init; }
        public KnowledgeHolderRef HolderB { get; init; }
        public float TrustScore { get; set; }              // -1.0 (hostile) to 1.0 (allied/intimate)
        public float EspionageSuspicion { get; set; }       // 0.0 to 1.0
        public float InformationReliability { get; set; }   // 0.0 to 1.0
        public float SourceCredibility { get; set; }        // 0.0 to 1.0
        public HistoricalDate LastInteractionDate { get; set; }

        public InstitutionalTrustRelation(
            uint trustId,
            KnowledgeHolderRef holderA,
            KnowledgeHolderRef holderB,
            float initialTrust = 0.50f,
            float espionageSuspicion = 0.10f,
            float informationReliability = 0.80f,
            float sourceCredibility = 0.85f,
            HistoricalDate lastInteractionDate = default)
        {
            TrustId = trustId;
            HolderA = holderA;
            HolderB = holderB;
            TrustScore = Math.Clamp(initialTrust, -1.0f, 1.0f);
            EspionageSuspicion = Math.Clamp(espionageSuspicion, 0.0f, 1.0f);
            InformationReliability = Math.Clamp(informationReliability, 0.0f, 1.0f);
            SourceCredibility = Math.Clamp(sourceCredibility, 0.0f, 1.0f);
            LastInteractionDate = lastInteractionDate;
        }

        public bool Involves(KnowledgeHolderRef a, KnowledgeHolderRef b)
        {
            return (HolderA.Equals(a) && HolderB.Equals(b)) || (HolderA.Equals(b) && HolderB.Equals(a));
        }

        public void AdjustTrust(float delta)
        {
            TrustScore = Math.Clamp(TrustScore + delta, -1.0f, 1.0f);
            if (delta < 0f)
            {
                EspionageSuspicion = Math.Clamp(EspionageSuspicion + Math.Abs(delta) * 0.5f, 0.0f, 1.0f);
            }
        }

        public void RecordBreach(float severity = 0.35f)
        {
            TrustScore = Math.Clamp(TrustScore - severity, -1.0f, 1.0f);
            EspionageSuspicion = Math.Clamp(EspionageSuspicion + severity * 0.8f, 0.0f, 1.0f);
            InformationReliability = Math.Clamp(InformationReliability - severity * 0.5f, 0.1f, 1.0f);
            SourceCredibility = Math.Clamp(SourceCredibility - severity * 0.6f, 0.1f, 1.0f);
        }

        public void RecordInteraction(HistoricalDate date, float qualityModifier = 0.05f)
        {
            LastInteractionDate = date;
            TrustScore = Math.Clamp(TrustScore + qualityModifier, -1.0f, 1.0f);
            EspionageSuspicion = Math.Clamp(EspionageSuspicion - 0.02f, 0.0f, 1.0f);
        }

        public void DegradePassively(float amount = 0.01f)
        {
            // Passive drift towards neutral 0.0 if abandoned
            if (TrustScore > 0.0f)
                TrustScore = Math.Max(0.0f, TrustScore - amount);
            else if (TrustScore < 0.0f)
                TrustScore = Math.Min(0.0f, TrustScore + amount);
        }
    }
}
