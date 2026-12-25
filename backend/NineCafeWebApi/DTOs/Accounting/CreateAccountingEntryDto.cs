using System.ComponentModel.DataAnnotations;

namespace NineCafeWebApi.DTOs.Accounting
{
    public class CreateAccountingEntryDto
    {
        [Required(ErrorMessage = "Reference code is required.")]
        [StringLength(50)]
        public string ReferenceCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Entry date is required.")]
        public DateTime EntryDate { get; set; }

        [Required(ErrorMessage = "Entry type is required.")]
        [RegularExpression("^(income|expense|withdrawal)$", ErrorMessage = "EntryType must be 'income', 'expense', or 'withdrawal'.")]
        public string EntryType { get; set; } = "income";

        [Required(ErrorMessage = "Category is required.")]
        [StringLength(80)]
        public string Category { get; set; } = string.Empty;

        [Required(ErrorMessage = "Description is required.")]
        [StringLength(250)]
        public string Description { get; set; } = string.Empty;

        [Range(0.01, 10000000, ErrorMessage = "Amount must be greater than 0.")]
        public decimal AmountUsd { get; set; }

        [Required]
        [RegularExpression("^(cash|aba_khqr|card|bank)$", ErrorMessage = "PaymentMethod must be 'cash', 'aba_khqr', 'card', or 'bank'.")]
        public string PaymentMethod { get; set; } = "cash";

        [StringLength(500)]
        public string? Note { get; set; }
    }
}
