using System.ComponentModel.DataAnnotations;

namespace NineCafeWebApi.Models
{
    public class RecommendationRule
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string RuleCode { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string TriggerSku { get; set; } = string.Empty;

        public Product? TriggerProduct { get; set; }

        [Required]
        [StringLength(50)]
        public string TargetSku { get; set; } = string.Empty;

        public Product? TargetProduct { get; set; }

        // Higher value = higher priority during conflict resolution
        public int Priority { get; set; } = 1;

        [Required]
        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;

        // "active" or "inactive"
        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "active";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
