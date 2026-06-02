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
                .Select(rule => new { Rule = rule, Result = rule.Evaluate(context) })
                .Where(x => x.Result.IsMatch)
                .ToList();

            // 2. Aggregate every single 'shrink' command issued by the winning rules
            var rulesToSuppress = activeMatches
                .SelectMany(x => x.Rule.ShrinkRules)
                .ToHashSet();

            // 3. Prune the graph: remove any rule that was shrunk by a deeper/stricter match
            var survivingRules = activeMatches
                .Where(x => !rulesToSuppress.Contains(x.Rule.RuleId))
                .ToList();

            // 4. Eliminate routing nodes (nodes with empty strings in the diagram)
            var finalRulesWithOutcomes = survivingRules
                .Where(x => !string.IsNullOrEmpty(x.Result.Outcome))
                .ToList();

            // 5. Validation Check
            if (finalRulesWithOutcomes.Count == 0) return "5%"; // Global Fallback
            if (finalRulesWithOutcomes.Count > 1)
            {
                var conflictNames = string.Join(", ", finalRulesWithOutcomes.Select(x => x.Rule.RuleId));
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

            // 2. Identify everything to suppress/shrink
            var explicitShrinkCommands = initialMatches.SelectMany(m => m.ShrinkTargets).ToHashSet();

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
    }
}
