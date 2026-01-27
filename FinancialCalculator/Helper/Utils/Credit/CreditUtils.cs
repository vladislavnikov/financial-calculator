using FinancialCalculator.Models.CreditCalculator;

namespace FinancialCalculator.Helper.Utils.Credit
{
    public static class CreditUtils
    {
        /// Calculates a monthly installment and total amounts for the loan and populates the provided view model.
        /// Uses an annuity formula (or simple division at 0% interest), rounds to 2 decimals,
        /// writes the calculated fields and marks that a result is available.
        public static LoanCalculatorViewModel Calculate(LoanCalculatorViewModel vm)
        {
            decimal monthly = AnnuityPayment(vm.Principal, vm.AprPercent, vm.TermMonths);
            decimal total = monthly * vm.TermMonths;
            decimal interest = total - vm.Principal;

            vm.MonthlyPayment = Round2(monthly);
            vm.TotalPaid = Round2(total);
            vm.TotalInterest = Round2(interest);
            vm.HasResult = true;
            return vm;
        }

        /// Calculates the monthly annuity installment for a loan.
        /// Converts the annual interest rate to a monthly one and applies the standard annuity formula.
        /// Returns 0 when months is not a positive number.
        private static decimal AnnuityPayment(decimal principal, decimal aprPercent, int months)
        {
            if (months <= 0) return 0m;

            double r = (double)(aprPercent / 100m) / 12.0;
            if (Math.Abs(r) < 1e-12)
                return principal / months;

            double P = (double)principal;
            double denom = 1.0 - Math.Pow(1.0 + r, -months);
            return (decimal)(P * r / denom);
        }

        /// Rounds to 2 decimals with AwayFromZero (financial rounding).
        private static decimal Round2(decimal x)
            => Math.Round(x, 2, MidpointRounding.AwayFromZero);
    }
}
