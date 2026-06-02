using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RulesEngineDemo;

// The data payload passed to the engine for evaluation
public record EvaluationContext(string Date, string Department, string Category);