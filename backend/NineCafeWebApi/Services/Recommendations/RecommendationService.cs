using Microsoft.EntityFrameworkCore;
using NineCafeWebApi.Data;
using NineCafeWebApi.DTOs.Recommendations;
using NineCafeWebApi.Models;

namespace NineCafeWebApi.Services.Recommendations
{
    public class RecommendationService : IRecommendationService
    {
        private readonly AppDbContext _context;

        public RecommendationService(AppDbContext context)
        {
            _context = context;
        }

        // =====================================================================
        // 1. SINGLE-LEVEL INFERENCE (Matches Thesis Section 2.4.2)
        //    - No multi-hop chaining for real-time POS response
        //    - Filters: rule active, target active, stock > 0, target not in cart
        //    - Conflict resolution: Priority DESC, Rule ID ASC
        //    - Abstain principle: return empty/null if no rule qualifies
        // =====================================================================
        public async Task<SingleLevelRecommendationResponseDto> EvaluateSingleLevelAsync(EvaluateRecommendationRequestDto request)
        {
            var initialFacts = NormalizeSkus(request.CartSkus);
            var cartSet = new HashSet<string>(initialFacts, StringComparer.OrdinalIgnoreCase);

            var response = new SingleLevelRecommendationResponseDto
            {
                InitialFacts = initialFacts
            };

            if (initialFacts.Count == 0)
            {
                response.Abstained = true;
                response.Explanation = "Cart is empty. Abstaining from making a recommendation.";
                return response;
            }

            var rules = await _context.RecommendationRules
                .AsNoTracking()
                .Include(r => r.TriggerProduct)
                .Include(r => r.TargetProduct)
                .Where(r => cartSet.Contains(r.TriggerSku))
                .OrderByDescending(r => r.Priority)
                .ThenBy(r => r.Id)
                .ToListAsync();

            foreach (var rule in rules)
            {
                var filterReason = GetFilterReason(rule, cartSet);
                if (filterReason != null)
                {
                    response.Trace.Add(new RuleTraceEntryDto
                    {
                        RuleId = rule.Id,
                        RuleCode = rule.RuleCode,
                        TriggerSku = rule.TriggerSku,
                        TargetSku = rule.TargetSku,
                        Priority = rule.Priority,
                        Outcome = "filtered",
                        Detail = filterReason
                    });
                    continue;
                }

                response.RankedCandidates.Add(ToRecommendationItem(rule));
            }

            if (response.RankedCandidates.Count == 0)
            {
                response.Abstained = true;
                response.Explanation = "No active recommendation rule satisfied all constraints (active rule, active target, stock > 0, not in cart). Abstaining.";
                return response;
            }

            // Conflict resolution: first item is highest Priority, then lowest Rule ID
            var winner = response.RankedCandidates[0];
            response.Recommendation = winner;
            response.Abstained = false;
            response.Explanation = $"Selected rule {winner.RuleCode} (Priority {winner.Priority}): {winner.TriggerSku} -> {winner.TargetSku} ({winner.TargetProductName}).";

            for (int i = 0; i < response.RankedCandidates.Count; i++)
            {
                var candidate = response.RankedCandidates[i];
                response.Trace.Add(new RuleTraceEntryDto
                {
                    RuleId = candidate.RuleId,
                    RuleCode = candidate.RuleCode,
                    TriggerSku = candidate.TriggerSku,
                    TargetSku = candidate.TargetSku,
                    Priority = candidate.Priority,
                    Outcome = i == 0 ? "selected" : "candidate",
                    Detail = i == 0
                        ? $"Winner by conflict resolution (Priority={candidate.Priority}, RuleId={candidate.RuleId})."
                        : $"Valid alternative ranked #{i + 1} (Priority={candidate.Priority}, RuleId={candidate.RuleId})."
                });
            }

            return response;
        }

        // =====================================================================
        // 2. FORWARD CHAINING (Data-Driven Multi-Hop Reasoning)
        //    - Starts with Cart SKUs as initial Working Memory
        //    - Fires eligible active rules hop-by-hop up to MaxDepth
        //    - Cycle-safe & enforces active/in-stock constraints at every hop
        // =====================================================================
        public async Task<ForwardChainResponseDto> ForwardChainAsync(ForwardChainRequestDto request)
        {
            var initialFacts = NormalizeSkus(request.CartSkus);
            int maxDepth = Math.Clamp(request.MaxDepth <= 0 ? 5 : request.MaxDepth, 1, 10);

            var response = new ForwardChainResponseDto
            {
                MaxDepth = maxDepth,
                InitialFacts = initialFacts
            };

            if (initialFacts.Count == 0)
            {
                response.Abstained = true;
                response.Explanation = "Cart is empty. No initial facts available for forward chaining.";
                return response;
            }

            var allRules = await _context.RecommendationRules
                .AsNoTracking()
                .Include(r => r.TriggerProduct)
                .Include(r => r.TargetProduct)
                .OrderByDescending(r => r.Priority)
                .ThenBy(r => r.Id)
                .ToListAsync();

            var workingMemory = new HashSet<string>(initialFacts, StringComparer.OrdinalIgnoreCase);
            var orderedMemory = new List<string>(initialFacts);
            var firedRuleIds = new HashSet<int>();
            var loggedSkippedIds = new HashSet<int>();
            int stepCounter = 0;

            for (int depth = 1; depth <= maxDepth; depth++)
            {
                var newlyDerivedAtDepth = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var derivedWinnerByTarget = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                var matchingRules = allRules
                    .Where(r => workingMemory.Contains(r.TriggerSku) && !firedRuleIds.Contains(r.Id))
                    .ToList();

                foreach (var rule in matchingRules)
                {
                    if (derivedWinnerByTarget.TryGetValue(rule.TargetSku, out var winnerCode))
                    {
                        if (loggedSkippedIds.Add(rule.Id))
                        {
                            response.SkippedRules.Add(new RuleTraceEntryDto
                            {
                                RuleId = rule.Id,
                                RuleCode = rule.RuleCode,
                                TriggerSku = rule.TriggerSku,
                                TargetSku = rule.TargetSku,
                                Priority = rule.Priority,
                                Outcome = "skipped",
                                Detail = $"Target '{rule.TargetSku}' already derived at depth {depth} by higher-priority rule {winnerCode}."
                            });
                        }
                        continue;
                    }

                    var filterReason = GetFilterReason(rule, workingMemory);
                    if (filterReason != null)
                    {
                        if (loggedSkippedIds.Add(rule.Id))
                        {
                            response.SkippedRules.Add(new RuleTraceEntryDto
                            {
                                RuleId = rule.Id,
                                RuleCode = rule.RuleCode,
                                TriggerSku = rule.TriggerSku,
                                TargetSku = rule.TargetSku,
                                Priority = rule.Priority,
                                Outcome = "filtered",
                                Detail = filterReason
                            });
                        }
                        continue;
                    }

                    firedRuleIds.Add(rule.Id);
                    newlyDerivedAtDepth.Add(rule.TargetSku);
                    derivedWinnerByTarget[rule.TargetSku] = rule.RuleCode;
                    stepCounter++;

                    response.FiringSteps.Add(new ForwardChainStepDto
                    {
                        Step = stepCounter,
                        Depth = depth,
                        RuleId = rule.Id,
                        RuleCode = rule.RuleCode,
                        TriggerSku = rule.TriggerSku,
                        TriggerProductName = rule.TriggerProduct?.Name ?? string.Empty,
                        TargetSku = rule.TargetSku,
                        TargetProductName = rule.TargetProduct?.Name ?? string.Empty,
                        TargetPrice = rule.TargetProduct?.Price ?? 0,
                        TargetStock = rule.TargetProduct?.Stock ?? 0,
                        Priority = rule.Priority,
                        Reason = rule.Reason
                    });
                }

                if (newlyDerivedAtDepth.Count == 0)
                {
                    break;
                }

                foreach (var sku in newlyDerivedAtDepth)
                {
                    workingMemory.Add(sku);
                    orderedMemory.Add(sku);
                }
            }

            response.FinalWorkingMemory = orderedMemory;

            if (response.FiringSteps.Count == 0)
            {
                response.Abstained = true;
                response.Explanation = "Forward chaining derived no new recommendations from the current cart facts. Abstaining.";
            }
            else
            {
                int reachedDepth = response.FiringSteps.Max(s => s.Depth);
                response.Abstained = false;
                response.Explanation = $"Forward chaining fired {response.FiringSteps.Count} rule(s) across {reachedDepth} hop(s), expanding working memory from {initialFacts.Count} to {orderedMemory.Count} fact(s).";
            }

            return response;
        }

        // =====================================================================
        // 3. BACKWARD CHAINING (Goal-Driven Proof Search)
        //    - Starts from a target GoalSku and searches backward for a proof
        //      path supported by the Cart SKUs (initial facts)
        //    - Handles cycles, maxDepth, inactive rules, and stock/status checks
        // =====================================================================
        public async Task<BackwardChainResponseDto> BackwardChainAsync(BackwardChainRequestDto request)
        {
            var initialFacts = NormalizeSkus(request.CartSkus);
            var cartSet = new HashSet<string>(initialFacts, StringComparer.OrdinalIgnoreCase);
            var goalSku = (request.GoalSku ?? string.Empty).Trim().ToUpperInvariant();
            int maxDepth = Math.Clamp(request.MaxDepth <= 0 ? 5 : request.MaxDepth, 1, 10);

            var response = new BackwardChainResponseDto
            {
                MaxDepth = maxDepth,
                InitialFacts = initialFacts,
                GoalSku = goalSku
            };

            if (string.IsNullOrWhiteSpace(goalSku))
            {
                response.Abstained = true;
                response.Explanation = "Goal SKU is required for backward chaining.";
                return response;
            }

            var products = await _context.Products
                .AsNoTracking()
                .ToDictionaryAsync(p => p.Sku, StringComparer.OrdinalIgnoreCase);

            if (!products.TryGetValue(goalSku, out var goalProduct))
            {
                response.Abstained = true;
                response.Explanation = $"Goal SKU '{goalSku}' does not exist in Products.";
                response.Trace.Add(new BackwardChainTraceEntryDto
                {
                    Depth = 0,
                    GoalSku = goalSku,
                    Status = "filtered",
                    Message = $"Goal SKU '{goalSku}' was not found."
                });
                return response;
            }

            response.GoalProductName = goalProduct.Name;

            if (cartSet.Contains(goalSku))
            {
                response.IsProven = true;
                response.AlreadyInCart = true;
                response.Abstained = false;
                response.Explanation = $"Goal '{goalSku}' ({goalProduct.Name}) is already present in the cart as a base fact.";
                response.Trace.Add(new BackwardChainTraceEntryDto
                {
                    Depth = 0,
                    GoalSku = goalSku,
                    Status = "base-fact",
                    Message = $"Goal '{goalSku}' is already in the cart."
                });
                return response;
            }

            if (!string.Equals(goalProduct.Status, "active", StringComparison.OrdinalIgnoreCase))
            {
                response.Abstained = true;
                response.Explanation = $"Cannot recommend goal '{goalSku}' ({goalProduct.Name}) because the product is inactive.";
                response.Trace.Add(new BackwardChainTraceEntryDto
                {
                    Depth = 0,
                    GoalSku = goalSku,
                    Status = "filtered",
                    Message = $"Goal product '{goalSku}' has status '{goalProduct.Status}' (must be active)."
                });
                return response;
            }

            if (goalProduct.Stock <= 0)
            {
                response.Abstained = true;
                response.Explanation = $"Cannot recommend goal '{goalSku}' ({goalProduct.Name}) because it is out of stock (stock = {goalProduct.Stock}).";
                response.Trace.Add(new BackwardChainTraceEntryDto
                {
                    Depth = 0,
                    GoalSku = goalSku,
                    Status = "filtered",
                    Message = $"Goal product '{goalSku}' is out of stock (stock = {goalProduct.Stock})."
                });
                return response;
            }

            var allRules = await _context.RecommendationRules
                .AsNoTracking()
                .Include(r => r.TriggerProduct)
                .Include(r => r.TargetProduct)
                .OrderByDescending(r => r.Priority)
                .ThenBy(r => r.Id)
                .ToListAsync();

            var rulesByTarget = allRules
                .GroupBy(r => r.TargetSku, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

            var visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var (proven, steps) = ProveGoal(goalSku, 0, maxDepth, cartSet, visiting, rulesByTarget, response.Trace);

            if (!proven)
            {
                response.IsProven = false;
                response.Abstained = true;
                response.Explanation = $"Goal '{goalSku}' ({goalProduct.Name}) could not be proven from the current cart facts. Abstaining.";
                return response;
            }

            for (int i = 0; i < steps.Count; i++)
            {
                steps[i].Order = i + 1;
            }

            response.IsProven = true;
            response.Abstained = false;
            response.ProofChain = steps;
            var chainSummary = string.Join(" -> ",
                new[] { steps[0].TriggerSku }.Concat(steps.Select(s => s.TargetSku)));
            response.Explanation = $"Goal '{goalSku}' ({goalProduct.Name}) is PROVEN in {steps.Count} step(s): {chainSummary}.";
            return response;
        }

        private static (bool Proven, List<BackwardChainStepDto> Steps) ProveGoal(
            string currentGoal,
            int depth,
            int maxDepth,
            HashSet<string> baseFacts,
            HashSet<string> visiting,
            Dictionary<string, List<RecommendationRule>> rulesByTarget,
            List<BackwardChainTraceEntryDto> trace)
        {
            if (baseFacts.Contains(currentGoal))
            {
                trace.Add(new BackwardChainTraceEntryDto
                {
                    Depth = depth,
                    GoalSku = currentGoal,
                    Status = "base-fact",
                    Message = $"Base fact found in cart: '{currentGoal}'."
                });
                return (true, new List<BackwardChainStepDto>());
            }

            if (depth >= maxDepth)
            {
                trace.Add(new BackwardChainTraceEntryDto
                {
                    Depth = depth,
                    GoalSku = currentGoal,
                    Status = "max-depth",
                    Message = $"Reached maximum search depth ({maxDepth}) while checking '{currentGoal}'."
                });
                return (false, new List<BackwardChainStepDto>());
            }

            if (!visiting.Add(currentGoal))
            {
                trace.Add(new BackwardChainTraceEntryDto
                {
                    Depth = depth,
                    GoalSku = currentGoal,
                    Status = "cycle",
                    Message = $"Cycle detected at '{currentGoal}'. Skipping branch."
                });
                return (false, new List<BackwardChainStepDto>());
            }

            if (!rulesByTarget.TryGetValue(currentGoal, out var candidateRules) || candidateRules.Count == 0)
            {
                visiting.Remove(currentGoal);
                trace.Add(new BackwardChainTraceEntryDto
                {
                    Depth = depth,
                    GoalSku = currentGoal,
                    Status = "dead-end",
                    Message = $"No rules conclude '{currentGoal}'."
                });
                return (false, new List<BackwardChainStepDto>());
            }

            foreach (var rule in candidateRules)
            {
                if (!string.Equals(rule.Status, "active", StringComparison.OrdinalIgnoreCase))
                {
                    trace.Add(new BackwardChainTraceEntryDto
                    {
                        Depth = depth,
                        GoalSku = currentGoal,
                        RuleCode = rule.RuleCode,
                        Status = "filtered",
                        Message = $"Rule {rule.RuleCode} is inactive."
                    });
                    continue;
                }

                // For intermediate nodes (depth > 0), enforce active & in-stock constraints too
                if (depth > 0 && rule.TargetProduct != null)
                {
                    if (!string.Equals(rule.TargetProduct.Status, "active", StringComparison.OrdinalIgnoreCase))
                    {
                        trace.Add(new BackwardChainTraceEntryDto
                        {
                            Depth = depth,
                            GoalSku = currentGoal,
                            RuleCode = rule.RuleCode,
                            Status = "filtered",
                            Message = $"Intermediate product '{rule.TargetSku}' is inactive."
                        });
                        continue;
                    }

                    if (rule.TargetProduct.Stock <= 0)
                    {
                        trace.Add(new BackwardChainTraceEntryDto
                        {
                            Depth = depth,
                            GoalSku = currentGoal,
                            RuleCode = rule.RuleCode,
                            Status = "filtered",
                            Message = $"Intermediate product '{rule.TargetSku}' is out of stock."
                        });
                        continue;
                    }
                }

                trace.Add(new BackwardChainTraceEntryDto
                {
                    Depth = depth,
                    GoalSku = currentGoal,
                    RuleCode = rule.RuleCode,
                    Status = "trying-rule",
                    Message = $"Trying {rule.RuleCode} (Priority {rule.Priority}): need '{rule.TriggerSku}' to prove '{rule.TargetSku}'."
                });

                var (subProven, subSteps) = ProveGoal(
                    rule.TriggerSku,
                    depth + 1,
                    maxDepth,
                    baseFacts,
                    visiting,
                    rulesByTarget,
                    trace);

                if (subProven)
                {
                    subSteps.Add(new BackwardChainStepDto
                    {
                        RuleId = rule.Id,
                        RuleCode = rule.RuleCode,
                        TriggerSku = rule.TriggerSku,
                        TriggerProductName = rule.TriggerProduct?.Name ?? string.Empty,
                        TargetSku = rule.TargetSku,
                        TargetProductName = rule.TargetProduct?.Name ?? string.Empty,
                        Priority = rule.Priority,
                        Reason = rule.Reason
                    });

                    trace.Add(new BackwardChainTraceEntryDto
                    {
                        Depth = depth,
                        GoalSku = currentGoal,
                        RuleCode = rule.RuleCode,
                        Status = "proven",
                        Message = $"Proved '{currentGoal}' via rule {rule.RuleCode}."
                    });

                    visiting.Remove(currentGoal);
                    return (true, subSteps);
                }
            }

            visiting.Remove(currentGoal);
            trace.Add(new BackwardChainTraceEntryDto
            {
                Depth = depth,
                GoalSku = currentGoal,
                Status = "dead-end",
                Message = $"All candidate rules for '{currentGoal}' failed."
            });
            return (false, new List<BackwardChainStepDto>());
        }

        private static string? GetFilterReason(RecommendationRule rule, HashSet<string> excludedSkus)
        {
            if (!string.Equals(rule.Status, "active", StringComparison.OrdinalIgnoreCase))
            {
                return $"Rule status is '{rule.Status}' (must be active).";
            }

            if (rule.TargetProduct == null)
            {
                return $"Target product '{rule.TargetSku}' does not exist.";
            }

            if (!string.Equals(rule.TargetProduct.Status, "active", StringComparison.OrdinalIgnoreCase))
            {
                return $"Target product '{rule.TargetSku}' status is '{rule.TargetProduct.Status}' (must be active).";
            }

            if (rule.TargetProduct.Stock <= 0)
            {
                return $"Target product '{rule.TargetSku}' is out of stock (stock = {rule.TargetProduct.Stock}).";
            }

            if (excludedSkus.Contains(rule.TargetSku))
            {
                return $"Target product '{rule.TargetSku}' is already in cart / working memory.";
            }

            return null;
        }

        private static RecommendationItemDto ToRecommendationItem(RecommendationRule rule) => new()
        {
            RuleId = rule.Id,
            RuleCode = rule.RuleCode,
            TriggerSku = rule.TriggerSku,
            TriggerProductName = rule.TriggerProduct?.Name ?? string.Empty,
            TargetSku = rule.TargetSku,
            TargetProductName = rule.TargetProduct?.Name ?? string.Empty,
            TargetPrice = rule.TargetProduct?.Price ?? 0,
            TargetStock = rule.TargetProduct?.Stock ?? 0,
            Priority = rule.Priority,
            Reason = rule.Reason
        };

        private static List<string> NormalizeSkus(IEnumerable<string>? skus)
        {
            if (skus == null) return new List<string>();
            return skus
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim().ToUpperInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
