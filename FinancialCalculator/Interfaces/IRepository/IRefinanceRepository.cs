using FinancialCalculator.Data.Entities;

namespace FinancialCalculator.Data.Repositories
{
    /// <summary>
    /// Defines database operations related to refinance calculations.
    /// </summary>
    public interface IRefinanceRepository
    {
        Task<string?> GetInputFromHistoryAsync(
            string userId,
            Guid historyId);

        Task<string?> GetInputFromPresetAsync(
            string userId,
            Guid presetId);

        Task SaveHistoryAsync(CalculationHistory history);
    }
}
