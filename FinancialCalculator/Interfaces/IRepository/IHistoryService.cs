using FinancialCalculator.Models.History;

namespace FinancialCalculator.Interfaces.IRepository
{
    /// Представлява изхода от създаване на preset от съществуващ запис в историята.
    public enum SavePresetStatus
    {
        Success = 0,
        InvalidName = 1,
        NotFound = 2
    }

    /// Обвива резултата от заявка „запази preset“, включително опционално съобщение за грешка към потребителя.
    public sealed record SavePresetResult(
        SavePresetStatus Status,
        string? ErrorMessage = null);

    /// Описва накъде трябва да навигира UI, когато потребителят избере да „използва“ запис от историята.
    public sealed record HistoryUseTargetResult(
        bool Found,
        string? Action = null,
        string? Controller = null,
        object? RouteValues = null);

    /// Представлява payload за CSV експорт, готов за връщане като файл за сваляне.
    public sealed record HistoryCsvExport(
        byte[] Bytes,
        string ContentType,
        string FileName);

    /// Обединява операции по историята на изчисленията.
    /// Контролерите трябва да делегират заявки/трансформации, свързани с историята, към този интерфейс, за да останат HTTP endpoint им „тънки“.
    public interface IHistoryService
    {
        /// Взема най-новите записи от историята за даден потребител.
        /// Изпълнява заявка, ограничена по потребител, и проектира редовете към list view model-и, подходящи за визуализация.
        Task<List<HistoryListItemViewModel>> GetListAsync(string userId, int take = 200);

        /// Зарежда единичен запис от историята за показване, включително pretty-printed JSON низове.
        /// Връща nul, ако записът не съществува или не принадлежи на потребителя.
        Task<HistoryDetailsViewModel?> GetDetailsAsync(string userId, Guid id);

        /// Определя маршрута към калкулатора при повторна употреба на запис от историята като входни данни.
        /// Намира записа и мапва вида калкулатор към controller/action и route values.
        Task<HistoryUseTargetResult> GetUseTargetAsync(string userId, Guid id);

        /// Създава нов preset за потребителя на база входния JSON, записан в историята.
        /// Валидира името, гарантира собствеността и при успех записва нов ред за preset.
        Task<SavePresetResult> SavePresetAsync(string userId, Guid historyId, string name);

        /// Изгражда view model за сравнение на няколко записа от историята от един и същ калкулатор.
        /// Зарежда до фиксиран брой записи, проверява да са сравними.
        Task<HistoryCompareViewModel> CompareAsync(string userId, Guid[] ids);

        /// Генерира CSV експорт за историята на потребителя (или за избран набор от history ids).
        /// Връща bytes на файла, content type и име на файл с timestamp, готови за връщане от контролер.
        Task<HistoryCsvExport> ExportCsvAsync(string userId, Guid[]? ids);

        /// Изтрива запис от историята, който принадлежи на потребителя.
        /// Връща true, когато редът е изтрит; false, когато записът не е намерен за потребителя.
        Task<bool> DeleteAsync(string userId, Guid id);
    }
}

