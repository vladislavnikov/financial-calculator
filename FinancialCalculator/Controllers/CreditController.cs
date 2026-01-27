using Microsoft.AspNetCore.Mvc;
using FinancialCalculator.Models.CreditCalculator;
using FinancialCalculator.Validation;
using System.Security.Claims;
using FinancialCalculator.Helper.Utils.Credit;
using FinancialCalculator.Services.Repository.Credit;

namespace FinancialCalculator.Controllers
{
    public class CreditController : Controller
    {
        private readonly CreditService _service;
        
        /// Изнася DB операциите (history/presets) в отделен сървиз.
        public CreditController(CreditService service)
        {
            _service = service;
        }

        /// Показва кредитния калкулатор, с възможност за предварително попълване от история или preset.
        /// Когато е подаден идентификатор, действието проверява автентикация, зарежда запазения входен JSON,
        /// десериализира го, изчиства изчислените полета и връща view-а.
        /// Ако данните липсват или не принадлежат на потребителя, връща подходящ HTTP резултат.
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

            LoanCalculatorViewModel? vm = null;

            if (fromHistoryId is not null)
                vm = await _service.LoadFromHistoryAsync(userId, fromHistoryId.Value);
            else if (fromPresetId is not null)
                vm = await _service.LoadFromPresetAsync(userId, fromPresetId.Value);

            return vm is null ? NotFound() : View(vm);
        }

        /// Обработва изпращането на формата: валидира входа, изчислява резултата и записва в историята.
        /// Първо проверява model binding, после прилага домейн-валидации, изпълнява изчисленията
        /// и ако потребителят е автентикиран, записва snapshot (вход/резултат) в CalculationHistory.
        /// Връща view с грешки при валидация или с изчислените резултати.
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

            CreditUtils.Calculate(vm);

            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrWhiteSpace(userId))
                {
                    await _service.SaveHistoryAsync(userId, vm);
                }
            }

            return View(vm);
        }
    }
}