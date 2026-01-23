using Microsoft.AspNetCore.Mvc;
using FinancialCalculator.Models.CreditCalculator;
using FinancialCalculator.Services;
using FinancialCalculator.Validation;
using FinancialCalculator.Data;
using FinancialCalculator.Data.Entities;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace FinancialCalculator.Controllers
{
    public class CreditController : Controller
    {
        private readonly ApplicationDbContext _db;

        public CreditController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index(Guid? fromHistoryId = null, Guid? fromPresetId = null)
        {
            if (fromHistoryId is null && fromPresetId is null)
                return View(new LoanCalculatorViewModel());

            if (User.Identity?.IsAuthenticated != true)
                return Challenge();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            string? inputJson = null;

            if (fromHistoryId is not null)
            {
                inputJson = await _db.CalculationHistories
                    .Where(x => x.UserId == userId && x.Id == fromHistoryId && x.Calculator == CalculatorKind.Credit)
                    .Select(x => x.InputJson)
                    .SingleOrDefaultAsync();
            }
            else if (fromPresetId is not null)
            {
                inputJson = await _db.CalculationPresets
                    .Where(x => x.UserId == userId && x.Id == fromPresetId && x.Calculator == CalculatorKind.Credit)
                    .Select(x => x.InputJson)
                    .SingleOrDefaultAsync();
            }

            if (string.IsNullOrWhiteSpace(inputJson))
                return NotFound();

            var vm = JsonSerializer.Deserialize<LoanCalculatorViewModel>(inputJson, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new LoanCalculatorViewModel();

            // Ensure we only prefill inputs; results should be recalculated by the user.
            vm.HasResult = false;
            vm.MonthlyPayment = 0m;
            vm.TotalPaid = 0m;
            vm.TotalInterest = 0m;

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(LoanCalculatorViewModel vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var errors = CreditValidations.Validate(vm);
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
                vm.Principal,
                vm.AprPercent,
                vm.TermMonths
            };

            CreditUtils.Calculate(vm);

            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrWhiteSpace(userId))
                {
                    var entry = new CalculationHistory
                    {
                        UserId = userId,
                        Calculator = CalculatorKind.Credit,
                        Summary = $"Monthly payment: {vm.MonthlyPayment:N2}",
                        InputJson = JsonSerializer.Serialize(inputSnapshot),
                        ResultJson = JsonSerializer.Serialize(new
                        {
                            vm.MonthlyPayment,
                            vm.TotalPaid,
                            vm.TotalInterest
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