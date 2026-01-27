using System.Text.Json;
using FinancialCalculator.Data;
using FinancialCalculator.Data.Entities;
using FinancialCalculator.Data.Repositories;
using FinancialCalculator.Models.CreditCalculator;
using Microsoft.EntityFrameworkCore;

namespace FinancialCalculator.Services.Repository.Credit
{
    public sealed class CreditService : ICreditRepository
    {
        private readonly ApplicationDbContext _db;

        public CreditService(ApplicationDbContext db)
        {
            _db = db;
        }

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

        public async Task SaveHistoryAsync(CalculationHistory history)
        {
            _db.CalculationHistories.Add(history);
            await _db.SaveChangesAsync();
        }

        public async Task<LoanCalculatorViewModel?> LoadFromHistoryAsync(
            string userId,
            Guid historyId)
        {
            var json = await GetInputFromHistoryAsync(userId, historyId);
            return DeserializeViewModel(json);
        }

        public async Task<LoanCalculatorViewModel?> LoadFromPresetAsync(
            string userId,
            Guid presetId)
        {
            var json = await GetInputFromPresetAsync(userId, presetId);
            return DeserializeViewModel(json);
        }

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

            await SaveHistoryAsync(entry);
        }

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

            vm.HasResult = false;
            vm.MonthlyPayment = 0m;
            vm.TotalPaid = 0m;
            vm.TotalInterest = 0m;
            return vm;
        }
    }
}

