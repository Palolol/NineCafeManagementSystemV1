using System.ComponentModel.DataAnnotations;

namespace NineCafeWebApi.DTOs.RecommendationRules
{
    public class CreateRecommendationRuleDto
    {
        [Required(ErrorMessage = "Rule code is required.")]
        [StringLength(50)]
        public string RuleCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trigger SKU is required.")]
        [StringLength(50)]
        public string TriggerSku { get; set; } = string.Empty;

        [Required(ErrorMessage = "Target SKU is required.")]
        [StringLength(50)]
        public string TargetSku { get; set; } = string.Empty;

        [Range(1, 1000, ErrorMessage = "Priority must be between 1 and 1000.")]
        public int Priority { get; set; } = 1;

        [Required(ErrorMessage = "Reason is required for explainability.")]
        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;

        [RegularExpression("^(active|inactive)$", ErrorMessage = "Status must be 'active' or 'inactive'.")]
        public string Status { get; set; } = "active";
    }
}
