namespace NineCafeWebApi.DTOs.Accounting
{
    public class AccountingEntryResponseDto
    {
        public const decimal ExchangeRate = 4000m;

        public int Id { get; set; }
        public string ReferenceCode { get; set; } = string.Empty;
        public DateTime EntryDate { get; set; }
        public string EntryType { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal AmountUsd { get; set; }
        public decimal AmountKhr => Math.Round(AmountUsd * ExchangeRate, 0);
        public string PaymentMethod { get; set; } = string.Empty;
        public string? Note { get; set; }
        public string? CreatedByUsername { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
