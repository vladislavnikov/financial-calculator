using FinancialCalculator.Models.History;

namespace FinancialCalculator.Interfaces.IRepository
{
    /// Represents the output of creating a preset from an existing history record.
    public enum SavePresetStatus
    {
        Success = 0,
        InvalidName = 1,
        NotFound = 2
    }

    /// Wraps the result of a "save preset" request, including an optional error message to the user.
    public sealed record SavePresetResult(
        SavePresetStatus Status,
        string? ErrorMessage = null);

    /// Describes where the UI should navigate when the user chooses to "use" a history record.
    public sealed record HistoryUseTargetResult(
        bool Found,
        string? Action = null,
        string? Controller = null,
        object? RouteValues = null);

    /// Represents a payload for CSV export, ready to be returned as a download file.
    public sealed record HistoryCsvExport(
        byte[] Bytes,
        string ContentType,
        string FileName);

    /// Combines operations for the calculation history.
    /// Controllers should delegate history-related queries/transformations to this interface to keep their HTTP endpoints "thin".
    public interface IHistoryService
    {
        /// Gets the newest history records for a given user.
        /// Executes a user-scoped query and projects rows to list view models suitable for display.
        Task<List<HistoryListItemViewModel>> GetListAsync(string userId, int take = 200);

        /// Loads a single history record for display, including pretty-printed JSON strings.
        /// Returns nul if the record does not exist or does not belong to the user.
        Task<HistoryDetailsViewModel?> GetDetailsAsync(string userId, Guid id);

        /// Determines the route to the calculator when reusing a history record as input data.
        /// Finds the record and maps the calculator type to controller/action and route values.
        Task<HistoryUseTargetResult> GetUseTargetAsync(string userId, Guid id);

        /// Creates a new preset for the user based on the input JSON stored in history.
        /// Validates the name, guarantees ownership, and on success stores a new preset row.
        Task<SavePresetResult> SavePresetAsync(string userId, Guid historyId, string name);

        /// Builds a view model for comparing multiple history records from the same calculator.
        /// Loads up to a fixed number of records and checks that they are comparable.
        Task<HistoryCompareViewModel> CompareAsync(string userId, Guid[] ids);

        /// Generates a CSV export for the user's history (or for a selected set of history ids).
        /// Returns file bytes, content type, and a timestamped file name, ready to be returned by a controller.
        Task<HistoryCsvExport> ExportCsvAsync(string userId, Guid[]? ids);

        /// Deletes a history record that belongs to the user.
        /// Returns true when the row is deleted; false when the record is not found for the user.
        Task<bool> DeleteAsync(string userId, Guid id);
    }
}

