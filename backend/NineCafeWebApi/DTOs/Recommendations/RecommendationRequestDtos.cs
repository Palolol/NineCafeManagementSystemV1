namespace NineCafeWebApi.DTOs.Recommendations
{
    public class EvaluateRecommendationRequestDto
    {
        public List<string> CartSkus { get; set; } = new();
    }

    public class ForwardChainRequestDto
    {
        public List<string> CartSkus { get; set; } = new();
        public int MaxDepth { get; set; } = 5;
    }

    public class BackwardChainRequestDto
    {
        public List<string> CartSkus { get; set; } = new();
        public string GoalSku { get; set; } = string.Empty;
        public int MaxDepth { get; set; } = 5;
    }
}
