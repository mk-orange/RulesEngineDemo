using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RulesEngineDemo
{
    // The comprehensive blueprint summary detailing how a decision was arrived at
    public class ExecutionExplanation
    {
        public string FinalOutcome { get; set; } = "5%";
        public string WinningRuleId { get; set; } = "StandardDiscountRule";
        public List<RuleTrace> MatchedRules { get; set; } = new();
        public List<RuleTrace> ShrunkRules { get; set; } = new();
        public List<RuleTrace> RoutingNodes { get; set; } = new();

        public void PrintToConsole()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("==============================================================================");
            Console.WriteLine("                          RULES ENGINE TRACE REPORT                           ");
            Console.WriteLine("==============================================================================");
            Console.ResetColor();

            Console.WriteLine($"\n[WINNER]: '{WinningRuleId}' resolved with an outcome value of: ");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($">>> {FinalOutcome} <<<");
            Console.ResetColor();

            Console.WriteLine("\n[1. INITIAL MATCHES DETECTED]:");
            foreach (var r in MatchedRules)
            {
                Console.WriteLine($"  -> {r.RuleId} (Outcome: '{r.DeclaredOutcome}')");
            }

            Console.WriteLine("\n[2. SUPPRESSIONS APPLIED (SHRUNK BY DEEPER LEAF NODES)]:");
            foreach (var r in ShrunkRules)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"  ✖ {r.RuleId} was dropped because another active rule targeted it.");
                Console.ResetColor();
            }

            if (RoutingNodes.Any())
            {
                Console.WriteLine("\n[3. PASSED-THROUGH ROUTING NODES (EMPTY OUTCOMES)]:");
                foreach (var r in RoutingNodes)
                {
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.WriteLine($"  ⚪ {r.RuleId} matched but deferred calculation downward.");
                    Console.ResetColor();
                }
            }
            Console.WriteLine("==============================================================================\n");
        }
    }
}
