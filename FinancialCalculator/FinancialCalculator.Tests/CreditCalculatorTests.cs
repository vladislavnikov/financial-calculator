using FinancialCalculator.Helper.Utils.Credit;
using FinancialCalculator.Helper.Validations.Credit;
using FinancialCalculator.Models.CreditCalculator;
using FinancialCalculator.Services;
using FinancialCalculator.Validation;
using Xunit;

namespace FinancialCalculator.Tests;

public class CreditCalculatorTests
{
    /// Проверява, че заем с 0% лихва дава линейни плащания без лихва.
    /// Извиква калкулатора с „кръгли“ стойности и проверява очакваната месечна вноска, общите суми и флаговете.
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

    /// Проверява, че невалидните входни данни се връщат като грешки от валидацията.
    /// Подавa отрицателна главница и проверява, че списъкът с грешки съдържа грешка за полето Principal.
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
