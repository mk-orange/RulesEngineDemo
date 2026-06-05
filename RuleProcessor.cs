using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RulesEngineDemo.Rules;

namespace RulesEngineDemo
{
    public class RuleProcessor
    {
        private readonly IEnumerable<IRule> _allRules;

        public RuleProcessor(IEnumerable<IRule> allRules)
        {
            _allRules = allRules;
        }

        public string CalculateFinalOutcome(EvaluationContext context)
        {
            // 1. Get all rules whose conditions are completely satisfied
            var activeMatches = _allRules
                .Select(rule => new MatchInfo(rule.RuleId, rule.Evaluate(context), rule.ShrinkRules.ToList()))
                .Where(x => x.Result.IsMatch)
                .ToList();

            // 2. Aggregate every 'shrink' command issued by *effective* matches
            //    (a routing node only suppresses its parent when one of its
            //    children actually resolved to an outcome — see ComputeSuppressions)
            var rulesToSuppress = ComputeSuppressions(activeMatches);

            // 3. Prune the graph: remove any rule that was shrunk by a deeper/stricter match
            var survivingRules = activeMatches
                .Where(x => !rulesToSuppress.Contains(x.RuleId))
                .ToList();

            // 4. Eliminate routing nodes (nodes with empty strings in the diagram)
            var finalRulesWithOutcomes = survivingRules
                .Where(x => !string.IsNullOrEmpty(x.Result.Outcome))
                .ToList();

            // 5. Validation Check
            if (finalRulesWithOutcomes.Count == 0) return "5%"; // Global Fallback
            if (finalRulesWithOutcomes.Count > 1)
            {
                var conflictNames = string.Join(", ", finalRulesWithOutcomes.Select(x => x.RuleId));
                throw new InvalidOperationException(
                    $"Diagram Configuration Error: Multiple matching leaf outcomes detected: {conflictNames}");
            }

            return finalRulesWithOutcomes.First().Result.Outcome;
        }

        public ExecutionExplanation DetermineOutcomeWithTrace(EvaluationContext context)
        {
            var explanation = new ExecutionExplanation();

            // 1. Evaluate everything to check matches
            var totalEvaluations = _allRules.Select(rule =>
            {
                var res = rule.Evaluate(context);
                return new RuleTrace(rule.RuleId, res.IsMatch, res.Outcome, rule.ShrinkRules.ToList());
            }).ToList();

            var initialMatches = totalEvaluations.Where(e => e.IsMatch).ToList();
            explanation.MatchedRules.AddRange(initialMatches);

            // 2. Identify everything to suppress/shrink. Only *effective* matches
            //    contribute their shrink commands: a routing node (empty outcome)
            //    suppresses its parent only when one of its children resolved to an
            //    outcome, so a department match with no qualifying category falls
            //    back to the parent promo instead of the global baseline.
            var explicitShrinkCommands = ComputeSuppressions(
                initialMatches
                    .Select(m => new MatchInfo(m.RuleId, new RuleResponse(true, m.DeclaredOutcome), m.ShrinkTargets))
                    .ToList());

            // 3. Prune the collections into survival structures
            foreach (var match in initialMatches)
            {
                if (explicitShrinkCommands.Contains(match.RuleId))
                {
                    explanation.ShrunkRules.Add(match);
                }
                else if (string.IsNullOrEmpty(match.DeclaredOutcome))
                {
                    explanation.RoutingNodes.Add(match);
                }
            }

            // Get final valid survivors
            var survivors = initialMatches
                .Where(m => !explicitShrinkCommands.Contains(m.RuleId) && !string.IsNullOrEmpty(m.DeclaredOutcome))
                .ToList();

            // 4. Handle unique selection logic or fallback safely
            if (!survivors.Any())
            {
                explanation.FinalOutcome = "5%";
                explanation.WinningRuleId = "StandardDiscountRule (Fallback)";
                return explanation;
            }

            if (survivors.Count > 1)
            {
                var names = string.Join(", ", survivors.Select(s => s.RuleId));
                throw new InvalidOperationException(
                    $"Ambiguity Exception: Multiple structural outcomes survived pruning: {names}");
            }

            var winningNode = survivors.First();
            explanation.FinalOutcome = winningNode.DeclaredOutcome;
            explanation.WinningRuleId = winningNode.RuleId;

            return explanation;
        }

        // Computes the set of RuleIds that should be suppressed, honoring shrink
        // commands only from "effective" matches.
        //
        // A match is effective when it either:
        //   * declares a real (non-empty) outcome — a genuine leaf/level, or
        //   * is a routing node (empty outcome) that is itself shrunk by another
        //     effective match — i.e. one of its children actually resolved.
        //
        // This is resolved to a fixed point so chains of routing nodes propagate
        // correctly. The previous implementation applied a routing node's shrink
        // command unconditionally, which let a matched-but-unresolved department
        // node suppress its parent promo and silently drop to the 5% baseline.
        private static HashSet<string> ComputeSuppressions(IReadOnlyCollection<MatchInfo> matches)
        {
            var effective = matches
                .Where(m => !string.IsNullOrEmpty(m.Result.Outcome))
                .Select(m => m.RuleId)
                .ToHashSet();

            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (var node in matches)
                {
                    if (effective.Contains(node.RuleId)) continue;

                    bool targetedByEffective = matches.Any(
                        m => effective.Contains(m.RuleId) && m.ShrinkTargets.Contains(node.RuleId));

                    if (targetedByEffective)
                    {
                        effective.Add(node.RuleId);
                        changed = true;
                    }
                }
            }

            return matches
                .Where(m => effective.Contains(m.RuleId))
                .SelectMany(m => m.ShrinkTargets)
                .ToHashSet();
        }

        // Internal view of a matched rule used while resolving suppressions.
        private sealed record MatchInfo(string RuleId, RuleResponse Result, IReadOnlyList<string> ShrinkTargets);
    }
}
