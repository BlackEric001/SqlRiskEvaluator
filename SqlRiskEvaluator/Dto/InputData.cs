using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace SqlRiskEvaluator.Dto
{
    internal class InputData
    {
        [JsonPropertyName("featureNames")] 
        public string[] FeatureNames { get; set; } = [];

        [JsonPropertyName("pairwiseMatrix")] 
        public double[][] PairwiseMatrix { get; set; } = [];

        [JsonPropertyName("riskLevels")] 
        public RiskLevel[] RiskLevels { get; set; } = [];

        [JsonPropertyName("queries")] 
        public QueryRecord[] Queries { get; set; } = [];

    }
}
