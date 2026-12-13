using System;
using System.Collections.Generic;
using System.Text;

namespace SqlRiskEvaluator.Dto
{
    internal class AhpResult
    {
        public double[] Weights { get; set; } = [];
        public double LambdaMax { get; set; }
        public double CI { get; set; }
        public double CR { get; set; }
        public bool IsConsistent => CR <= 0.10;
    }
}
