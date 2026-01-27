using FinancialCalculator.Helper.Utils.Credit;
using FinancialCalculator.Models.CreditCalculator;
using FinancialCalculator.Services;
using FinancialCalculator.Validation;
using Xunit;

namespace FinancialCalculator.Tests;

public class CreditCalculatorTests
{
    /// Verifies that a loan with 0% interest produces linear payments without interest.
    /// Calls the calculator with "round" values and checks the expected monthly payment, totals, and flags.
    [Fact]
    public void Calculate_ZeroApr_HappyPath_ComputesExpectedTotals()
    {
        var vm = new LoanCalculatorViewModel
        {
            Principal = 1200m,
            AprPercent = 0m,
            TermMonths = 12
        };

        CreditUtils.Calculate(vm);

        Assert.True(vm.HasResult);
        Assert.Equal(100m, vm.MonthlyPayment);
        Assert.Equal(1200m, vm.TotalPaid);
        Assert.Equal(0m, vm.TotalInterest);
    }

    /// Verifies that invalid input data is returned as validation errors.
    /// Supplies a negative principal and checks that the list of errors contains an error for the Principal field.
    [Fact]
    public void Validate_NegativePrincipal_BadPath_ReturnsError()
    {
        var vm = new LoanCalculatorViewModel
        {
            Principal = -1m,
            AprPercent = 0m,
            TermMonths = 12
        };

        var errors = CreditValidations.Validate(vm);

        Assert.Contains(errors, e => e.Field == nameof(vm.Principal));
    }
}
