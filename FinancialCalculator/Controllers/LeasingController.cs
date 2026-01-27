using Microsoft.AspNetCore.Mvc;
using FinancialCalculator.Models.LeasingCalculator;
using System.Security.Claims;
using FinancialCalculator.Helper.Utils.Leasing;
using FinancialCalculator.Services;

namespace FinancialCalculator.Controllers
{
    public class LeasingController : Controller
    {
        private readonly LeasingService _service;

        public LeasingController(LeasingService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> Index(Guid? fromHistoryId = null, Guid? fromPresetId = null)
        {
            if (fromHistoryId is null && fromPresetId is null)
                return View(new LeasingCalculatorViewModel());

            if (!User.Identity!.IsAuthenticated)
                return Challenge();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var vm = fromHistoryId is not null
                ? await _service.LoadFromHistoryAsync(userId, fromHistoryId.Value)
                : await _service.LoadFromPresetAsync(userId, fromPresetId!.Value);

            return vm is null ? NotFound() : View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(LeasingCalculatorViewModel vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            try
            {
                vm.Error = null;
                vm.Result = LeasingUtils.Calculate(vm);
            }
            catch (ArgumentException ex)
            {
                vm.Result = null;
                vm.Error = ex.Message;
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(vm);
            }

            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrWhiteSpace(userId))
                    await _service.SaveHistoryAsync(userId, vm);
            }

            return View(vm);
        }
    }
}
