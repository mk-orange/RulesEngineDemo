# RulesEngineDemo

A small .NET 8 console application demonstrating a **hierarchical rules engine** for
calculating retail discounts. Rules are arranged as a tree of nodes; deeper, more
specific rules override (`shrink`) broader ones. The engine resolves a single winning
discount and can produce a full trace explaining how it got there.

This is a learning/demo project, not a library or service.

## Building and running

```sh
# from the repository root
dotnet run --project RulesEngineDemo
```

The program runs two demo scenarios and prints a trace report for each, then waits
for a key press (`Console.ReadLine`).

## Running the tests

```sh
dotnet test RulesEngineDemo.Tests
```

## How it works

### The input

Evaluation starts from an `EvaluationContext` — a record of `(Date, Department,
Category)` describing the purchase being priced.

### The rules

Each rule implements `IRule`:

| Member | Meaning |
| --- | --- |
| `RuleId` | Unique identifier. |
| `ShrinkRules` | Ids of rules this one suppresses when it matches. |
| `Evaluate(context)` | Returns a `RuleResponse(IsMatch, Outcome)`. |

A rule's `Outcome` is the discount it grants (e.g. `"20%"`). An **empty** outcome marks
a **routing node** — a rule that matches only to defer the decision to its children
(for example, "this is the Grocery department, look at the category").

### The rule tree

```
StandardDiscountRule           always matches  -> 5%   (global baseline)
├── HolidayPromoRule           Date = Holiday  -> 10%   (shrinks Standard)
└── BlackFridayPromoRule       Date = Black Friday -> 20%   (shrinks Standard)
    └── ...Grocery             + Dept = Grocery -> "" routing  (shrinks BlackFriday)
        ├── ...GroceryMeat     + Category = Meat & Seafood -> 22%  (shrinks Grocery)
        └── ...GroceryDairy    + Category = Dairy          -> 30%  (shrinks Grocery)
```

(See `Diagram.png` for the visual version.)

### The algorithm (`RuleProcessor`)

Two entry points share the same logic:

- `CalculateFinalOutcome(context)` → returns the discount string.
- `DetermineOutcomeWithTrace(context)` → returns an `ExecutionExplanation` (winner,
  matched rules, suppressed rules, routing nodes) which can `PrintToConsole()`.

Resolution steps:

1. **Evaluate** every rule; keep the matches.
2. **Suppress** — collect the `ShrinkRules` of every *effective* match and prune those
   targets (a deeper match knocks out its parent).
3. **Drop routing nodes** — matched rules with an empty outcome produce no result.
4. **Select the survivor** — exactly one outcome should remain.
   - zero survivors → `"5%"` fallback,
   - more than one → an `InvalidOperationException` (ambiguous configuration).

### Effective matches and the routing-node fix

A shrink command is only honoured when it comes from an **effective** match. A match is
effective if it declares a real outcome, *or* it is a routing node that is itself shrunk
by an effective match (i.e. one of its children actually resolved). This is computed to
a fixed point so chains of routing nodes propagate correctly.

This closes an edge case in the original implementation: a department routing node
(e.g. Grocery) would suppress its parent promo **even when no child category matched**,
silently dropping the result to the 5% baseline. With the fix, *Black Friday / Grocery /*
*\<no qualifying category\>* correctly falls back to the parent promo (20%) instead of 5%.

## Worked examples

| Date | Department | Category | Outcome | Why |
| --- | --- | --- | --- | --- |
| Regular day | any | any | **5%** | only the baseline matches |
| Holiday | any | any | **10%** | Holiday promo, shrinks baseline |
| Black Friday | Industrial Goods | None | **20%** | parent promo, no Grocery routing |
| Black Friday | Grocery | Meat & Seafood | **22%** | category leaf |
| Black Friday | Grocery | Dairy | **30%** | category leaf |
| Black Friday | Grocery | None | **20%** | Grocery matched but no category → parent promo |

## Project layout

| Path | Role |
| --- | --- |
| `EvaluationContext.cs` | Input record `(Date, Department, Category)`. |
| `Rules/IRule.cs` | Rule contract. |
| `RuleResponse.cs` | A rule's output `(IsMatch, Outcome)`. |
| `Rules/` | The concrete rule tree (Standard, Holiday, Black Friday + Grocery leaves). |
| `RuleProcessor.cs` | The engine. |
| `ExecutionExplanation.cs`, `RuleTrace.cs` | Trace report model and console printer. |
| `Program.cs` | Entry point with the demo scenarios. |
| `RulesEngineDemo.Tests/` | xUnit tests covering every scenario above. |
