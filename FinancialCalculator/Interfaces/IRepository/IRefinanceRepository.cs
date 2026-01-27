using FinancialCalculator.Data.Entities;

namespace FinancialCalculator.Data.Repositories
{
    /// <summary>
    /// Дефинира задължителните операции към базата данни свързани с калкулатора за рефинансиране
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
