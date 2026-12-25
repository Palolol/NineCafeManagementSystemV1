using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NineCafeWebApi.Models
{
    public class AccountingEntry
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string ReferenceCode { get; set; } = string.Empty;

        public DateTime EntryDate { get; set; } = DateTime.UtcNow.Date;

        // "income", "expense", or "withdrawal"
        [Required]
        [StringLength(20)]
        public string EntryType { get; set; } = "income";

        [Required]
        [StringLength(80)]
        public string Category { get; set; } = string.Empty;

        [Required]
        [StringLength(250)]
        public string Description { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal AmountUsd { get; set; }

        // "cash", "aba_khqr", "card", or "bank"
        [Required]
        [StringLength(30)]
        public string PaymentMethod { get; set; } = "cash";

        [StringLength(500)]
        public string? Note { get; set; }

        public int? CreatedByUserId { get; set; }
        public User? CreatedByUser { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
