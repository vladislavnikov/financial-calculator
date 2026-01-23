using System.Security.Claims;
using System.Text;
using System.Text.Json;
using FinancialCalculator.Data;
using FinancialCalculator.Data.Entities;
using FinancialCalculator.Models.History;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinancialCalculator.Controllers
{
    [Authorize]
    public class HistoryController : Controller
    {
        private readonly ApplicationDbContext _db;

        public HistoryController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var items = await _db.CalculationHistories
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedUtc)
                .Select(x => new HistoryListItemViewModel
                {
                    Id = x.Id,
                    Calculator = x.Calculator.ToString(),
                    Summary = x.Summary,
                    CreatedUtc = x.CreatedUtc
                })
                .Take(200)
                .ToListAsync();

            return View(items);
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var entity = await _db.CalculationHistories
                .Where(x => x.UserId == userId && x.Id == id)
                .SingleOrDefaultAsync();

            if (entity is null)
                return NotFound();

            return View(new HistoryDetailsViewModel
            {
                Id = entity.Id,
                Calculator = entity.Calculator.ToString(),
                Summary = entity.Summary,
                CreatedUtc = entity.CreatedUtc,
                InputJsonPretty = TryPrettyJson(entity.InputJson),
                ResultJsonPretty = TryPrettyJson(entity.ResultJson)
            });
        }

        [HttpGet]
        public async Task<IActionResult> Use(Guid id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var entity = await _db.CalculationHistories
                .Where(x => x.UserId == userId && x.Id == id)
                .Select(x => new { x.Id, x.Calculator })
                .SingleOrDefaultAsync();

            if (entity is null)
                return NotFound();

            return entity.Calculator switch
            {
                CalculatorKind.Credit => RedirectToAction("Index", "Credit", new { fromHistoryId = entity.Id }),
                CalculatorKind.Leasing => RedirectToAction("Index", "Leasing", new { fromHistoryId = entity.Id }),
                CalculatorKind.Refinance => RedirectToAction("Index", "Refinance", new { fromHistoryId = entity.Id }),
                _ => RedirectToAction(nameof(Index))
            };
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SavePreset(Guid id, string name)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            name = (name ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["PresetError"] = "Моля въведете име за preset-а.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (name.Length > 100)
                name = name[..100];

            var entity = await _db.CalculationHistories
                .Where(x => x.UserId == userId && x.Id == id)
                .Select(x => new { x.Calculator, x.InputJson })
                .SingleOrDefaultAsync();

            if (entity is null)
                return NotFound();

            var preset = new CalculationPreset
            {
                UserId = userId,
                Calculator = entity.Calculator,
                Name = name,
                InputJson = entity.InputJson,
                CreatedUtc = DateTime.UtcNow,
                UpdatedUtc = DateTime.UtcNow
            };

            _db.CalculationPresets.Add(preset);
            await _db.SaveChangesAsync();

            return RedirectToAction("Index", "Presets");
        }

        [HttpGet]
        public async Task<IActionResult> Compare([FromQuery] Guid[] ids)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            if (ids.Length < 2)
            {
                return View(new HistoryCompareViewModel
                {
                    Error = "Изберете поне 2 записа за сравнение."
                });
            }

            if (ids.Length > 5)
                ids = ids.Take(5).ToArray();

            var entities = await _db.CalculationHistories
                .Where(x => x.UserId == userId && ids.Contains(x.Id))
                .OrderByDescending(x => x.CreatedUtc)
                .Select(x => new
                {
                    x.Id,
                    x.Calculator,
                    x.Summary,
                    x.CreatedUtc,
                    x.InputJson,
                    x.ResultJson
                })
                .ToListAsync();

            if (entities.Count < 2)
            {
                return View(new HistoryCompareViewModel
                {
                    Error = "Не успях да намеря достатъчно записи за сравнение."
                });
            }

            var kind = entities[0].Calculator;
            if (entities.Any(x => x.Calculator != kind))
            {
                return View(new HistoryCompareViewModel
                {
                    Error = "Моля сравнявайте записи от един и същ калкулатор (напр. само Credit или само Leasing)."
                });
            }

            var inputDicts = entities.Select(e => FlattenJson(e.InputJson)).ToList();
            var resultDicts = entities.Select(e => FlattenJson(e.ResultJson)).ToList();

            var inputKeys = inputDicts.SelectMany(d => d.Keys).Distinct().OrderBy(k => k).ToList();
            var resultKeys = resultDicts.SelectMany(d => d.Keys).Distinct().OrderBy(k => k).ToList();

            var vm = new HistoryCompareViewModel
            {
                Calculator = kind.ToString(),
                Entries = entities.Select(e => new HistoryCompareEntryViewModel
                {
                    Id = e.Id,
                    CreatedUtc = e.CreatedUtc,
                    Summary = e.Summary
                }).ToList()
            };

            foreach (var key in inputKeys)
            {
                vm.InputRows.Add(new HistoryCompareRowViewModel
                {
                    Key = key,
                    Values = inputDicts.Select(d => d.TryGetValue(key, out var v) ? v : null).ToList()
                });
            }

            foreach (var key in resultKeys)
            {
                vm.ResultRows.Add(new HistoryCompareRowViewModel
                {
                    Key = key,
                    Values = resultDicts.Select(d => d.TryGetValue(key, out var v) ? v : null).ToList()
                });
            }

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> ExportCsv([FromQuery] Guid[]? ids)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var query = _db.CalculationHistories
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedUtc)
                .AsQueryable();

            if (ids is { Length: > 0 })
            {
                query = query.Where(x => ids.Contains(x.Id));
            }
            else
            {
                query = query.Take(200);
            }

            var rows = await query
                .Select(x => new
                {
                    x.Id,
                    x.CreatedUtc,
                    Calculator = x.Calculator.ToString(),
                    x.Summary,
                    x.InputJson,
                    x.ResultJson
                })
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Id,CreatedUtc,Calculator,Summary,InputJson,ResultJson");

            foreach (var r in rows)
            {
                sb.Append(Csv(r.Id.ToString())).Append(',');
                sb.Append(Csv(r.CreatedUtc.ToString("O"))).Append(',');
                sb.Append(Csv(r.Calculator)).Append(',');
                sb.Append(Csv(r.Summary ?? string.Empty)).Append(',');
                sb.Append(Csv(r.InputJson)).Append(',');
                sb.Append(Csv(r.ResultJson));
                sb.AppendLine();
            }

            var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(sb.ToString());
            var fileName = $"history-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv";
            return File(bytes, "text/csv; charset=utf-8", fileName);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var entity = await _db.CalculationHistories
                .Where(x => x.UserId == userId && x.Id == id)
                .SingleOrDefaultAsync();

            if (entity is null)
                return NotFound();

            _db.CalculationHistories.Remove(entity);
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private static string TryPrettyJson(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                return JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true });
            }
            catch
            {
                return json;
            }
        }

        private static Dictionary<string, string?> FlattenJson(string json)
        {
            var dict = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

            try
            {
                using var doc = JsonDocument.Parse(json);
                FlattenElement(dict, doc.RootElement, prefix: string.Empty);
            }
            catch
            {
                // ignore
            }

            return dict;
        }

        private static void FlattenElement(Dictionary<string, string?> dict, JsonElement el, string prefix)
        {
            switch (el.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (var prop in el.EnumerateObject())
                    {
                        var nextPrefix = string.IsNullOrEmpty(prefix) ? prop.Name : $"{prefix}.{prop.Name}";
                        FlattenElement(dict, prop.Value, nextPrefix);
                    }
                    break;

                case JsonValueKind.Array:
                    int i = 0;
                    foreach (var item in el.EnumerateArray())
                    {
                        var nextPrefix = $"{prefix}[{i}]";
                        FlattenElement(dict, item, nextPrefix);
                        i++;
                    }
                    break;

                case JsonValueKind.String:
                    dict[prefix] = el.GetString();
                    break;

                case JsonValueKind.Number:
                case JsonValueKind.True:
                case JsonValueKind.False:
                case JsonValueKind.Null:
                case JsonValueKind.Undefined:
                default:
                    dict[prefix] = el.ToString();
                    break;
            }
        }

        private static string Csv(string s)
        {
            s ??= string.Empty;
            var needsQuotes = s.Contains(',') || s.Contains('"') || s.Contains('\n') || s.Contains('\r');
            if (s.Contains('"'))
                s = s.Replace("\"", "\"\"");
            return needsQuotes ? $"\"{s}\"" : s;
        }
    }
}

