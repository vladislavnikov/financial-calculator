using FinancialCalculator.Models.RefinanceCalculator;

namespace FinancialCalculator.Services
{
    /// <summary>
    /// Provides utility methods for performing refinancing calculations.
    /// Contains financial formulas for annuity payments, remaining balance,
    /// penalties, fees, and overall savings.
    /// </summary>
    public static class RefinanceUtils
    {
        /// <summary>
        /// Performs a full refinancing calculation based on the provided input data
        /// and populates the given view model with calculated results.
        /// </summary>
        /// <param name="vm">
        /// View model containing refinancing input parameters.
        /// The same instance is populated with calculated output values.
        /// </param>
        /// <returns>
        /// The updated <see cref="RefinancingViewModel"/> instance containing
        /// all calculated refinancing results.
        /// </returns>
        public static RefinancingViewModel Calculate(RefinancingViewModel vm)
        {
            // Total loan duration in months
            int N = vm.CurrentTermMonths;

            // Number of already paid installments
            int k = vm.PaidInstallments;

            // Remaining number of installments
            int M = N - k;

            vm.RemainingMonths = M;

            // Calculate current annuity payment
            decimal a0Raw = AnnuityPayment(
                vm.CurrentPrincipal,
                vm.CurrentAprPercent,
                N);

            // Calculate remaining loan balance
            decimal bRaw = RemainingBalance(
                vm.CurrentPrincipal,
                vm.CurrentAprPercent,
                N,
                k,
                a0Raw);

            // Calculate early repayment penalty
            decimal penaltyRaw =
                bRaw * (vm.EarlyRepaymentPenaltyPercent / 100m);

            // Calculate refinancing fees
            decimal feesForTotalRaw =
                (vm.CurrentPrincipal * (vm.NewFeesPercent / 100m))
                + vm.NewFeesAmount;

            // Fees shown separately (not capitalized)
            decimal feesDisplayRaw = vm.NewFeesAmount;

            // Determine new loan principal
            decimal newPrincipalRaw = bRaw;
            if (vm.CapitalizeFees)
                newPrincipalRaw += penaltyRaw + feesForTotalRaw;

            // Calculate new annuity payment
            decimal a1Raw = AnnuityPayment(
                newPrincipalRaw,
                vm.NewAprPercent,
                M);

            // Total remaining payments without refinancing
            decimal totalOldRaw = a0Raw * M;

            // Total remaining payments with refinancing
            decimal totalNewRaw = vm.CapitalizeFees
                ? (a1Raw * M)
                : (a1Raw * M + penaltyRaw + feesForTotalRaw);

            // Calculate total savings
            decimal savingsRaw = totalOldRaw - totalNewRaw;

            // Populate view model with rounded results
            vm.CurrentMonthlyPayment = Round2(a0Raw);
            vm.RemainingBalance = Round2(bRaw);

            vm.PenaltyAmount = Round2(penaltyRaw);
            vm.FeesAmount = Round2(feesDisplayRaw);

            vm.NewMonthlyPayment = Round2(a1Raw);
            vm.MonthlyDiff = Round2(a0Raw - a1Raw);

            vm.TotalOldRemaining = Round2(totalOldRaw);
            vm.TotalNewRemaining = Round2(totalNewRaw);
            vm.Savings = Round2(savingsRaw);

            vm.HasResult = true;
            return vm;
        }

        /// <summary>
        /// Calculates the monthly annuity payment for a loan.
        /// </summary>
        /// <param name="principal">Loan principal amount.</param>
        /// <param name="aprPercent">Annual percentage rate (APR).</param>
        /// <param name="months">Loan duration in months.</param>
        /// <returns>
        /// Monthly annuity payment amount.
        /// </returns>
        private static decimal AnnuityPayment(
            decimal principal,
            decimal aprPercent,
            int months)
        {
            if (months <= 0)
                return 0m;

            double r = (double)(aprPercent / 100m) / 12.0;

            // Handle zero-interest loans
            if (Math.Abs(r) < 1e-12)
                return principal / months;

            double P = (double)principal;
            double denom = 1.0 - Math.Pow(1.0 + r, -months);

            return (decimal)(P * r / denom);
        }

        /// <summary>
        /// Calculates the remaining loan balance after a specified number
        /// of paid installments.
        /// </summary>
        /// <param name="principal">Initial loan principal.</param>
        /// <param name="aprPercent">Annual percentage rate (APR).</param>
        /// <param name="totalMonths">Total loan duration in months.</param>
        /// <param name="paidMonths">Number of installments already paid.</param>
        /// <param name="monthlyPayment">Monthly annuity payment.</param>
        /// <returns>
        /// Remaining loan balance.
        /// </returns>
        private static decimal RemainingBalance(
            decimal principal,
            decimal aprPercent,
            int totalMonths,
            int paidMonths,
            decimal monthlyPayment)
        {
            if (paidMonths <= 0)
                return principal;

            if (paidMonths >= totalMonths)
                return 0m;

            double r = (double)(aprPercent / 100m) / 12.0;

            // Zero-interest loan scenario
            if (Math.Abs(r) < 1e-12)
            {
                decimal paidPrincipal =
                    (principal / totalMonths) * paidMonths;

                decimal remaining = principal - paidPrincipal;
                return remaining < 0 ? 0m : remaining;
            }

            double P = (double)principal;
            double A = (double)monthlyPayment;
            double pow = Math.Pow(1.0 + r, paidMonths);

            double balance =
                P * pow - A * ((pow - 1.0) / r);

            return balance < 0 ? 0m : (decimal)balance;
        }

        /// <summary>
        /// Rounds a decimal value to two decimal places using
        /// financial rounding rules.
        /// </summary>
        /// <param name="x">Value to be rounded.</param>
        /// <returns>
        /// Rounded value with two decimal places.
        /// </returns>
        private static decimal Round2(decimal x)
            => Math.Round(x, 2, MidpointRounding.AwayFromZero);
    }
}
