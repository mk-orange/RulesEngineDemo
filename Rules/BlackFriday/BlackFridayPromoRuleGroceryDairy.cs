using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RulesEngineDemo.Rules.BlackFriday
{
    // Level 4: Category Specific (Leaf Node)
    public class BlackFridayPromoRuleGroceryDairy : IRule
    {
        public string RuleId => "BlackFridayPromoRuleGroceryDairy";
        // Shrinks the department block and sibling rules if it matches
        public IEnumerable<string> ShrinkRules => new[] { "BlackFridayPromoRuleGrocery" };

        public RuleResponse Evaluate(EvaluationContext context) =>
            new RuleResponse(
                context.Date == "Black Friday" &&
                context.Department == "Grocery" &&
                context.Category == "Dairy",
                "30%"
            );
    }
}
