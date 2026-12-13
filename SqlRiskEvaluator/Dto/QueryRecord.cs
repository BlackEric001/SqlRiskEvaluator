using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace SqlRiskEvaluator.Dto
{
    internal class QueryRecord
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = "";

        [JsonPropertyName("description")]
        public string Description { get; set; } = "";

        [JsonPropertyName("features")]
        public double[] Features { get; set; } = Array.Empty<double>();
    }
}
