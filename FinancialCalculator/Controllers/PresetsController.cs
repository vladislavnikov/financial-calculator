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

        /// Creates a new PresetsController
        public PresetsController(ApplicationDbContext db)
        {
            _db = db;
        }

        /// Shows a list of the current user's presets (the most recently used are at the top).
        /// Loads up to 200 presets for the authenticated user, projects them to view models, and returns the view.
        /// If the user id claim cannot be extracted, access is forbidden.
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

        /// Redirects to the correct calculator with the selected preset and updates the last-used time.
        /// Finds the preset for the current user, updates UpdatedUtc (so frequently used ones appear at the top),
        /// and then redirects to the calculator's controller/action with route value fromPresetId.
        /// Returns 404 if the preset does not exist for this user.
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

        /// Deletes a preset that belongs to the current user.
        /// Loads the preset by (userId, id), deletes it from the database, saves the changes, and redirects to the list.
        /// Returns 404 if the preset is not found for this user.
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

