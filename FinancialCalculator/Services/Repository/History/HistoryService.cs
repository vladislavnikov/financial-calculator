using System.Text;
using System.Text.Json;
using FinancialCalculator.Data;
using FinancialCalculator.Data.Entities;
using FinancialCalculator.Interfaces.IRepository;
using FinancialCalculator.Models.History;
using Microsoft.EntityFrameworkCore;

namespace FinancialCalculator.Services.Repository.History
{
    public class HistoryService : IHistoryService
    {
        private readonly ApplicationDbContext _db;

        public HistoryService(ApplicationDbContext db)
        {
            _db = db;
        }

        /// Gets the newest records from the user's calculation history.
        /// Executes a user-scoped query, ordered with newest first, projects to list items, and returns at most take rows.
        public async Task<List<HistoryListItemViewModel>> GetListAsync(string userId, int take = 200)
        {
            if (take <= 0)
                take = 200;

            return await _db.CalculationHistories
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedUtc)
                .Select(x => new HistoryListItemViewModel
                {
                    Id = x.Id,
                    Calculator = x.Calculator.ToString(),
                    Summary = x.Summary,
                    CreatedUtc = x.CreatedUtc
                })
                .Take(take)
                .ToListAsync();
        }

        /// Loads a single history record and formats JSON for display.
        /// Looks up by (userId, id) to guarantee ownership; returns null if not found.
        /// Formats (pretty-print) the JSON payloads when possible; otherwise returns the original JSON.
        public async Task<HistoryDetailsViewModel?> GetDetailsAsync(string userId, Guid id)
        {
            var entity = await _db.CalculationHistories
                .Where(x => x.UserId == userId && x.Id == id)
                .SingleOrDefaultAsync();

            if (entity is null)
                return null;

            return new HistoryDetailsViewModel
            {
                Id = entity.Id,
                Calculator = entity.Calculator.ToString(),
                Summary = entity.Summary,
                CreatedUtc = entity.CreatedUtc,
                InputJsonPretty = TryPrettyJson(entity.InputJson),
                ResultJsonPretty = TryPrettyJson(entity.ResultJson)
            };
        }

        /// Maps a history record to a calculator route so the UI can "reuse" the input data.
        /// Loads only the calculator kind and the record id and returns a mapping to controller/action plus route values.
        /// Returns Found=false when the record does not belong to the user.
        public async Task<HistoryUseTargetResult> GetUseTargetAsync(string userId, Guid id)
        {
            var entity = await _db.CalculationHistories
                .Where(x => x.UserId == userId && x.Id == id)
                .Select(x => new { x.Id, x.Calculator })
                .SingleOrDefaultAsync();

            if (entity is null)
                return new HistoryUseTargetResult(Found: false);

            return entity.Calculator switch
            {
                CalculatorKind.Credit => new HistoryUseTargetResult(
                    Found: true,
                    Action: "Index",
                    Controller: "Credit",
                    RouteValues: new { fromHistoryId = entity.Id }),

                CalculatorKind.Leasing => new HistoryUseTargetResult(
                    Found: true,
                    Action: "Index",
                    Controller: "Leasing",
                    RouteValues: new { fromHistoryId = entity.Id }),

                CalculatorKind.Refinance => new HistoryUseTargetResult(
                    Found: true,
                    Action: "Index",
                    Controller: "Refinance",
                    RouteValues: new { fromHistoryId = entity.Id }),

                _ => new HistoryUseTargetResult(Found: true)
            };
        }

        /// Creates a preset from an existing history record.
        /// Validates the preset name, loads the input JSON from history, and stores a new CalculationPreset row.
        /// Returns a structured status so the controller can decide whether to show a validation error or 404.
        public async Task<SavePresetResult> SavePresetAsync(string userId, Guid historyId, string name)
        {
            name = (name ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                return new SavePresetResult(
                    Status: SavePresetStatus.InvalidName,
                    ErrorMessage: "Моля въведете име за preset-а.");
            }

            if (name.Length > 100)
                name = name[..100];

            var entity = await _db.CalculationHistories
                .Where(x => x.UserId == userId && x.Id == historyId)
                .Select(x => new { x.Calculator, x.InputJson })
                .SingleOrDefaultAsync();

            if (entity is null)
                return new SavePresetResult(Status: SavePresetStatus.NotFound);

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

            return new SavePresetResult(Status: SavePresetStatus.Success);
        }

        /// Builds a view model for "side by side" comparison of multiple history records.
        /// Enforces a minimum/maximum number of selected records, loads the user's records, checks the calculator kind matches,
        /// "flattens" the JSON objects (input and result) into dictionaries and then aligns all distinct keys into rows.
        public async Task<HistoryCompareViewModel> CompareAsync(string userId, Guid[] ids)
        {
            ids ??= Array.Empty<Guid>();

            if (ids.Length < 2)
            {
                return new HistoryCompareViewModel
                {
                    Error = "Изберете поне 2 записа за сравнение."
                };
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
                return new HistoryCompareViewModel
                {
                    Error = "Не успях да намеря достатъчно записи за сравнение."
                };
            }

            var kind = entities[0].Calculator;
            if (entities.Any(x => x.Calculator != kind))
            {
                return new HistoryCompareViewModel
                {
                    Error = "Моля сравнявайте записи от един и същ калкулатор (напр. само Credit или само Leasing)."
                };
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

            return vm;
        }

        /// Exports history records to CSV.
        public async Task<HistoryCsvExport> ExportCsvAsync(string userId, Guid[]? ids)
        {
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
            return new HistoryCsvExport(
                Bytes: bytes,
                ContentType: "text/csv; charset=utf-8",
                FileName: fileName);
        }

        /// Deletes a single history record that belongs to the user.
        /// Loads the row by (userId, id) to guarantee ownership, deletes it, saves changes, and returns whether the deletion occurred.
        public async Task<bool> DeleteAsync(string userId, Guid id)
        {
            var entity = await _db.CalculationHistories
                .Where(x => x.UserId == userId && x.Id == id)
                .SingleOrDefaultAsync();

            if (entity is null)
                return false;

            _db.CalculationHistories.Remove(entity);
            await _db.SaveChangesAsync();
            return true;
        }

        /// Attempts to format (pretty-print) JSON for display purposes.
        /// Parses JSON and serializes it again with indentation; if parsing fails, returns the original string unchanged.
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

