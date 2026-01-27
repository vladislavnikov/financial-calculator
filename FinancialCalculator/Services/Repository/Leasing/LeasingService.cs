using System.Text.Json;
using FinancialCalculator.Data;
using FinancialCalculator.Data.Entities;
using FinancialCalculator.Data.Repositories;
using FinancialCalculator.Models.LeasingCalculator;
using Microsoft.EntityFrameworkCore;

namespace FinancialCalculator.Services
{
    /// <summary>
    /// Сервизен клас, който съдържа бизнес логика
    /// и достъп до базата данни за калкулатора за лизинг.
    /// </summary>
    public class LeasingService : ILeasingRepository
    {
        private readonly ApplicationDbContext _db;

        /// <summary>
        /// Създава нова инстанция на <see cref="LeasingService"/>.
        /// </summary>
        public LeasingService(ApplicationDbContext db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public async Task<string?> GetInputFromHistoryAsync(string userId, Guid historyId)
        {
            return await _db.CalculationHistories
                .Where(x =>
                    x.UserId == userId &&
                    x.Id == historyId &&
                    x.Calculator == CalculatorKind.Leasing)
                .Select(x => x.InputJson)
                .SingleOrDefaultAsync();
        }

        /// <inheritdoc />
        public async Task<string?> GetInputFromPresetAsync(string userId, Guid presetId)
        {
            return await _db.CalculationPresets
                .Where(x =>
                    x.UserId == userId &&
                    x.Id == presetId &&
                    x.Calculator == CalculatorKind.Leasing)
                .Select(x => x.InputJson)
                .SingleOrDefaultAsync();
        }

        /// <inheritdoc />
        public async Task SaveHistoryAsync(CalculationHistory history)
        {
            _db.CalculationHistories.Add(history);
            await _db.SaveChangesAsync();
        }

        /// <inheritdoc />
        public async Task<LeasingCalculatorViewModel?> LoadFromHistoryAsync(
            string userId,
            Guid historyId)
        {
            var json = await GetInputFromHistoryAsync(userId, historyId);
            return DeserializeViewModel(json);
        }

        /// <inheritdoc />
        public async Task<LeasingCalculatorViewModel?> LoadFromPresetAsync(
            string userId,
            Guid presetId)
        {
            var json = await GetInputFromPresetAsync(userId, presetId);
            return DeserializeViewModel(json);
        }

        /// <inheritdoc />
        public async Task SaveHistoryAsync(
            string userId,
            LeasingCalculatorViewModel vm)
        {
            var inputSnapshot = new
            {
                vm.PriceWithVat,
                vm.DownPayment,
                vm.Months,
                vm.MonthlyPayment,
                vm.ProcessingFeePercent,
                vm.ProcessingFeeAmount,
                vm.ProcessingFeeBase
            };

            var entry = new CalculationHistory
            {
                UserId = userId,
                Calculator = CalculatorKind.Leasing,
                Summary = vm.Result is null
                    ? "Leasing calculation"
                    : $"Total paid: {vm.Result.TotalPaid:N2}",
                InputJson = JsonSerializer.Serialize(inputSnapshot),
                ResultJson = JsonSerializer.Serialize(vm.Result),
                CreatedUtc = DateTime.UtcNow
            };

            await SaveHistoryAsync(entry);
        }

        /// <summary>
        /// Десериализира JSON входни данни във ViewModel
        /// и нулира резултатите.
        /// </summary>
        private static LeasingCalculatorViewModel? DeserializeViewModel(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;

            var vm = JsonSerializer.Deserialize<LeasingCalculatorViewModel>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (vm == null)
                return null;

            vm.Result = null;
            vm.Error = null;

            return vm;
        }
    }
}
