using NineCafeWebApi.DTOs.RecommendationRules;

namespace NineCafeWebApi.Services.RecommendationRules
{
    public interface IRecommendationRuleService
    {
        Task<IEnumerable<RecommendationRuleResponseDto>> GetAllRulesAsync(string? search = null, string? status = null);
        Task<RecommendationRuleResponseDto?> GetRuleByIdAsync(int id);
        Task<(RecommendationRuleResponseDto? Rule, string? Error, bool IsConflict)> CreateRuleAsync(CreateRecommendationRuleDto dto);
        Task<(RecommendationRuleResponseDto? Rule, string? Error, bool IsNotFound, bool IsConflict)> UpdateRuleAsync(int id, CreateRecommendationRuleDto dto);
        Task<bool> DeleteRuleAsync(int id);
    }
}
