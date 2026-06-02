using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RulesEngineDemo.Rules.BlackFriday
{
    // --- LEVEL 4 CATEGORY LEAF NODES ---
    public class BlackFridayPromoRuleGroceryMeat : IRule
    {
        public string RuleId => "BlackFridayPromoRuleGroceryMeat";
        public IEnumerable<string> ShrinkRules => new[] { "BlackFridayPromoRuleGrocery" };
        public RuleResponse Evaluate(EvaluationContext context) =>
            new(context.Date == "Black Friday" && context.Department == "Grocery" && context.Category == "Meat & Seafood", "22%");
    }
}
