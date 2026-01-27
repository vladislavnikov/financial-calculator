using System.Text.Json;
using FinancialCalculator.Data;
using FinancialCalculator.Data.Entities;
using FinancialCalculator.Data.Repositories;
using FinancialCalculator.Models.CreditCalculator;
using Microsoft.EntityFrameworkCore;

namespace FinancialCalculator.Services.Repository.Credit
{
    
    /// Provides credit database access.
    /// This class combines service-layer responsibilities with repository-like data access
    /// for credit calculations (history/presets).
    
    public sealed class CreditService : ICreditRepository
    {
        private readonly ApplicationDbContext _db;

        
        /// Initializes a new instance of the <see cref="CreditService"/> class.
        
        /// <param name="db">
        /// Application database context used for accessing calculation data.
        /// </param>
        public CreditService(ApplicationDbContext db)
        {
            _db = db;
        }

        
        /// Retrieves serialized credit input data from the user's calculation history.
        
        public async Task<string?> GetInputFromHistoryAsync(
            string userId,
            Guid historyId)
        {
            return await _db.CalculationHistories
                .Where(x =>
                    x.UserId == userId &&
                    x.Id == historyId &&
                    x.Calculator == CalculatorKind.Credit)
                .Select(x => x.InputJson)
                .SingleOrDefaultAsync();
        }

        
        /// Retrieves serialized credit input data from the user's saved presets.
        
        public async Task<string?> GetInputFromPresetAsync(
            string userId,
            Guid presetId)
        {
            return await _db.CalculationPresets
                .Where(x =>
                    x.UserId == userId &&
                    x.Id == presetId &&
                    x.Calculator == CalculatorKind.Credit)
                .Select(x => x.InputJson)
                .SingleOrDefaultAsync();
        }

        
        /// Persists a credit calculation history record to the database.
        
        public async Task SaveHistoryAsync(CalculationHistory history)
        {
            _db.CalculationHistories.Add(history);
            await _db.SaveChangesAsync();
        }

        
        /// Loads credit input data from the user's calculation history and deserializes it into a view model.
        
        public async Task<LoanCalculatorViewModel?> LoadFromHistoryAsync(
            string userId,
            Guid historyId)
        {
            var json = await GetInputFromHistoryAsync(userId, historyId);
            return DeserializeViewModel(json);
        }

        
        /// Loads credit input data from the user's saved preset and deserializes it into a view model.
        
        public async Task<LoanCalculatorViewModel?> LoadFromPresetAsync(
            string userId,
            Guid presetId)
        {
            var json = await GetInputFromPresetAsync(userId, presetId);
            return DeserializeViewModel(json);
        }

        
        /// Creates and stores a credit calculation history entry based on the provided view model.
        
        public async Task SaveHistoryAsync(
            string userId,
            LoanCalculatorViewModel vm)
        {
            var entry = new CalculationHistory
            {
                UserId = userId,
                Calculator = CalculatorKind.Credit,
                Summary = $"Monthly payment: {vm.MonthlyPayment:N2}",
                InputJson = JsonSerializer.Serialize(new
                {
                    vm.Principal,
                    vm.AprPercent,
                    vm.TermMonths
                }),
                ResultJson = JsonSerializer.Serialize(new
                {
                    vm.MonthlyPayment,
                    vm.TotalPaid,
                    vm.TotalInterest
                }),
                CreatedUtc = DateTime.UtcNow
            };

            // Reuse the repository-level save method
            await SaveHistoryAsync(entry);
        }

        
        /// Deserializes credit input JSON into a view model instance.
        /// Resets calculated fields to ensure a clean state.
        
        private static LoanCalculatorViewModel? DeserializeViewModel(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;

            var vm = JsonSerializer.Deserialize<LoanCalculatorViewModel>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (vm is null)
                return null;

            // Ensure calculation results are not pre-filled
            vm.HasResult = false;
            vm.MonthlyPayment = 0m;
            vm.TotalPaid = 0m;
            vm.TotalInterest = 0m;
            return vm;
        }
    }
}

