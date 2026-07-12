using RulesEngineDemo.Rules;
using RulesEngineDemo.Rules.BlackFriday;
using RulesEngineDemo.Rules.HolidayPromo;

namespace RulesEngineDemo
{
    class Program
    {
        static void Main(string[] args)
        {
            // Seed our runtime system node tree collection
            var activeSystemRules = new List<IRule>
            {
                new StandardDiscountRule(),
                new HolidayPromoRule(),
                new BlackFridayPromoRule(),
                new BlackFridayPromoRuleGrocery(),
                new BlackFridayPromoRuleGroceryMeat(),
                new BlackFridayPromoRuleGroceryDairy()
            };

            var engineProcessor = new RuleProcessor(activeSystemRules);

            // SCENARIO A: A nested path matching deep category restrictions inside a specific promo branch
            Console.WriteLine("Executing Scenario A: Deep leaf nested category query...\n");
            var deepContext = new EvaluationContext("Black Friday", "Grocery", "Dairy");
            //var deepTrace = engineProcessor.CalculateFinalOutcome(deepContext);
            //Console.WriteLine($"Final Outcome: {deepTrace}\n");
            var deepTrace = engineProcessor.DetermineOutcomeWithTrace(deepContext);
            deepTrace.PrintToConsole();

            // SCENARIO B: A path matching mid-tier promo requirements without narrow department overrides
            Console.WriteLine("Executing Scenario B: Higher-tier promo query (No grocery matches)...\n");
            var generalPromoContext = new EvaluationContext("Black Friday", "Industrial Goods", "None");
            //var generalTrace = engineProcessor.CalculateFinalOutcome(generalPromoContext);
            //Console.WriteLine($"Final Outcome: {generalTrace}\n");
            var generalTrace = engineProcessor.DetermineOutcomeWithTrace(generalPromoContext);
            generalTrace.PrintToConsole();

            // SCENARIO C: A department routing node matches, but no category leaf qualifies.
            // The Grocery node defers downward yet has no matching child, so it must fall
            // back to the parent Black Friday promo (20%) rather than the global baseline (5%).
            Console.WriteLine("Executing Scenario C: Matched department, no qualifying category...\n");
            var unresolvedCategoryContext = new EvaluationContext("Black Friday", "Grocery", "Produce");
            var unresolvedCategoryTrace = engineProcessor.DetermineOutcomeWithTrace(unresolvedCategoryContext);
            unresolvedCategoryTrace.PrintToConsole();

            Console.ReadLine();
        }
    }
}