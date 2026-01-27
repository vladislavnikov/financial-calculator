using Microsoft.AspNetCore.Mvc;
using FinancialCalculator.Models.CreditCalculator;
using FinancialCalculator.Services;
using FinancialCalculator.Validation;
using System.Security.Claims;
using FinancialCalculator.Helper.Utils.Credit;
using FinancialCalculator.Services.Repository.Credit;

namespace FinancialCalculator.Controllers
{
    public class CreditController : Controller
    {
        private readonly CreditService _service;
        
        /// Moves the DB operations (history/presets) into a separate service.
        public CreditController(CreditService service)
        {
            _service = service;
        }

        /// Shows the credit calculator, with an option to pre-fill from history or a preset.
        /// When an identifier is provided, the action checks authentication, loads the saved input JSON,
        /// deserializes it, clears the calculated fields, and returns the view.
        /// If the data is missing or does not belong to the user, it returns the appropriate HTTP result.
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

        /// Handles the form submission: validates the input, calculates the result, and saves it to history.
        /// First it checks model binding, then applies domain validations, runs the calculations,
        /// and if the user is authenticated, saves a snapshot (input/result) to CalculationHistory.
        /// Returns a view with validation errors or with the calculated results.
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