using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RulesEngineDemo.Rules.BlackFriday
{
    // Level 2: Primary Promotion
    public class BlackFridayPromoRule : IRule
    {
        public string RuleId => "BlackFridayPromoRule";
        public IEnumerable<string> ShrinkRules => new[] { "StandardDiscountRule" };

        public RuleResponse Evaluate(EvaluationContext context) =>
            new RuleResponse(context.Date == "Black Friday", "20%");
    }
}
