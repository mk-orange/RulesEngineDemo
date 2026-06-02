using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RulesEngineDemo.Rules.HolidayPromo
{
    // --- LEVEL 2 PRIMARY PROMO NODES ---
    public class HolidayPromoRule : IRule
    {
        public string RuleId => "HolidayPromoRule";
        public IEnumerable<string> ShrinkRules => new[] { "StandardDiscountRule" };
        public RuleResponse Evaluate(EvaluationContext context) => new(context.Date == "Holiday", "10%");
    }
}
