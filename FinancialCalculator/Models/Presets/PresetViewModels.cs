namespace FinancialCalculator.Models.Presets
{
    public class PresetListItemViewModel
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Calculator { get; set; } = string.Empty;
        public DateTime UpdatedUtc { get; set; }
    }
}

