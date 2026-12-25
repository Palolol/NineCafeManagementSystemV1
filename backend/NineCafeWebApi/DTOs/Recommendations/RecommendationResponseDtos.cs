namespace NineCafeWebApi.DTOs.Recommendations
{
    public class RecommendationItemDto
    {
        public int RuleId { get; set; }
        public string RuleCode { get; set; } = string.Empty;
        public string TriggerSku { get; set; } = string.Empty;
        public string TriggerProductName { get; set; } = string.Empty;
        public string TargetSku { get; set; } = string.Empty;
        public string TargetProductName { get; set; } = string.Empty;
        public decimal TargetPrice { get; set; }
        public int TargetStock { get; set; }
        public int Priority { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class RuleTraceEntryDto
    {
        public int RuleId { get; set; }
        public string RuleCode { get; set; } = string.Empty;
        public string TriggerSku { get; set; } = string.Empty;
        public string TargetSku { get; set; } = string.Empty;
        public int Priority { get; set; }
        public string Outcome { get; set; } = string.Empty; // "selected", "candidate", "filtered", "fired", "skipped"
        public string Detail { get; set; } = string.Empty;
    }

    public class SingleLevelRecommendationResponseDto
    {
        public string Mode { get; set; } = "single-level";
        public List<string> InitialFacts { get; set; } = new();
        public bool Abstained { get; set; }
        public string Explanation { get; set; } = string.Empty;
        public RecommendationItemDto? Recommendation { get; set; }
        public List<RecommendationItemDto> RankedCandidates { get; set; } = new();
        public List<RuleTraceEntryDto> Trace { get; set; } = new();
    }

    public class ForwardChainStepDto
    {
        public int Step { get; set; }
        public int Depth { get; set; }
        public int RuleId { get; set; }
        public string RuleCode { get; set; } = string.Empty;
        public string TriggerSku { get; set; } = string.Empty;
        public string TriggerProductName { get; set; } = string.Empty;
        public string TargetSku { get; set; } = string.Empty;
        public string TargetProductName { get; set; } = string.Empty;
        public decimal TargetPrice { get; set; }
        public int TargetStock { get; set; }
        public int Priority { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class ForwardChainResponseDto
    {
        public string Mode { get; set; } = "forward-chaining";
        public int MaxDepth { get; set; }
        public List<string> InitialFacts { get; set; } = new();
        public List<string> FinalWorkingMemory { get; set; } = new();
        public bool Abstained { get; set; }
        public string Explanation { get; set; } = string.Empty;
        public List<ForwardChainStepDto> FiringSteps { get; set; } = new();
        public List<RuleTraceEntryDto> SkippedRules { get; set; } = new();
    }

    public class BackwardChainStepDto
    {
        public int Order { get; set; }
        public int RuleId { get; set; }
        public string RuleCode { get; set; } = string.Empty;
        public string TriggerSku { get; set; } = string.Empty;
        public string TriggerProductName { get; set; } = string.Empty;
        public string TargetSku { get; set; } = string.Empty;
        public string TargetProductName { get; set; } = string.Empty;
        public int Priority { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class BackwardChainTraceEntryDto
    {
        public int Depth { get; set; }
        public string GoalSku { get; set; } = string.Empty;
        public string? RuleCode { get; set; }
        public string Status { get; set; } = string.Empty; // "proven", "base-fact", "trying-rule", "cycle", "max-depth", "filtered", "dead-end"
        public string Message { get; set; } = string.Empty;
    }

    public class BackwardChainResponseDto
    {
        public string Mode { get; set; } = "backward-chaining";
        public int MaxDepth { get; set; }
        public List<string> InitialFacts { get; set; } = new();
        public string GoalSku { get; set; } = string.Empty;
        public string GoalProductName { get; set; } = string.Empty;
        public bool IsProven { get; set; }
        public bool AlreadyInCart { get; set; }
        public bool Abstained { get; set; }
        public string Explanation { get; set; } = string.Empty;
        public List<BackwardChainStepDto> ProofChain { get; set; } = new();
        public List<BackwardChainTraceEntryDto> Trace { get; set; } = new();
    }
}
