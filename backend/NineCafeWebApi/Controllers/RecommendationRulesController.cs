using Microsoft.AspNetCore.Mvc;
using NineCafeWebApi.Authorization;
using NineCafeWebApi.DTOs.RecommendationRules;
using NineCafeWebApi.Services.RecommendationRules;

namespace NineCafeWebApi.Controllers
{
    [Route("api/recommendation-rules")]
    [ApiController]
    [HasPermission(Perm.RULE_READ)]
    public class RecommendationRulesController : ControllerBase
    {
        private readonly IRecommendationRuleService _ruleService;

        public RecommendationRulesController(IRecommendationRuleService ruleService)
        {
            _ruleService = ruleService;
        }

        // GET: api/recommendation-rules?search=&status=
        [HttpGet]
        public async Task<ActionResult<IEnumerable<RecommendationRuleResponseDto>>> GetRules(
            [FromQuery] string? search = null,
            [FromQuery] string? status = null)
        {
            var rules = await _ruleService.GetAllRulesAsync(search, status);
            return Ok(rules);
        }

        // GET: api/recommendation-rules/5
        [HttpGet("{id}")]
        public async Task<ActionResult<RecommendationRuleResponseDto>> GetRule(int id)
        {
            var rule = await _ruleService.GetRuleByIdAsync(id);
            if (rule == null)
            {
                return NotFound(new { message = $"Recommendation rule with ID {id} was not found." });
            }
            return Ok(rule);
        }

        // POST: api/recommendation-rules
        [HttpPost]
        [HasPermission(Perm.RULE_CREATE)]
        public async Task<ActionResult<RecommendationRuleResponseDto>> CreateRule([FromBody] CreateRecommendationRuleDto dto)
        {
            var (rule, error, isConflict) = await _ruleService.CreateRuleAsync(dto);
            if (error != null)
            {
                return isConflict
                    ? Conflict(new { message = error })
                    : BadRequest(new { message = error });
            }

            return CreatedAtAction(nameof(GetRule), new { id = rule!.Id }, rule);
        }

        // PUT: api/recommendation-rules/5
        [HttpPut("{id}")]
        [HasPermission(Perm.RULE_UPDATE)]
        public async Task<ActionResult<RecommendationRuleResponseDto>> UpdateRule(int id, [FromBody] CreateRecommendationRuleDto dto)
        {
            var (rule, error, isNotFound, isConflict) = await _ruleService.UpdateRuleAsync(id, dto);
            if (error != null)
            {
                if (isNotFound) return NotFound(new { message = error });
                if (isConflict) return Conflict(new { message = error });
                return BadRequest(new { message = error });
            }

            return Ok(rule);
        }

        // DELETE: api/recommendation-rules/5
        [HttpDelete("{id}")]
        [HasPermission(Perm.RULE_DELETE)]
        public async Task<IActionResult> DeleteRule(int id)
        {
            var deleted = await _ruleService.DeleteRuleAsync(id);
            if (!deleted)
            {
                return NotFound(new { message = $"Recommendation rule with ID {id} was not found." });
            }

            return NoContent();
        }
    }
}
