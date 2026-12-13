using SqlRiskEvaluator.Dto;
using System;
using System.Collections.Generic;
using System.Text;

namespace SqlRiskEvaluator.Model
{
    internal static class Mai
    {
        // Случайные индексы согласованности Саати (RI) для n = 1..15
        internal static readonly double[] RandomIndex =
        {
            0, 0, 0.58, 0.90, 1.12, 1.24, 1.32, 1.41,
            1.45, 1.49, 1.51, 1.48, 1.56, 1.57, 1.59
        };

        /// <summary>
        /// Вычисление весов методом нормализации столбцов
        /// и усреднения строк (аппроксимация собственного вектора).
        /// Также вычисляется λ_max, CI, CR.
        /// </summary>
        internal static AhpResult ComputeAhp(double[][] matrix)
        {
            int n = matrix.Length;

            // ── Шаг 1: Нормализация столбцов ──
            double[] colSums = new double[n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    colSums[j] += matrix[i][j];

            double[][] normalized = new double[n][];
            for (int i = 0; i < n; i++)
            {
                normalized[i] = new double[n];
                for (int j = 0; j < n; j++)
                    normalized[i][j] = matrix[i][j] / colSums[j];
            }

            // ── Шаг 2: Усреднение строк → веса ──
            double[] weights = new double[n];
            for (int i = 0; i < n; i++)
                weights[i] = normalized[i].Average();

            // ── Шаг 3: λ_max ──
            // Aw = A * w
            double[] Aw = new double[n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    Aw[i] += matrix[i][j] * weights[j];

            // λ_max = (1/n) * Σ (Aw_i / w_i)
            double lambdaMax = 0;
            for (int i = 0; i < n; i++)
                lambdaMax += Aw[i] / weights[i];
            lambdaMax /= n;

            // ── Шаг 4: Индекс и отношение согласованности ──
            double ci = (lambdaMax - n) / (n - 1);
            double ri = (n >= 2 && n <= RandomIndex.Length) ? RandomIndex[n - 1] : 1.49;
            double cr = (ri > 0) ? ci / ri : 0;

            return new AhpResult
            {
                Weights = weights,
                LambdaMax = lambdaMax,
                CI = ci,
                CR = cr
            };
        }

        internal static List<EvaluationResult> EvaluateQueries(
            InputData data, double[] weights)
        {
            var results = new List<EvaluationResult>();

            foreach (var q in data.Queries)
            {
                // R(Q) = Σ w_i * x_i  (иерархический синтез Саати)
                double risk = 0;
                for (int i = 0; i < weights.Length; i++)
                    risk += weights[i] * q.Features[i];
                risk = Math.Round(risk, 4);

                string level = DetermineLevel(risk, data.RiskLevels);
                string action = DetermineAction(level);

                results.Add(new EvaluationResult
                {
                    QueryId = q.Id,
                    Description = q.Description,
                    RiskScore = risk,
                    RiskLevelName = level,
                    Action = action
                });
            }

            return results;
        }

        private static string DetermineLevel(double risk, RiskLevel[] levels)
        {
            foreach (var lv in levels)
                if (risk >= lv.Min && risk < lv.Max)
                    return lv.Name;
            return levels[^1].Name; // risk == 1.0
        }

        private static string DetermineAction(string level) => level switch
        {
            "Низкий (L)" => "Выполнить штатно",
            "Умеренный (M)" => "Выполнить + асинхронный анализ",
            "Высокий (H)" => "Приостановить до подтверждения",
            "Критический (C)" => "Заблокировать немедленно",
            _ => "Не определено"
        };
    }
}
