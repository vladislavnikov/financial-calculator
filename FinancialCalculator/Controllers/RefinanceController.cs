using Microsoft.AspNetCore.Mvc;
using FinancialCalculator.Models.RefinanceCalculator;
using FinancialCalculator.Services;
using FinancialCalculator.Validation;
using System.Security.Claims;

namespace FinancialCalculator.Controllers
{
    /// <summary>
    /// Handles HTTP requests related to the refinance calculator.
    /// Responsible for input validation, invoking business logic,
    /// and returning the appropriate views.
    /// </summary>
    public class RefinanceController : Controller
    {
        private readonly RefinanceService _service;

        /// <summary>
        /// Initializes a new instance of the <see cref="RefinanceController"/> class.
        /// </summary>
        /// <param name="service">
        /// Service responsible for refinancing business logic and data persistence.
        /// </param>
        public RefinanceController(RefinanceService service)
        {
            _service = service;
        }

        /// <summary>
        /// Displays the refinance calculator page.
        /// Optionally loads previously saved input data from user history or presets.
        /// </summary>
        /// <param name="fromHistoryId">
        /// Identifier of a saved calculation from the user's history.
        /// </param>
        /// <param name="fromPresetId">
        /// Identifier of a saved preset configuration.
        /// </param>
        /// <returns>
        /// View containing the refinance calculator form populated with data if available.
        /// </returns>
        [HttpGet]
        public async Task<IActionResult> Index(
            Guid? fromHistoryId = null,
            Guid? fromPresetId = null)
        {
            // If no history or preset is requested, return an empty view model
            if (fromHistoryId is null && fromPresetId is null)
                return View(new RefinancingViewModel());

            // Ensure the user is authenticated before accessing saved data
            if (!User.Identity!.IsAuthenticated)
                return Challenge();

            // Retrieve the authenticated user's identifier
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            // Load input data either from history or from preset
            var vm = fromHistoryId is not null
                ? await _service.LoadFromHistoryAsync(userId, fromHistoryId.Value)
                : await _service.LoadFromPresetAsync(userId, fromPresetId!.Value);

            // Return 404 if the requested data does not exist
            return vm is null ? NotFound() : View(vm);
        }

        /// <summary>
        /// Processes the refinance calculator form submission.
        /// Performs validation, executes calculations, and optionally
        /// saves the result to the user's calculation history.
        /// </summary>
        /// <param name="vm">
        /// View model containing refinance input data provided by the user.
        /// </param>
        /// <returns>
        /// View containing calculated results or validation errors.
        /// </returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(RefinancingViewModel vm)
        {
            // Validate model binding and data annotations
            if (!ModelState.IsValid)
                return View(vm);

            // Perform additional business-level validation
            var errors = RefinanceValidations.Validate(vm);
            foreach (var (field, message) in errors)
            {
                if (string.IsNullOrWhiteSpace(field))
                    ModelState.AddModelError(string.Empty, message);
                else
                    ModelState.AddModelError(field, message);
            }

            // Return view if any validation errors were found
            if (!ModelState.IsValid)
                return View(vm);

            // Perform refinancing calculations
            RefinanceUtils.Calculate(vm);

            // Save calculation to history if the user is authenticated
            if (User.Identity!.IsAuthenticated)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
                await _service.SaveHistoryAsync(userId, vm);
            }

            return View(vm);
        }
    }
}
