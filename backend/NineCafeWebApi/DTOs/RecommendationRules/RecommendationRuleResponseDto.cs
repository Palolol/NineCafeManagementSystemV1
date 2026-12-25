namespace NineCafeWebApi.DTOs.RecommendationRules
{
    public class RecommendationRuleResponseDto
    {
        public int Id { get; set; }
        public string RuleCode { get; set; } = string.Empty;
        public string TriggerSku { get; set; } = string.Empty;
        public string TriggerProductName { get; set; } = string.Empty;
        public string TargetSku { get; set; } = string.Empty;
        public string TargetProductName { get; set; } = string.Empty;
        public int TargetStock { get; set; }
        public string TargetStatus { get; set; } = string.Empty;
        public int Priority { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "active";
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
