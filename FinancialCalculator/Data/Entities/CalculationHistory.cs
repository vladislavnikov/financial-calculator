using System.ComponentModel.DataAnnotations;

namespace FinancialCalculator.Data.Entities
{
    public enum CalculatorKind
    {
        Credit = 0,
        Leasing = 1,
        Refinance = 2
    }

    public class CalculationHistory
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        [MaxLength(450)]
        public string UserId { get; set; } = string.Empty;

        public CalculatorKind Calculator { get; set; }

        [MaxLength(256)]
        public string? Summary { get; set; }

        [Required]
        public string InputJson { get; set; } = "{}";

        [Required]
        public string ResultJson { get; set; } = "{}";

        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}

