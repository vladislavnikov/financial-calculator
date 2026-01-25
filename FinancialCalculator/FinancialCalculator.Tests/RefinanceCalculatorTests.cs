using FinancialCalculator.Models.RefinanceCalculator;
using FinancialCalculator.Services;
using FinancialCalculator.Validation;
using Xunit;

namespace FinancialCalculator.Tests
{
    /// <summary>
    /// Unit tests for the refinance calculator logic and validation rules.
    /// </summary>
    public class RefinanceCalculatorTests
    {
        [Fact]
        public void Calculate_ZeroApr_NoFees_NoPenalty_HappyPath_ComputesExpectedTotals()
        {
            var vm = new RefinancingViewModel
            {
                CurrentPrincipal = 1200m,
                CurrentAprPercent = 0m,
                CurrentTermMonths = 12,
                PaidInstallments = 0,
                EarlyRepaymentPenaltyPercent = 0m,
                NewAprPercent = 0m,
                NewFeesPercent = 0m,
                NewFeesAmount = 0m,
                CapitalizeFees = false
            };

            RefinanceUtils.Calculate(vm);

            Assert.True(vm.HasResult);
            Assert.Equal(12, vm.RemainingMonths);
            Assert.Equal(100m, vm.CurrentMonthlyPayment);
            Assert.Equal(1200m, vm.RemainingBalance);
            Assert.Equal(0m, vm.PenaltyAmount);
            Assert.Equal(0m, vm.FeesAmount);
            Assert.Equal(100m, vm.NewMonthlyPayment);
            Assert.Equal(0m, vm.MonthlyDiff);
            Assert.Equal(1200m, vm.TotalOldRemaining);
            Assert.Equal(1200m, vm.TotalNewRemaining);
            Assert.Equal(0m, vm.Savings);
        }

        [Fact]
        public void Calculate_LowerNewApr_WithSavings_ComputesPositiveSavings()
        {
            var vm = new RefinancingViewModel
            {
                CurrentPrincipal = 10000m,
                CurrentAprPercent = 8m,
                CurrentTermMonths = 60,
                PaidInstallments = 12,
                EarlyRepaymentPenaltyPercent = 0m,
                NewAprPercent = 4m,
                NewFeesPercent = 0m,
                NewFeesAmount = 0m,
                CapitalizeFees = false
            };

            RefinanceUtils.Calculate(vm);

            Assert.True(vm.HasResult);
            Assert.True(vm.NewMonthlyPayment < vm.CurrentMonthlyPayment);
            Assert.True(vm.Savings > 0);
        }

        [Fact]
        public void Calculate_CapitalizeFees_IncreasesTotalNewRemaining()
        {
            var vm = new RefinancingViewModel
            {
                CurrentPrincipal = 5000m,
                CurrentAprPercent = 6m,
                CurrentTermMonths = 36,
                PaidInstallments = 6,
                EarlyRepaymentPenaltyPercent = 2m,
                NewAprPercent = 5m,
                NewFeesPercent = 1m,
                NewFeesAmount = 200m,
                CapitalizeFees = true
            };

            RefinanceUtils.Calculate(vm);

            Assert.True(vm.HasResult);
            Assert.True(vm.NewMonthlyPayment > 0);
            Assert.True(vm.TotalNewRemaining > 0);
        }

        [Fact]
        public void Calculate_PartiallyPaidLoan_ZeroApr_ComputesRemainingBalanceCorrectly()
        {
            var vm = new RefinancingViewModel
            {
                CurrentPrincipal = 2400m,
                CurrentAprPercent = 0m,
                CurrentTermMonths = 24,
                PaidInstallments = 6,
                NewAprPercent = 0m
            };

            RefinanceUtils.Calculate(vm);

            Assert.Equal(18, vm.RemainingMonths);
            Assert.Equal(1800m, vm.RemainingBalance);
        }

        [Fact]
        public void Calculate_HigherNewApr_ResultsInNegativeSavings()
        {
            var vm = new RefinancingViewModel
            {
                CurrentPrincipal = 8000m,
                CurrentAprPercent = 4m,
                CurrentTermMonths = 48,
                PaidInstallments = 12,
                NewAprPercent = 8m,
                NewFeesPercent = 0m,
                NewFeesAmount = 0m,
                CapitalizeFees = false
            };

            RefinanceUtils.Calculate(vm);

            Assert.True(vm.HasResult);
            Assert.True(vm.Savings < 0);
        }

        [Fact]
        public void Validate_PaidInstallmentsEqualTerm_ReturnsRemainingMonthsError()
        {
            var vm = new RefinancingViewModel
            {
                CurrentPrincipal = 1000m,
                CurrentAprPercent = 5m,
                CurrentTermMonths = 12,
                PaidInstallments = 12,
                NewAprPercent = 5m
            };

            var errors = RefinanceValidations.Validate(vm);

            Assert.Contains(errors, e => e.Message.Contains("Оставащите месеци"));
        }

        [Fact]
        public void Validate_PaidInstallmentsGreaterThanTerm_ReturnsError()
        {
            var vm = new RefinancingViewModel
            {
                CurrentPrincipal = 1000m,
                CurrentAprPercent = 5m,
                CurrentTermMonths = 12,
                PaidInstallments = 15,
                NewAprPercent = 5m
            };

            var errors = RefinanceValidations.Validate(vm);

            Assert.NotEmpty(errors);
        }

        [Fact]
        public void Validate_NegativePrincipal_ReturnsError()
        {
            var vm = new RefinancingViewModel
            {
                CurrentPrincipal = -1000m,
                CurrentAprPercent = 5m,
                CurrentTermMonths = 12,
                PaidInstallments = 0,
                NewAprPercent = 5m
            };

            var errors = RefinanceValidations.Validate(vm);

            Assert.Contains(errors, e => e.Message.Contains("Главницата трябва да е по-голяма от 0."));
        }

        [Fact]
        public void Validate_NegativeApr_ReturnsError()
        {
            var vm = new RefinancingViewModel
            {
                CurrentPrincipal = 1000m,
                CurrentAprPercent = -3m,
                CurrentTermMonths = 12,
                PaidInstallments = 0,
                NewAprPercent = -1m
            };

            var errors = RefinanceValidations.Validate(vm);

            Assert.NotEmpty(errors);
        }
    }
}
