using Microsoft.AspNetCore.Mvc;
using FinancialCalculator.Models.RefinanceCalculator;
using FinancialCalculator.Services;
using FinancialCalculator.Validation;
using FinancialCalculator.Data;
using FinancialCalculator.Data.Entities;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace FinancialCalculator.Controllers
{
    public class RefinanceController : Controller
    {
        private readonly ApplicationDbContext _db;

        public RefinanceController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index(Guid? fromHistoryId = null, Guid? fromPresetId = null)
        {
            if (fromHistoryId is null && fromPresetId is null)
                return View(new RefinancingViewModel());

            if (User.Identity?.IsAuthenticated != true)
                return Challenge();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            string? inputJson = null;

            if (fromHistoryId is not null)
            {
                inputJson = await _db.CalculationHistories
                    .Where(x => x.UserId == userId && x.Id == fromHistoryId && x.Calculator == CalculatorKind.Refinance)
                    .Select(x => x.InputJson)
                    .SingleOrDefaultAsync();
            }
            else if (fromPresetId is not null)
            {
                inputJson = await _db.CalculationPresets
                    .Where(x => x.UserId == userId && x.Id == fromPresetId && x.Calculator == CalculatorKind.Refinance)
                    .Select(x => x.InputJson)
                    .SingleOrDefaultAsync();
            }

            if (string.IsNullOrWhiteSpace(inputJson))
                return NotFound();

            var vm = JsonSerializer.Deserialize<RefinancingViewModel>(inputJson, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new RefinancingViewModel();

            vm.HasResult = false;
            vm.RemainingMonths = 0;
            vm.CurrentMonthlyPayment = 0m;
            vm.RemainingBalance = 0m;
            vm.PenaltyAmount = 0m;
            vm.FeesAmount = 0m;
            vm.NewMonthlyPayment = 0m;
            vm.MonthlyDiff = 0m;
            vm.TotalOldRemaining = 0m;
            vm.TotalNewRemaining = 0m;
            vm.Savings = 0m;

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(RefinancingViewModel vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var errors = RefinanceValidations.Validate(vm);
            foreach (var (field, message) in errors)
            {
                if (string.IsNullOrWhiteSpace(field))
                    ModelState.AddModelError(string.Empty, message);
                else
                    ModelState.AddModelError(field, message);
            }

            if (!ModelState.IsValid)
                return View(vm);

            var inputSnapshot = new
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
            };

            RefinanceUtils.Calculate(vm);

            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrWhiteSpace(userId))
                {
                    var entry = new CalculationHistory
                    {
                        UserId = userId,
                        Calculator = CalculatorKind.Refinance,
                        Summary = $"Savings: {vm.Savings:N2}",
                        InputJson = JsonSerializer.Serialize(inputSnapshot),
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

                    _db.CalculationHistories.Add(entry);
                    await _db.SaveChangesAsync();
                }
            }

            return View(vm);
        }
    }
}
