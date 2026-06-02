using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RulesEngineDemo.Rules;

public interface IRule
{
    string RuleId { get; }
    IEnumerable<string> ShrinkRules { get; }
    RuleResponse Evaluate(EvaluationContext context);
}