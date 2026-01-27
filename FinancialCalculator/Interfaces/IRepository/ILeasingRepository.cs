using FinancialCalculator.Data.Entities;
using FinancialCalculator.Models.LeasingCalculator;

namespace FinancialCalculator.Data.Repositories
{
    /// <summary>
    /// Интерфейс, дефиниращ операции за достъп до данни
    /// свързани с калкулатора за лизинг.
    /// </summary>
    public interface ILeasingRepository
    {
        /// <summary>
        /// Взима сериализирани входни данни от историята на потребителя.
        /// </summary>
        Task<string?> GetInputFromHistoryAsync(string userId, Guid historyId);

        /// <summary>
        /// Взима сериализирани входни данни от запазен preset.
        /// </summary>
        Task<string?> GetInputFromPresetAsync(string userId, Guid presetId);

        /// <summary>
        /// Записва нов запис в историята на изчисленията.
        /// </summary>
        Task SaveHistoryAsync(CalculationHistory history);

        /// <summary>
        /// Зарежда ViewModel от историята.
        /// </summary>
        Task<LeasingCalculatorViewModel?> LoadFromHistoryAsync(string userId, Guid historyId);

        /// <summary>
        /// Зарежда ViewModel от preset.
        /// </summary>
        Task<LeasingCalculatorViewModel?> LoadFromPresetAsync(string userId, Guid presetId);

        /// <summary>
        /// Създава и записва history запис на база ViewModel.
        /// </summary>
        Task SaveHistoryAsync(string userId, LeasingCalculatorViewModel vm);
    }
}
