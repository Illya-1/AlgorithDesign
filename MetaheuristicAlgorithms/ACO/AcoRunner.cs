using System.Diagnostics;
using HtmlUtils;
using ScottPlot;

namespace MetaheuristicAlgorithms.ACO;

public static class AcoRunner
{
    private const string OutputDirectory = @"C:\Users\ilyap\Downloads\";

    public static void RunAco(bool export, SymmetricMatrix<int> inputGraph = null!)
    {
        const int nodeCount = 250;
        const int minWeight = 1;
        const int maxWeight = 40;
        const int seed = 42;
        const int totalIterations = 1000;
        const int reportInterval = 20;

        SymmetricMatrix<int> distances = inputGraph ?? GraphAcoGenerator.CreateGraph(
            nodeCount,
            minWeight,
            maxWeight,
            seed
        );

        AcoConfig config = CreateAcoConfig(nodeCount, seed);
        ITspSolver<AcoConfig> solver = new AcoSolver();
        solver.Initialize(distances, config);

        AlgorithmStepMetrics[] metricsHistory = new AlgorithmStepMetrics[totalIterations];

        long startTimestamp = Stopwatch.GetTimestamp();
        solver.Run(totalIterations, metrics => metricsHistory[metrics.Iteration - 1] = metrics);
        TimeSpan elapsed = Stopwatch.GetElapsedTime(startTimestamp);

        PrintTelemetry(metricsHistory, reportInterval);
        PrintSummary(solver, elapsed);
        if (export)
        {
            string tablePath = Path.Combine(OutputDirectory, "aco_table_variant14.html");
            string chartPath = Path.Combine(OutputDirectory, "aco_chart_variant14.png");

            ExportHtmlTable(metricsHistory, reportInterval, solver.BestTourLength, elapsed, tablePath);
            ExportConvergenceChart(metricsHistory, chartPath);
        }
    }

    private static AcoConfig CreateAcoConfig(int nodeCount, int seed)
    {
        return new AcoConfig(
            Alpha: 4.0,
            Beta: 2.0,
            Rho: 0.3,
            TotalAnts: 45,
            WildAnts: 10,
            InitialPheromone: 1.0 / nodeCount,
            MinPheromone: 1e-15,
            Seed: seed);
    }

    private static void ExportHtmlTable(
        AlgorithmStepMetrics[] metricsHistory,
        int reportInterval,
        int bestTourLength,
        TimeSpan elapsed,
        string outputPath)
    {
        int rowsCount = metricsHistory.Length / reportInterval;

        HtmlTableBuilder table = HtmlTableBuilder.Create(rowsCount)
            .AddColumn("Ітерація", i => metricsHistory[(i + 1) * reportInterval - 1].Iteration)
            .AddColumn("Найкращий на ітерації", i => metricsHistory[(i + 1) * reportInterval - 1].IterationBestLength)
            .AddColumn("Глобальний рекорд", i => metricsHistory[(i + 1) * reportInterval - 1].GlobalBestLength);

        HtmlDocumentBuilder.Create()
            .AddTitle("Таблиця 3.1 – Значення цільової функції зі збільшенням кількості ітерацій (Варіант 14)")
            .AddTable(table)
            .AddParagraph($"Фінальна довжина найкращого маршруту: {bestTourLength}")
            .AddParagraph($"Час виконання алгоритму: {elapsed.TotalMilliseconds:F2} мс")
            .Save(outputPath);
    }

    private static void ExportConvergenceChart(AlgorithmStepMetrics[] metricsHistory, string outputPath)
    {
        int count = metricsHistory.Length;
        double[] iterations = new double[count];
        double[] iterationBests = new double[count];
        double[] globalBests = new double[count];

        for (int i = 0; i < count; i++)
        {
            iterations[i] = metricsHistory[i].Iteration;
            iterationBests[i] = metricsHistory[i].IterationBestLength;
            globalBests[i] = metricsHistory[i].GlobalBestLength;
        }

        Plot plot = new();

        var iterationLine = plot.Add.Scatter(iterations, iterationBests);
        iterationLine.LegendText = "Найкращий на ітерації";
        iterationLine.MarkerSize = 0;
        iterationLine.LineWidth = 1.5f;

        var globalLine = plot.Add.Scatter(iterations, globalBests);
        globalLine.LegendText = "Глобальний рекорд";
        globalLine.MarkerSize = 0;
        globalLine.LineWidth = 2.5f;

        plot.Title("Залежність довжини маршруту від кількості ітерацій");
        plot.XLabel("Кількість ітерацій");
        plot.YLabel("Довжина маршруту (цільова функція)");
        plot.ShowLegend();

        plot.SavePng(outputPath, 1200, 700);
    }

    private static void PrintTelemetry(ReadOnlySpan<AlgorithmStepMetrics> metricsHistory, int reportInterval)
    {
        Console.WriteLine("Iteration | Iteration Best | Global Best");
        Console.WriteLine("----------------------------------------");

        for (int i = 0; i < metricsHistory.Length; i++)
        {
            AlgorithmStepMetrics entry = metricsHistory[i];
            if (entry.Iteration % reportInterval is 0)
            {
                Console.WriteLine(
                    $"{entry.Iteration,9} | {entry.IterationBestLength,14} | {entry.GlobalBestLength,11}");
            }
        }
    }

    private static void PrintSummary<TConfig>(ITspSolver<TConfig> solver, TimeSpan elapsed)
    {
        Console.WriteLine("----------------------------------------");
        Console.WriteLine($"Final Global Best: {solver.BestTourLength}");
        Console.WriteLine($"Elapsed Time: {elapsed.TotalMilliseconds:F2} ms");
    }
}