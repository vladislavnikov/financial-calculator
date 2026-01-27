using System.Text.Json;
using FinancialCalculator.Data;
using FinancialCalculator.Data.Entities;
using FinancialCalculator.Data.Repositories;
using FinancialCalculator.Models.RefinanceCalculator;
using Microsoft.EntityFrameworkCore;

namespace FinancialCalculator.Services
{
    /// <summary>
    /// Сервизен клас, който предоставя бизнес логика
    /// и достъп до базата данни за калкулатора за рефинансиране.
    /// Комбинира отговорности на service слой и repository слой.
    /// </summary>
    public class RefinanceService : IRefinanceRepository
    {
        private readonly ApplicationDbContext _db;

        /// <summary>
        /// Създава нова инстанция на <see cref="RefinanceService"/>.
        /// </summary>
        /// <param name="db">
        /// Контекст на приложението за достъп до базата данни.
        /// </param>
        public RefinanceService(ApplicationDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Извлича сериализирани входни данни за рефинансиране
        /// от историята с изчисления на даден потребител.
        /// </summary>
        /// <param name="userId">Идентификатор на автентикирания потребител.</param>
        /// <param name="historyId">Идентификатор на запис от историята.</param>
        /// <returns>
        /// JSON низ с входните данни за рефинансиране
        /// или <c>null</c>, ако записът не съществува.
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
        /// Извлича сериализирани входни данни за рефинансиране
        /// от запазените шаблони (presets) на потребителя.
        /// </summary>
        /// <param name="userId">Идентификатор на автентикирания потребител.</param>
        /// <param name="presetId">Идентификатор на запазения шаблон.</param>
        /// <returns>
        /// JSON низ с входните данни за рефинансиране
        /// или <c>null</c>, ако шаблонът не съществува.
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
        /// Записва нов запис в историята на изчисленията
        /// за калкулатора за рефинансиране.
        /// </summary>
        /// <param name="history">
        /// Обект от тип <see cref="CalculationHistory"/>,
        /// който ще бъде съхранен в базата данни.
        /// </param>
        public async Task SaveHistoryAsync(
            CalculationHistory history)
        {
            _db.CalculationHistories.Add(history);
            await _db.SaveChangesAsync();
        }

        /// <summary>
        /// Зарежда входни данни за рефинансиране от историята на потребителя
        /// и ги десериализира във ViewModel.
        /// </summary>
        /// <param name="userId">Идентификатор на автентикирания потребител.</param>
        /// <param name="historyId">Идентификатор на записа в историята.</param>
        /// <returns>
        /// <see cref="RefinancingViewModel"/> с попълнени входни данни
        /// или <c>null</c>, ако записът не е намерен.
        /// </returns>
        public async Task<RefinancingViewModel?> LoadFromHistoryAsync(
            string userId,
            Guid historyId)
        {
            var json = await GetInputFromHistoryAsync(userId, historyId);
            return DeserializeViewModel(json);
        }

        /// <summary>
        /// Зарежда входни данни за рефинансиране от запазен шаблон (preset)
        /// и ги десериализира във ViewModel.
        /// </summary>
        /// <param name="userId">Идентификатор на автентикирания потребител.</param>
        /// <param name="presetId">Идентификатор на шаблона.</param>
        /// <returns>
        /// <see cref="RefinancingViewModel"/> с попълнени входни данни
        /// или <c>null</c>, ако шаблонът не е намерен.
        /// </returns>
        public async Task<RefinancingViewModel?> LoadFromPresetAsync(
            string userId,
            Guid presetId)
        {
            var json = await GetInputFromPresetAsync(userId, presetId);
            return DeserializeViewModel(json);
        }

        /// <summary>
        /// Създава и записва нов запис в историята на изчисленията
        /// въз основа на подадения ViewModel.
        /// </summary>
        /// <param name="userId">Идентификатор на автентикирания потребител.</param>
        /// <param name="vm">
        /// ViewModel, съдържащ входните данни
        /// и резултатите от изчисленията.
        /// </param>
        public async Task SaveHistoryAsync(
            string userId,
            RefinancingViewModel vm)
        {
            var entry = new CalculationHistory
            {
                UserId = userId,
                Calculator = CalculatorKind.Refinance,
                Summary = $"Спестявания: {vm.Savings:N2}",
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

            // Използване на общия метод за запис в базата данни
            await SaveHistoryAsync(entry);
        }

        /// <summary>
        /// Десериализира JSON с входни данни за рефинансиране
        /// във ViewModel и нулира изчислените полета.
        /// </summary>
        /// <param name="json">Сериализирани входни данни.</param>
        /// <returns>
        /// Инициализиран <see cref="RefinancingViewModel"/>
        /// или <c>null</c>, ако данните са невалидни.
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

            // Гарантира, че резултатите не са предварително изчислени
            vm.HasResult = false;
            return vm;
        }
    }
}
