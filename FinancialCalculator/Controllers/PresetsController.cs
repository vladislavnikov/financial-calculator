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

        public PresetsController(ApplicationDbContext db)
        {
            _db = db;
        }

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

            // Touch UpdatedUtc so frequently used presets rise to the top.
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

