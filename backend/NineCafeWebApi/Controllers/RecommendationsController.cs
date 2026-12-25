using Microsoft.AspNetCore.Mvc;
using NineCafeWebApi.Authorization;
using NineCafeWebApi.DTOs.Recommendations;
using NineCafeWebApi.Services.Recommendations;

namespace NineCafeWebApi.Controllers
{
    [Route("api/recommendations")]
    [ApiController]
    [HasPermission(Perm.RECOMMENDATION_READ)]
    public class RecommendationsController : ControllerBase
    {
        private readonly IRecommendationService _recommendationService;

        public RecommendationsController(IRecommendationService recommendationService)
        {
            _recommendationService = recommendationService;
        }

        // POST: api/recommendations/evaluate (Single-Level Inference)
        [HttpPost("evaluate")]
        public async Task<ActionResult<SingleLevelRecommendationResponseDto>> Evaluate(
            [FromBody] EvaluateRecommendationRequestDto request)
        {
            var result = await _recommendationService.EvaluateSingleLevelAsync(request);
            return Ok(result);
        }

        // POST: api/recommendations/forward-chain (Data-Driven Multi-Hop Inference)
        [HttpPost("forward-chain")]
        public async Task<ActionResult<ForwardChainResponseDto>> ForwardChain(
            [FromBody] ForwardChainRequestDto request)
        {
            var result = await _recommendationService.ForwardChainAsync(request);
            return Ok(result);
        }

        // POST: api/recommendations/backward-chain (Goal-Driven Proof Search)
        [HttpPost("backward-chain")]
        public async Task<ActionResult<BackwardChainResponseDto>> BackwardChain(
            [FromBody] BackwardChainRequestDto request)
        {
            var result = await _recommendationService.BackwardChainAsync(request);
            return Ok(result);
        }
    }
}
