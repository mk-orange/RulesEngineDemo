using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RulesEngineDemo.Rules
{
    // Top Level Root
    // --- GLOBAL BASE LEVEL ---
    public class StandardDiscountRule : IRule
    {
        public string RuleId => "StandardDiscountRule";
        public IEnumerable<string> ShrinkRules => Enumerable.Empty<string>();

        public RuleResponse Evaluate(EvaluationContext context) =>
            new RuleResponse(true, "5%"); // Always matches as a baseline fallback
    }
}
