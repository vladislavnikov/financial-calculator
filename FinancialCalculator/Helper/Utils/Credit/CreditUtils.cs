using FinancialCalculator.Models.CreditCalculator;

namespace FinancialCalculator.Helper.Utils.Credit
{
    public static class CreditUtils
    {
        /// Изчислява месечна вноска и общи суми по кредита и попълва подадения view model.
        /// Използва анюитетна формула (или просто деление при 0% лихва), закръгля до 2 знака,
        /// записва изчислените полета и отбелязва, че има резултат.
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

        /// Изчислява месечната анюитетна вноска за кредит.
        /// Преобразува годишната лихва до месечна и прилага стандартната анюитетна формула.
        /// Връща 0, когато months не е положително число.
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

        /// Закръгля до 2 знака с AwayFromZero (финансово закръгляне).
        private static decimal Round2(decimal x)
            => Math.Round(x, 2, MidpointRounding.AwayFromZero);
    }
}
