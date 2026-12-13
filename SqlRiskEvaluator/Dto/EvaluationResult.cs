using System;
using System.Collections.Generic;
using System.Text;

namespace SqlRiskEvaluator.Dto
{
    internal class EvaluationResult
    {
        public string QueryId { get; set; } = "";
        public string Description { get; set; } = "";
        public double RiskScore { get; set; }
        public string RiskLevelName { get; set; } = "";
        public string Action { get; set; } = "";
    }
}
