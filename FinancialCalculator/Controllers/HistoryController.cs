using System.Security.Claims;
using FinancialCalculator.Models.History;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinancialCalculator.Interfaces.IRepository;

namespace FinancialCalculator.Controllers
{
    [Authorize]
    public class HistoryController : Controller
    {
        private readonly IHistoryService _history;

        
        /// Creates a new HistoryController.
        /// Receives the history service via DI; the controller remains "thin" and delegates data/queries to the service.
        
        public HistoryController(IHistoryService history)
        {
            _history = history;
        }

        
        /// Shows a list of history records for the current user.
        /// Extracts the authenticated user's user id, delegates the query to IHistoryService,
        /// and returns a view with the newest records.
        
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var items = await _history.GetListAsync(userId, take: 200);

            return View(items);
        }

        /// Shows details for a single history record, including formatted (pretty) JSON input/output.
        /// Loads the record only if it belongs to the current user. Returns 404 if missing.
        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var vm = await _history.GetDetailsAsync(userId, id);
            if (vm is null)
                return NotFound();

            return View(vm);
        }

        /// Redirects the user to the appropriate calculator, using the selected history record as the source of input data.
        /// Delegates the lookup and routing decision to the history service; returns 404 if the record does not exist for the user.
        [HttpGet]
        public async Task<IActionResult> Use(Guid id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var target = await _history.GetUseTargetAsync(userId, id);
            if (!target.Found)
                return NotFound();

            if (string.IsNullOrWhiteSpace(target.Action) || string.IsNullOrWhiteSpace(target.Controller))
                return RedirectToAction(nameof(Index));

            return RedirectToAction(target.Action, target.Controller, target.RouteValues);
        }

        /// Creates a new preset from a given history record for the current user.
        /// Validates the provided name, copies the input JSON from the history record into a new preset,
        /// and on success redirects to the presets list. On failed validation writes an error to TempData
        /// and redirects back to the history details page.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SavePreset(Guid id, string name)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var result = await _history.SavePresetAsync(userId, id, name);
            return result.Status switch
            {
                SavePresetStatus.InvalidName => HandleInvalidPresetName(id, result.ErrorMessage),
                SavePresetStatus.NotFound => NotFound(),
                _ => RedirectToAction("Index", "Presets")
            };
        }

        /// Compares multiple history records (from the same calculator) by "flattening" JSON input/output into rows.
        /// Enforces a minimum of 2 and a maximum of 5 records, checks that all are of the same calculator type,
        /// and returns a view model with aligned key/value rows for "side by side" comparison.
        [HttpGet]
        public async Task<IActionResult> Compare([FromQuery] Guid[] ids)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var vm = await _history.CompareAsync(userId, ids);
            return View(vm);
        }

        /// Exports the user's history (or selected records) as a CSV file in UTF-8
        /// If ids are provided, exports only those records; otherwise exports up to 200 of the newest.
        /// Returns a file response for download with a file name containing a timestamp.
        [HttpGet]
        public async Task<IActionResult> ExportCsv([FromQuery] Guid[]? ids)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var export = await _history.ExportCsvAsync(userId, ids);
            return File(export.Bytes, export.ContentType, export.FileName);
        }

        /// Deletes a history record that belongs to the current user.
        /// Delegates to the history service to ensure ownership, delete the row, and save the changes.
        /// On success redirects back to the history list.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var deleted = await _history.DeleteAsync(userId, id);
            if (!deleted)
                return NotFound();

            return RedirectToAction(nameof(Index));
        }

        /// Stores a validation message for the preset name in TempData and redirects back to the details view.
        /// This preserves the POST/Redirect/GET flow while still showing a validation error to the user.
        private IActionResult HandleInvalidPresetName(Guid id, string? errorMessage)
        {
            TempData["PresetError"] = string.IsNullOrWhiteSpace(errorMessage)
                ? "Моля въведете име за preset-а."
                : errorMessage;

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}

