using SqlRiskEvaluator.Dto;
using SqlRiskEvaluator.Model;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace SqlRiskEvaluator
{
    public class Program
    {
        public static void Main(string[] args)
        {
            // Пути к файлам
            string inputPath = args.Length > 0 ? args[0] : "input\\input.json";
            string outputPath = args.Length > 1 ? args[1] : "output.txt";

            Console.WriteLine($"[1/5] Загрузка данных: {inputPath}");
            InputData data = LoadInput(inputPath);

            Console.WriteLine("[2/5] Валидация входных данных...");
            Validate(data);

            Console.WriteLine("[3/5] Вычисление весов методом МАИ (Саати)...");
            AhpResult ahp = Mai.ComputeAhp(data.PairwiseMatrix);

            if (!ahp.IsConsistent)
            {
                Console.WriteLine(
                    $"  ВНИМАНИЕ: Матрица НЕ согласована (CR = {ahp.CR:F4} > 0.10). " +
                    "Результаты могут быть ненадёжны.");
            }
            else
            {
                Console.WriteLine($"  Матрица согласована: CR = {ahp.CR:F4} ≤ 0.10");
            }

            Console.WriteLine("[4/5] Оценка SQL-запросов...");
            var results = Mai.EvaluateQueries(data, ahp.Weights);

            Console.WriteLine("[5/5] Формирование отчёта...");
            string report = BuildReport(data, ahp, results);
            File.WriteAllText(outputPath, report, Encoding.UTF8);

            Console.WriteLine($"Готово. Отчёт: {outputPath}\n");
            Console.WriteLine(report);
        }

        /// <summary>
        /// Загрузка данных
        /// </summary>
        /// <param name="path"></param>
        /// <returns></returns>
        /// <exception cref="FileNotFoundException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        private static InputData LoadInput(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"Файл не найден: {path}");

            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<InputData>(json)
                   ?? throw new InvalidOperationException("Ошибка разбора JSON.");
        }

        /// <summary>
        /// Валидация данных
        /// </summary>
        /// <param name="data"></param>
        /// <exception cref="InvalidOperationException"></exception>
        private static void Validate(InputData data)
        {
            int n = data.PairwiseMatrix.Length;
            if (n < 2) throw new InvalidOperationException("Матрица должна быть ≥ 2×2.");

            for (int i = 0; i < n; i++)
            {
                if (data.PairwiseMatrix[i].Length != n)
                    throw new InvalidOperationException($"Строка {i}: длина ≠ {n}.");

                for (int j = 0; j < n; j++)
                {
                    if (data.PairwiseMatrix[i][j] <= 0)
                        throw new InvalidOperationException(
                            $"Элемент [{i},{j}] должен быть > 0.");
                }

                // Проверка диагонали
                if (Math.Abs(data.PairwiseMatrix[i][i] - 1.0) > 1e-9)
                    throw new InvalidOperationException($"Диагональ [{i},{i}] ≠ 1.");
            }

            foreach (var q in data.Queries)
            {
                if (q.Features.Length != n)
                    throw new InvalidOperationException(
                        $"Запрос {q.Id}: {q.Features.Length} признаков, ожидалось {n}.");
            }
        }

        /// <summary>
        /// Построение отчета
        /// </summary>
        /// <param name="data"></param>
        /// <param name="ahp"></param>
        /// <param name="results"></param>
        /// <returns></returns>
        private static string BuildReport(
            InputData data, AhpResult ahp, List<EvaluationResult> results)
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            int n = ahp.Weights.Length;

            sb.AppendLine("╔══════════════════════════════════════════════════════════════════════╗");
            sb.AppendLine("║  РЕЗУЛЬТАТЫ ОЦЕНКИ SQL-ЗАПРОСОВ (МАИ Саати, иерархический синтез)    ║");
            sb.AppendLine("╚══════════════════════════════════════════════════════════════════════╝");
            sb.AppendLine();

            // ── Матрица парных сравнений ──
            sb.AppendLine("Матрица парных сравнений:");
            sb.AppendLine(new string('─', 74));
            sb.Append("     ");
            for (int j = 0; j < n; j++) sb.Append($"  x{j + 1}   ");
            sb.AppendLine();
            for (int i = 0; i < n; i++)
            {
                sb.Append($"x{i + 1}  ");
                for (int j = 0; j < n; j++)
                    sb.Append($"{data.PairwiseMatrix[i][j],6:F3}");
                sb.AppendLine();
            }
            sb.AppendLine(new string('─', 74));
            sb.AppendLine();

            // ── Результаты вычисления весов ──
            sb.AppendLine("Вычисленные весовые коэффициенты (нормализация столбцов + усреднение):");
            sb.AppendLine(new string('─', 60));
            sb.AppendLine($"{"№",-4} {"Признак",-42} {"Вес (w_i)",10}");
            sb.AppendLine(new string('─', 60));
            for (int i = 0; i < n; i++)
            {
                string name = i < data.FeatureNames.Length
                    ? data.FeatureNames[i] : $"x{i + 1}";
                sb.AppendLine($"{i + 1,-4} {name,-42} {ahp.Weights[i].ToString("F4", ci),10}");
            }
            sb.AppendLine(new string('─', 60));
            sb.AppendLine($"{"",-4} {"СУММА",-42} {ahp.Weights.Sum().ToString("F4", ci),10}");
            sb.AppendLine();

            // ── Проверка согласованности ──
            sb.AppendLine("Проверка согласованности матрицы:");
            sb.AppendLine($"  λ_max = {ahp.LambdaMax.ToString("F4", ci)}");
            sb.AppendLine($"  CI    = {ahp.CI.ToString("F4", ci)}");
            sb.AppendLine($"  RI    = {Mai.RandomIndex[n - 1].ToString("F2", ci)}");
            sb.AppendLine($"  CR    = {ahp.CR.ToString("F4", ci)} " +
                          (ahp.IsConsistent ? "≤ 0.10 → СОГЛАСОВАНА" : "> 0.10 → НЕ СОГЛАСОВАНА"));
            sb.AppendLine();

            // ── Шкала уровней риска ──
            sb.AppendLine("Шкала уровней риска:");
            foreach (var lv in data.RiskLevels)
                sb.AppendLine($"  {lv.Name,-20} [{lv.Min:F2}; {lv.Max:F2})");
            sb.AppendLine();

            // ── Результаты оценки ──
            sb.AppendLine("Результаты оценки запросов:");
            sb.AppendLine(new string('═', 90));
            foreach (var r in results)
            {
                sb.AppendLine($"  [{r.QueryId}] {r.Description}");
                sb.AppendLine($"       R(Q) = {r.RiskScore.ToString("F4", ci)}");
                sb.AppendLine($"       Уровень: {r.RiskLevelName}");
                sb.AppendLine($"       Решение: {r.Action}");
                sb.AppendLine(new string('─', 90));
            }

            // ── Сводная таблица ──
            sb.AppendLine();
            sb.AppendLine("Сводная таблица:");
            sb.AppendLine($"{"ID",-5} {"R(Q)",8} {"Уровень",-20} {"Решение",-35}");
            sb.AppendLine(new string('─', 72));
            foreach (var r in results)
                sb.AppendLine(
                    $"{r.QueryId,-5} {r.RiskScore.ToString("F4", ci),8} " +
                    $"{r.RiskLevelName,-20} {r.Action,-35}");
            sb.AppendLine(new string('─', 72));

            sb.AppendLine();
            sb.AppendLine($"Дата расчёта: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
            sb.AppendLine("Метод: МАИ (иерархический синтез). Саати Т., 1993.");

            return sb.ToString();
        }
    }
}
