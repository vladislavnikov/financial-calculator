namespace FinancialCalculator.Models.History
{
    public class HistoryCompareEntryViewModel
    {
        public Guid Id { get; set; }
        public DateTime CreatedUtc { get; set; }
        public string? Summary { get; set; }
    }

    public class HistoryCompareRowViewModel
    {
        public string Key { get; set; } = string.Empty;
        public List<string?> Values { get; set; } = new();
    }

    public class HistoryCompareViewModel
    {
        public string Calculator { get; set; } = string.Empty;
        public List<HistoryCompareEntryViewModel> Entries { get; set; } = new();
        public List<HistoryCompareRowViewModel> InputRows { get; set; } = new();
        public List<HistoryCompareRowViewModel> ResultRows { get; set; } = new();
        public string? Error { get; set; }
    }
}

