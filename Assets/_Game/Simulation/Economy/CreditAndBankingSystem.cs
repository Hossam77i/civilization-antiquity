using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Economy
{
    /// <summary>
    /// Represents an active credit obligation or formal loan contract.
    /// In the ancient Near East, loans of grain and silver were inscribed on clay tablets
    /// and witnessed before temple authorities with pledges of land, children, or future harvests.
    /// </summary>
    public sealed class CreditLoanRecord
    {
        public uint LoanId { get; init; }
        public uint LenderEntityId { get; init; }
        public uint BorrowerEntityId { get; init; }
        public CreditInstrumentType InstrumentType { get; init; }

        public float PrincipalAmountDeben { get; set; }
        public float RemainingBalanceDeben { get; set; }
        public float MonthlyInterestRate { get; set; }  // e.g. 0.02f = 2% monthly
        public float CollateralValueDeben { get; set; }
        public int MaturityMonthsTotal { get; set; }
        public int ElapsedMonths { get; set; }

        public bool IsActive { get; set; }
        public bool IsDefaulted { get; set; }

        public CreditLoanRecord(
            uint loanId,
            uint lenderId,
            uint borrowerId,
            CreditInstrumentType type,
            float principal,
            float monthlyRate = 0.02f,
            float collateral = 0f,
            int maturityMonths = 12)
        {
            LoanId = loanId;
            LenderEntityId = lenderId;
            BorrowerEntityId = borrowerId;
            InstrumentType = type;
            PrincipalAmountDeben = principal;
            RemainingBalanceDeben = principal;
            MonthlyInterestRate = monthlyRate;
            CollateralValueDeben = collateral;
            MaturityMonthsTotal = maturityMonths;
            ElapsedMonths = 0;
            IsActive = true;
            IsDefaulted = false;
        }

        public float CalculateMonthlyServiceRequirement()
        {
            float interest = RemainingBalanceDeben * MonthlyInterestRate;
            int remainingMonths = Math.Max(1, MaturityMonthsTotal - ElapsedMonths);
            float principalAmortization = RemainingBalanceDeben / remainingMonths;
            return interest + principalAmortization;
        }
    }

    /// <summary>
    /// Models banking houses, temple granary credit registries, and moneylenders.
    /// Tracks liquidity, default losses, credit contraction, and financial contagion.
    /// </summary>
    public sealed class CreditAndBankingSystem
    {
        private readonly List<CreditLoanRecord> _loans = new(64);
        private uint _nextLoanId = 1;

        public float SystemicCreditAvailabilityIndex { get; private set; } = 1.0f; // 0.0f = credit crunch, 1.0f = abundant credit
        public float TotalOutstandingCreditDeben { get; private set; } = 0f;
        public float TotalCumulativeDefaultLossesDeben { get; private set; } = 0f;

        public IReadOnlyList<CreditLoanRecord> Loans => _loans;

        public void Clear()
        {
            _loans.Clear();
            _nextLoanId = 1;
            SystemicCreditAvailabilityIndex = 1.0f;
            TotalOutstandingCreditDeben = 0f;
            TotalCumulativeDefaultLossesDeben = 0f;
        }

        public CreditLoanRecord IssueLoan(
            uint lenderId,
            uint borrowerId,
            CreditInstrumentType type,
            float principal,
            float monthlyRate = 0.02f,
            float collateral = 0f,
            int maturityMonths = 12)
        {
            var loan = new CreditLoanRecord(_nextLoanId++, lenderId, borrowerId, type, principal, monthlyRate, collateral, maturityMonths);
            _loans.Add(loan);
            TotalOutstandingCreditDeben += principal;
            return loan;
        }

        public void RestoreLoan(CreditLoanRecord loan)
        {
            _loans.Add(loan);
            if (loan.LoanId >= _nextLoanId) _nextLoanId = loan.LoanId + 1;
            TotalOutstandingCreditDeben += loan.RemainingBalanceDeben;
        }

        public void RestoreSystemicMetrics(float availabilityIndex, float cumulativeLosses)
        {
            SystemicCreditAvailabilityIndex = availabilityIndex;
            TotalCumulativeDefaultLossesDeben = cumulativeLosses;
        }

        /// <summary>
        /// Monthly loan maintenance, interest compounding, and financial contagion tracking.
        /// </summary>
        public void StepMonthly(SimulationWorld world, EnterpriseAndFirmSystem firms)
        {
            if (world == null) return;

            float currentOutstanding = 0f;
            float monthlyDefaultLosses = 0f;

            for (int i = 0; i < _loans.Count; i++)
            {
                var loan = _loans[i];
                if (!loan.IsActive) continue;

                loan.ElapsedMonths++;

                // Check borrower solvency
                bool defaulted = false;
                if (firms != null)
                {
                    for (int f = 0; f < firms.Firms.Count; f++)
                    {
                        if (firms.Firms[f].FirmId == loan.BorrowerEntityId && firms.Firms[f].IsBankrupt)
                        {
                            defaulted = true;
                            break;
                        }
                    }
                }

                // Maturity expiry default check
                if (loan.ElapsedMonths > loan.MaturityMonthsTotal && loan.RemainingBalanceDeben > 10f)
                {
                    defaulted = true;
                }

                if (defaulted)
                {
                    loan.IsActive = false;
                    loan.IsDefaulted = true;
                    float unrecovered = Math.Max(0f, loan.RemainingBalanceDeben - loan.CollateralValueDeben);
                    monthlyDefaultLosses += unrecovered;
                    TotalCumulativeDefaultLossesDeben += unrecovered;

                    world.Chronicle?.RecordEvent(
                        world.Clock.CurrentDate,
                        $"Credit Default: Loan #{loan.LoanId} ({loan.InstrumentType}) defaulted. Unrecovered balance of {unrecovered:F1} silver debens absorbed as financial loss.");
                }
                else
                {
                    currentOutstanding += loan.RemainingBalanceDeben;
                }
            }

            TotalOutstandingCreditDeben = currentOutstanding;

            // Systemic contagion: default losses contract credit availability
            if (monthlyDefaultLosses > 0f)
            {
                SystemicCreditAvailabilityIndex = Math.Clamp(SystemicCreditAvailabilityIndex - (monthlyDefaultLosses / 1000f), 0.15f, 1.0f);
            }
            else
            {
                // Gradual restoration of credit trust
                SystemicCreditAvailabilityIndex = Math.Clamp(SystemicCreditAvailabilityIndex + 0.02f, 0.15f, 1.0f);
            }
        }
    }
}
