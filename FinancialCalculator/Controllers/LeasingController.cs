using Microsoft.AspNetCore.Mvc;
using FinancialCalculator.Models.LeasingCalculator;
using FinancialCalculator.Helper.Utils.Leasing;
using FinancialCalculator.Data;
using FinancialCalculator.Data.Entities;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace FinancialCalculator.Controllers
{
    public class LeasingController : Controller
    {
        private readonly ApplicationDbContext _db;

        public LeasingController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index(Guid? fromHistoryId = null, Guid? fromPresetId = null)
        {
            if (fromHistoryId is null && fromPresetId is null)
                return View(new LeasingCalculatorViewModel());

            if (User.Identity?.IsAuthenticated != true)
                return Challenge();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            string? inputJson = null;

            if (fromHistoryId is not null)
            {
                inputJson = await _db.CalculationHistories
                    .Where(x => x.UserId == userId && x.Id == fromHistoryId && x.Calculator == CalculatorKind.Leasing)
                    .Select(x => x.InputJson)
                    .SingleOrDefaultAsync();
            }
            else if (fromPresetId is not null)
            {
                inputJson = await _db.CalculationPresets
                    .Where(x => x.UserId == userId && x.Id == fromPresetId && x.Calculator == CalculatorKind.Leasing)
                    .Select(x => x.InputJson)
                    .SingleOrDefaultAsync();
            }

            if (string.IsNullOrWhiteSpace(inputJson))
                return NotFound();

            var vm = JsonSerializer.Deserialize<LeasingCalculatorViewModel>(inputJson, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new LeasingCalculatorViewModel();

            vm.Result = null;
            vm.Error = null;

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(LeasingCalculatorViewModel vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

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

            try
            {
                vm.Result = LeasingUtils.Calculate(vm);
            }
            catch (Exception ex)
            {
                vm.Error = ex.Message;
            }

            if (vm.Result is not null && User.Identity?.IsAuthenticated == true)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrWhiteSpace(userId))
                {
                    var entry = new CalculationHistory
                    {
                        UserId = userId,
                        Calculator = CalculatorKind.Leasing,
                        Summary = $"Total paid: {vm.Result.TotalPaid:N2}",
                        InputJson = JsonSerializer.Serialize(inputSnapshot),
                        ResultJson = JsonSerializer.Serialize(vm.Result),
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
