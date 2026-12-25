using Microsoft.EntityFrameworkCore;
using NineCafeWebApi.Data;
using NineCafeWebApi.DTOs.RecommendationRules;
using NineCafeWebApi.Models;

namespace NineCafeWebApi.Services.RecommendationRules
{
    public class RecommendationRuleService : IRecommendationRuleService
    {
        private readonly AppDbContext _context;

        public RecommendationRuleService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<RecommendationRuleResponseDto>> GetAllRulesAsync(string? search = null, string? status = null)
        {
            var query = _context.RecommendationRules
                .AsNoTracking()
                .Include(r => r.TriggerProduct)
                .Include(r => r.TargetProduct)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(r =>
                    r.RuleCode.ToLower().Contains(term) ||
                    r.TriggerSku.ToLower().Contains(term) ||
                    r.TargetSku.ToLower().Contains(term) ||
                    r.Reason.ToLower().Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                var normalizedStatus = status.Trim().ToLower();
                query = query.Where(r => r.Status.ToLower() == normalizedStatus);
            }

            return await query
                .OrderByDescending(r => r.Priority)
                .ThenBy(r => r.Id)
                .Select(r => ToDto(r))
                .ToListAsync();
        }

        public async Task<RecommendationRuleResponseDto?> GetRuleByIdAsync(int id)
        {
            var rule = await _context.RecommendationRules
                .AsNoTracking()
                .Include(r => r.TriggerProduct)
                .Include(r => r.TargetProduct)
                .FirstOrDefaultAsync(r => r.Id == id);

            return rule == null ? null : ToDto(rule);
        }

        public async Task<(RecommendationRuleResponseDto? Rule, string? Error, bool IsConflict)> CreateRuleAsync(CreateRecommendationRuleDto dto)
        {
            var ruleCode = dto.RuleCode.Trim().ToUpperInvariant();
            var triggerSku = dto.TriggerSku.Trim().ToUpperInvariant();
            var targetSku = dto.TargetSku.Trim().ToUpperInvariant();

            if (triggerSku == targetSku)
            {
                return (null, "Trigger SKU and Target SKU must be different.", false);
            }

            bool codeExists = await _context.RecommendationRules.AnyAsync(r => r.RuleCode == ruleCode);
            if (codeExists)
            {
                return (null, $"Rule code '{ruleCode}' already exists.", true);
            }

            var triggerExists = await _context.Products.AnyAsync(p => p.Sku == triggerSku);
            if (!triggerExists)
            {
                return (null, $"Trigger SKU '{triggerSku}' does not exist in Products.", false);
            }

            var targetExists = await _context.Products.AnyAsync(p => p.Sku == targetSku);
            if (!targetExists)
            {
                return (null, $"Target SKU '{targetSku}' does not exist in Products.", false);
            }

            var rule = new RecommendationRule
            {
                RuleCode = ruleCode,
                TriggerSku = triggerSku,
                TargetSku = targetSku,
                Priority = dto.Priority,
                Reason = dto.Reason.Trim(),
                Status = dto.Status.Trim().ToLowerInvariant(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.RecommendationRules.Add(rule);
            await _context.SaveChangesAsync();

            var created = await GetRuleByIdAsync(rule.Id);
            return (created, null, false);
        }

        public async Task<(RecommendationRuleResponseDto? Rule, string? Error, bool IsNotFound, bool IsConflict)> UpdateRuleAsync(int id, CreateRecommendationRuleDto dto)
        {
            var rule = await _context.RecommendationRules.FindAsync(id);
            if (rule == null)
            {
                return (null, $"Recommendation rule with ID {id} was not found.", true, false);
            }

            var ruleCode = dto.RuleCode.Trim().ToUpperInvariant();
            var triggerSku = dto.TriggerSku.Trim().ToUpperInvariant();
            var targetSku = dto.TargetSku.Trim().ToUpperInvariant();

            if (triggerSku == targetSku)
            {
                return (null, "Trigger SKU and Target SKU must be different.", false, false);
            }

            bool codeExists = await _context.RecommendationRules.AnyAsync(r => r.RuleCode == ruleCode && r.Id != id);
            if (codeExists)
            {
                return (null, $"Rule code '{ruleCode}' already exists.", false, true);
            }

            if (!await _context.Products.AnyAsync(p => p.Sku == triggerSku))
            {
                return (null, $"Trigger SKU '{triggerSku}' does not exist in Products.", false, false);
            }

            if (!await _context.Products.AnyAsync(p => p.Sku == targetSku))
            {
                return (null, $"Target SKU '{targetSku}' does not exist in Products.", false, false);
            }

            rule.RuleCode = ruleCode;
            rule.TriggerSku = triggerSku;
            rule.TargetSku = targetSku;
            rule.Priority = dto.Priority;
            rule.Reason = dto.Reason.Trim();
            rule.Status = dto.Status.Trim().ToLowerInvariant();
            rule.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var updated = await GetRuleByIdAsync(rule.Id);
            return (updated, null, false, false);
        }

        public async Task<bool> DeleteRuleAsync(int id)
        {
            var rule = await _context.RecommendationRules.FindAsync(id);
            if (rule == null) return false;

            _context.RecommendationRules.Remove(rule);
            await _context.SaveChangesAsync();
            return true;
        }

        private static RecommendationRuleResponseDto ToDto(RecommendationRule r) => new()
        {
            Id = r.Id,
            RuleCode = r.RuleCode,
            TriggerSku = r.TriggerSku,
            TriggerProductName = r.TriggerProduct?.Name ?? string.Empty,
            TargetSku = r.TargetSku,
            TargetProductName = r.TargetProduct?.Name ?? string.Empty,
            TargetStock = r.TargetProduct?.Stock ?? 0,
            TargetStatus = r.TargetProduct?.Status ?? string.Empty,
            Priority = r.Priority,
            Reason = r.Reason,
            Status = r.Status,
            CreatedAt = r.CreatedAt,
            UpdatedAt = r.UpdatedAt
        };
    }
}
