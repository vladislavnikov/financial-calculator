namespace FinancialCalculator.Models.History
{
    public class HistoryListItemViewModel
    {
        public Guid Id { get; set; }
        public string Calculator { get; set; } = string.Empty;
        public string? Summary { get; set; }
        public DateTime CreatedUtc { get; set; }
    }

    public class HistoryDetailsViewModel
    {
        public Guid Id { get; set; }
        public string Calculator { get; set; } = string.Empty;
        public string? Summary { get; set; }
        public DateTime CreatedUtc { get; set; }
        public string InputJsonPretty { get; set; } = "{}";
        public string ResultJsonPretty { get; set; } = "{}";
    }
}

