using System.Security.Claims;
using FinancialCalculator.Data;
using FinancialCalculator.Data.Entities;
using FinancialCalculator.Models.Presets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinancialCalculator.Controllers
{
    [Authorize]
    public class PresetsController : Controller
    {
        private readonly ApplicationDbContext _db;

        /// Създава нов PresetsController
        public PresetsController(ApplicationDbContext db)
        {
            _db = db;
        }

        /// Показва списък с preset-ите на текущия потребител (най-скоро използваните са най-отгоре).
        /// Зарежда до 200 preset-а за автентикирания потребител, проектира ги към view model-и и връща view-а.
        /// Ако user id claim не може да бъде извлечен, достъпът е забранен.
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var items = await _db.CalculationPresets
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.UpdatedUtc)
                .Select(x => new PresetListItemViewModel
                {
                    Id = x.Id,
                    Name = x.Name,
                    Calculator = x.Calculator.ToString(),
                    UpdatedUtc = x.UpdatedUtc
                })
                .Take(200)
                .ToListAsync();

            return View(items);
        }

        /// Пренасочва към правилния калкулатор с избрания preset и обновява времето на последна употреба.
        /// Намира preset-а за текущия потребител, обновява UpdatedUtc (за да излизат най-отгоре често използваните),
        /// и после пренасочва към съответния controller/action на калкулатора с route value fromPresetId.
        /// Връща 404 ако preset-ът не съществува за този потребител.
        [HttpGet]
        public async Task<IActionResult> Use(Guid id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var preset = await _db.CalculationPresets
                .Where(x => x.UserId == userId && x.Id == id)
                .Select(x => new { x.Id, x.Calculator })
                .SingleOrDefaultAsync();

            if (preset is null)
                return NotFound();

            await _db.CalculationPresets
                .Where(x => x.UserId == userId && x.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.UpdatedUtc, DateTime.UtcNow));

            return preset.Calculator switch
            {
                CalculatorKind.Credit => RedirectToAction("Index", "Credit", new { fromPresetId = preset.Id }),
                CalculatorKind.Leasing => RedirectToAction("Index", "Leasing", new { fromPresetId = preset.Id }),
                CalculatorKind.Refinance => RedirectToAction("Index", "Refinance", new { fromPresetId = preset.Id }),
                _ => RedirectToAction(nameof(Index))
            };
        }

        /// Изтрива preset, който принадлежи на текущия потребител.
        /// Зарежда preset-а по (userId, id), изтрива го от базата, записва промените и пренасочва към списъка.
        /// Връща 404 ако preset-ът не бъде намерен за този потребител.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var entity = await _db.CalculationPresets
                .Where(x => x.UserId == userId && x.Id == id)
                .SingleOrDefaultAsync();

            if (entity is null)
                return NotFound();

            _db.CalculationPresets.Remove(entity);
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}

