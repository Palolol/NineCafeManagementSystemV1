using NineCafeWebApi.DTOs.Recommendations;

namespace NineCafeWebApi.Services.Recommendations
{
    public interface IRecommendationService
    {
        Task<SingleLevelRecommendationResponseDto> EvaluateSingleLevelAsync(EvaluateRecommendationRequestDto request);
        Task<ForwardChainResponseDto> ForwardChainAsync(ForwardChainRequestDto request);
        Task<BackwardChainResponseDto> BackwardChainAsync(BackwardChainRequestDto request);
    }
}
