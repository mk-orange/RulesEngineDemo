using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RulesEngineDemo.Rules.BlackFriday
{
    // Level 3: Department Specific (Prunes the parent promo outcome)
    // --- LEVEL 3 DEPARTMENT SPECIFIC ROUTING NODES ---
    public class BlackFridayPromoRuleGrocery : IRule
    {
        public string RuleId => "BlackFridayPromoRuleGrocery";
        public IEnumerable<string> ShrinkRules => new[] { "BlackFridayPromoRule" };

        public RuleResponse Evaluate(EvaluationContext context) =>
            new RuleResponse(context.Date == "Black Friday" && context.Department == "Grocery", ""); // Empty outcome means defer to children
    }
}
