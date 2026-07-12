using RulesEngineDemo;
using RulesEngineDemo.Rules;
using RulesEngineDemo.Rules.BlackFriday;
using RulesEngineDemo.Rules.HolidayPromo;
using Xunit;

namespace RulesEngineDemo.Tests;

public class RuleProcessorTests
{
    // Builds a processor seeded with the same rule set the demo app uses.
    private static RuleProcessor CreateProcessor() => new(new List<IRule>
    {
        new StandardDiscountRule(),
        new HolidayPromoRule(),
        new BlackFridayPromoRule(),
        new BlackFridayPromoRuleGrocery(),
        new BlackFridayPromoRuleGroceryMeat(),
        new BlackFridayPromoRuleGroceryDairy()
    });

    [Theory]
    // No promo in effect -> global baseline.
    [InlineData("Regular Tuesday", "Grocery", "Dairy", "5%")]
    [InlineData("Regular Tuesday", "Industrial Goods", "None", "5%")]
    // Holiday promo, sibling of Black Friday.
    [InlineData("Holiday", "Grocery", "Dairy", "10%")]
    [InlineData("Holiday", "Industrial Goods", "None", "10%")]
    // Black Friday, department that has no specialised routing -> parent promo.
    [InlineData("Black Friday", "Industrial Goods", "None", "20%")]
    [InlineData("Black Friday", "Electronics", "TVs", "20%")]
    // Black Friday Grocery category leaves.
    [InlineData("Black Friday", "Grocery", "Dairy", "30%")]
    [InlineData("Black Friday", "Grocery", "Meat & Seafood", "22%")]
    public void CalculateFinalOutcome_returns_expected_discount(
        string date, string department, string category, string expected)
    {
        var processor = CreateProcessor();
        var context = new EvaluationContext(date, department, category);

        Assert.Equal(expected, processor.CalculateFinalOutcome(context));
    }

    // The regression: a Grocery department match with no qualifying category used
    // to suppress the parent Black Friday promo and silently fall back to 5%.
    // It must now resolve to the parent promo (20%).
    [Theory]
    [InlineData("None")]
    [InlineData("Produce")]
    [InlineData("Bakery")]
    public void Grocery_without_matching_category_falls_back_to_parent_promo(string category)
    {
        var processor = CreateProcessor();
        var context = new EvaluationContext("Black Friday", "Grocery", category);

        Assert.Equal("20%", processor.CalculateFinalOutcome(context));
    }

    // The traced path must agree with the plain calculation.
    [Theory]
    [InlineData("Regular Tuesday", "Grocery", "Dairy", "5%")]
    [InlineData("Holiday", "Industrial Goods", "None", "10%")]
    [InlineData("Black Friday", "Industrial Goods", "None", "20%")]
    [InlineData("Black Friday", "Grocery", "None", "20%")]
    [InlineData("Black Friday", "Grocery", "Meat & Seafood", "22%")]
    [InlineData("Black Friday", "Grocery", "Dairy", "30%")]
    public void DetermineOutcomeWithTrace_agrees_with_CalculateFinalOutcome(
        string date, string department, string category, string expected)
    {
        var processor = CreateProcessor();
        var context = new EvaluationContext(date, department, category);

        var trace = processor.DetermineOutcomeWithTrace(context);

        Assert.Equal(expected, trace.FinalOutcome);
        Assert.Equal(expected, processor.CalculateFinalOutcome(context));
    }

    [Fact]
    public void DetermineOutcomeWithTrace_reports_winner_shrinks_and_routing_for_deep_leaf()
    {
        var processor = CreateProcessor();
        var context = new EvaluationContext("Black Friday", "Grocery", "Dairy");

        var trace = processor.DetermineOutcomeWithTrace(context);

        Assert.Equal("30%", trace.FinalOutcome);
        Assert.Equal("BlackFridayPromoRuleGroceryDairy", trace.WinningRuleId);

        // Standard, BlackFriday, Grocery and Dairy all match in this scenario.
        Assert.Equal(4, trace.MatchedRules.Count);

        // Baseline, parent promo and the (now superseded) Grocery routing node are
        // all shrunk by deeper matches. Grocery is shrunk by Dairy, so it is
        // reported as shrunk rather than as a passive routing node.
        var shrunk = trace.ShrunkRules.Select(r => r.RuleId).ToHashSet();
        Assert.Contains("StandardDiscountRule", shrunk);
        Assert.Contains("BlackFridayPromoRule", shrunk);
        Assert.Contains("BlackFridayPromoRuleGrocery", shrunk);
    }

    [Fact]
    public void DetermineOutcomeWithTrace_reports_grocery_as_routing_node_when_not_shrunk()
    {
        // With no qualifying category, Grocery matches but is neither shrunk nor a
        // winner -> it is surfaced as a passed-through routing node.
        var processor = CreateProcessor();
        var context = new EvaluationContext("Black Friday", "Grocery", "None");

        var trace = processor.DetermineOutcomeWithTrace(context);

        Assert.Equal("20%", trace.FinalOutcome);
        Assert.Equal("BlackFridayPromoRule", trace.WinningRuleId);
        Assert.Contains(trace.RoutingNodes, r => r.RuleId == "BlackFridayPromoRuleGrocery");
    }

    [Fact]
    public void DetermineOutcomeWithTrace_marks_fallback_winner_when_no_rule_matches()
    {
        // The "(Fallback)" branch only fires when nothing survives pruning. The
        // production StandardDiscountRule always matches, so use a rule set whose
        // sole rule does not match to reach it.
        var processor = new RuleProcessor(new IRule[]
        {
            new FixedRule("NeverMatches", "99%", isMatch: false)
        });
        var context = new EvaluationContext("Regular Tuesday", "Grocery", "Dairy");

        var trace = processor.DetermineOutcomeWithTrace(context);

        Assert.Equal("5%", trace.FinalOutcome);
        Assert.Equal("StandardDiscountRule (Fallback)", trace.WinningRuleId);
    }

    [Fact]
    public void Regular_day_resolves_to_standard_discount_rule_as_winner()
    {
        var processor = CreateProcessor();
        var context = new EvaluationContext("Regular Tuesday", "Grocery", "Dairy");

        var trace = processor.DetermineOutcomeWithTrace(context);

        Assert.Equal("5%", trace.FinalOutcome);
        Assert.Equal("StandardDiscountRule", trace.WinningRuleId);
    }

    [Fact]
    public void Grocery_routing_node_does_not_appear_as_winner_when_a_category_resolves()
    {
        var processor = CreateProcessor();
        var context = new EvaluationContext("Black Friday", "Grocery", "Meat & Seafood");

        var trace = processor.DetermineOutcomeWithTrace(context);

        Assert.Equal("22%", trace.FinalOutcome);
        Assert.Equal("BlackFridayPromoRuleGroceryMeat", trace.WinningRuleId);
    }

    [Fact]
    public void Conflicting_leaf_outcomes_throw()
    {
        // Two leaf rules deliberately match the same context without shrinking
        // each other -> the engine must surface the ambiguity rather than guess.
        var processor = new RuleProcessor(new IRule[]
        {
            new FixedRule("LeafA", "15%", isMatch: true),
            new FixedRule("LeafB", "25%", isMatch: true)
        });
        var context = new EvaluationContext("Black Friday", "Grocery", "Dairy");

        Assert.Throws<InvalidOperationException>(() => processor.CalculateFinalOutcome(context));
        Assert.Throws<InvalidOperationException>(() => processor.DetermineOutcomeWithTrace(context));
    }

    // Minimal rule used to exercise edge cases the production rules can't reach.
    private sealed class FixedRule : IRule
    {
        private readonly RuleResponse _response;

        public FixedRule(string ruleId, string outcome, bool isMatch, params string[] shrinks)
        {
            RuleId = ruleId;
            ShrinkRules = shrinks;
            _response = new RuleResponse(isMatch, outcome);
        }

        public string RuleId { get; }
        public IEnumerable<string> ShrinkRules { get; }
        public RuleResponse Evaluate(EvaluationContext context) => _response;
    }
}
