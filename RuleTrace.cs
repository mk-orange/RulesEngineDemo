using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RulesEngineDemo
{
    // The individual trace details for a single evaluated rule
    public record RuleTrace(string RuleId, bool IsMatch, string DeclaredOutcome, List<string> ShrinkTargets);
}
