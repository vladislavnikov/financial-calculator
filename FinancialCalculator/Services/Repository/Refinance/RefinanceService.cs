using System.Text.Json;
using FinancialCalculator.Data;
using FinancialCalculator.Data.Entities;
using FinancialCalculator.Data.Repositories;
using FinancialCalculator.Models.RefinanceCalculator;
using Microsoft.EntityFrameworkCore;

namespace FinancialCalculator.Services
{
    /// <summary>
    /// Provides refinancing business logic and database access.
    /// This class combines service-layer responsibilities with repository-like
    /// data access for refinance calculations.
    /// </summary>
    public class RefinanceService : IRefinanceRepository
    {
        private readonly ApplicationDbContext _db;

        /// <summary>
        /// Initializes a new instance of the <see cref="RefinanceService"/> class.
        /// </summary>
        /// <param name="db">
        /// Application database context used for accessing calculation data.
        /// </param>
        public RefinanceService(ApplicationDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Retrieves serialized refinance input data from the user's calculation history.
        /// </summary>
        /// <param name="userId">Authenticated user identifier.</param>
        /// <param name="historyId">Identifier of the saved calculation history entry.</param>
        /// <returns>
        /// JSON string containing refinance input data, or <c>null</c> if not found.
        /// </returns>
        public async Task<string?> GetInputFromHistoryAsync(
            string userId,
            Guid historyId)
        {
            return await _db.CalculationHistories
                .Where(x =>
                    x.UserId == userId &&
                    x.Id == historyId &&
                    x.Calculator == CalculatorKind.Refinance)
                .Select(x => x.InputJson)
                .SingleOrDefaultAsync();
        }

        /// <summary>
        /// Retrieves serialized refinance input data from the user's saved presets.
        /// </summary>
        /// <param name="userId">Authenticated user identifier.</param>
        /// <param name="presetId">Identifier of the saved preset.</param>
        /// <returns>
        /// JSON string containing refinance input data, or <c>null</c> if not found.
        /// </returns>
        public async Task<string?> GetInputFromPresetAsync(
            string userId,
            Guid presetId)
        {
            return await _db.CalculationPresets
                .Where(x =>
                    x.UserId == userId &&
                    x.Id == presetId &&
                    x.Calculator == CalculatorKind.Refinance)
                .Select(x => x.InputJson)
                .SingleOrDefaultAsync();
        }

        /// <summary>
        /// Persists a refinance calculation history record to the database.
        /// </summary>
        /// <param name="history">
        /// Calculation history entity to be stored.
        /// </param>
        public async Task SaveHistoryAsync(
            CalculationHistory history)
        {
            _db.CalculationHistories.Add(history);
            await _db.SaveChangesAsync();
        }

        /// <summary>
        /// Loads refinance input data from the user's calculation history
        /// and deserializes it into a view model.
        /// </summary>
        /// <param name="userId">Authenticated user identifier.</param>
        /// <param name="historyId">Identifier of the calculation history entry.</param>
        /// <returns>
        /// <see cref="RefinancingViewModel"/> populated with input data,
        /// or <c>null</c> if no data is found.
        /// </returns>
        public async Task<RefinancingViewModel?> LoadFromHistoryAsync(
            string userId,
            Guid historyId)
        {
            var json = await GetInputFromHistoryAsync(userId, historyId);
            return DeserializeViewModel(json);
        }

        /// <summary>
        /// Loads refinance input data from the user's saved preset
        /// and deserializes it into a view model.
        /// </summary>
        /// <param name="userId">Authenticated user identifier.</param>
        /// <param name="presetId">Identifier of the preset.</param>
        /// <returns>
        /// <see cref="RefinancingViewModel"/> populated with input data,
        /// or <c>null</c> if no data is found.
        /// </returns>
        public async Task<RefinancingViewModel?> LoadFromPresetAsync(
            string userId,
            Guid presetId)
        {
            var json = await GetInputFromPresetAsync(userId, presetId);
            return DeserializeViewModel(json);
        }

        /// <summary>
        /// Creates and stores a refinance calculation history entry
        /// based on the provided view model.
        /// </summary>
        /// <param name="userId">Authenticated user identifier.</param>
        /// <param name="vm">
        /// View model containing refinance input and calculated results.
        /// </param>
        public async Task SaveHistoryAsync(
            string userId,
            RefinancingViewModel vm)
        {
            var entry = new CalculationHistory
            {
                UserId = userId,
                Calculator = CalculatorKind.Refinance,
                Summary = $"Savings: {vm.Savings:N2}",
                InputJson = JsonSerializer.Serialize(new
                {
                    vm.CurrentPrincipal,
                    vm.CurrentAprPercent,
                    vm.CurrentTermMonths,
                    vm.PaidInstallments,
                    vm.EarlyRepaymentPenaltyPercent,
                    vm.NewAprPercent,
                    vm.NewFeesPercent,
                    vm.NewFeesAmount,
                    vm.CapitalizeFees
                }),
                ResultJson = JsonSerializer.Serialize(new
                {
                    vm.RemainingMonths,
                    vm.CurrentMonthlyPayment,
                    vm.RemainingBalance,
                    vm.PenaltyAmount,
                    vm.FeesAmount,
                    vm.NewMonthlyPayment,
                    vm.MonthlyDiff,
                    vm.TotalOldRemaining,
                    vm.TotalNewRemaining,
                    vm.Savings
                }),
                CreatedUtc = DateTime.UtcNow
            };

            // Reuse the repository-level save method
            await SaveHistoryAsync(entry);
        }

        /// <summary>
        /// Deserializes refinance input JSON into a view model instance.
        /// Resets calculated fields to ensure a clean state.
        /// </summary>
        /// <param name="json">Serialized refinance input data.</param>
        /// <returns>
        /// Initialized <see cref="RefinancingViewModel"/> or <c>null</c> if input is invalid.
        /// </returns>
        private static RefinancingViewModel? DeserializeViewModel(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;

            var vm = JsonSerializer.Deserialize<RefinancingViewModel>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (vm == null)
                return null;

            // Ensure calculation results are not pre-filled
            vm.HasResult = false;
            return vm;
        }
    }
}
