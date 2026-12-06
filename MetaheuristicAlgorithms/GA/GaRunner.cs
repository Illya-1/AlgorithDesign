using System.Xml.Linq;
using HtmlUtils;
using MetaheuristicAlgorithms.GA.Operators.Crossovers;
using MetaheuristicAlgorithms.GA.Operators.Mutations;
using MetaheuristicAlgorithms.GA.Operators.Searches;
using MetaheuristicAlgorithms.GA.Operators.Selections;
using ScottPlot;

namespace MetaheuristicAlgorithms.GA;

public static class GaRunner
{
    private const string OutputDirectory = @"C:\Users\ilyap\Downloads\";

    public static void RunGa(bool export, AdjacencyGraph? inputGraph = null)
    {
        AdjacencyGraph graph = inputGraph ?? GraphGaGenerator.CreateGraph(300, 2, 30, 42);

        GaConfig baseConfig = new GaConfig(
            PopulationSize: 100,
            CrossoverRate: 0.85,
            MutationRate: 0.05,
            LocalSearchRate: 0.3,
            ElitismCount: 4,
            MaxGenerations: 500,
            MaxStagnantGenerations: 100,
            TargetFitness: null,
            Seed: 42
        );

        ISelectionOperator selection = new TournamentSelection(3);

        ICrossoverOperator[] crossovers =
        [
            new OnePointCrossover(),
            new TwoPointCrossover(),
            new UniformCrossover()
        ];

        IMutationOperator[] mutations =
        [
            new RandomColorMutation(),
            new ConflictGuidedMutation()
        ];

        ILocalSearchOperator[] localSearches =
        [
            new HillClimbingColoring(3),
            new SimulatedAnnealingColoring(75, 10.0, 0.95)
        ];

        ParameterTuner tuner = new ParameterTuner(
            selection,
            crossovers,
            mutations,
            localSearches
        );

        ParameterTuneResult[] metrics = tuner.Tune(graph, baseConfig);
        PrintTuneResults(graph, metrics);
        if (export)
        {
            ExportReportAndCharts(graph, metrics);
        }
    }

    private static void ExportReportAndCharts(AdjacencyGraph graph, ParameterTuneResult[] metrics)
    {
        Directory.CreateDirectory(OutputDirectory);

        (string AxisKey, string Title, string FilePrefix)[] sections =
        [
            ("Crossover", "Дослідження оператора схрещування (Crossover)", "ga_crossover"),
            ("Mutation", "Дослідження оператора мутації (Mutation)", "ga_mutation"),
            ("Local Search", "Дослідження оператора локального покращення (Local Search)", "ga_local_search")
        ];

        HtmlDocumentBuilder document = HtmlDocumentBuilder.Create()
            .AddTitle("Лабораторна робота №3 — Підбір параметрів ГА (Розфарбовування графа)")
            .AddParagraph($"Параметри графа: V = {graph.VertexCount}, E = {graph.EdgeCount}");

        for (int i = 0; i < sections.Length; i++)
        {
            (string axisKey, string title, string filePrefix) = sections[i];
            ParameterTuneResult[] axisResults = FilterByAxis(metrics, axisKey);
            string chartFileName = $"{filePrefix}.png";

            ExportAxisChart(axisResults, title, Path.Combine(OutputDirectory, chartFileName));

            document
                .AddParagraph(title)
                .AddTable(BuildAxisTable(axisResults))
                .AddNode(CreateChartImageNode(chartFileName));
        }

        string reportPath = Path.Combine(OutputDirectory, "ga_tuning_report.html");
        document.Save(reportPath);
    }

    private static HtmlTableBuilder BuildAxisTable(ParameterTuneResult[] results)
    {
        return HtmlTableBuilder.Create(results.Length)
            .AddColumn("Прохід", i => results[i].PassNumber + 1)
            .AddColumn("Оператор", i => results[i].OperatorName)
            .AddColumn("Кількість кольорів", i => results[i].BestColorCount)
            .AddColumn("Конфлікти", i => results[i].ConflictCount)
            .AddColumn("Цільова функція", i => results[i].ConflictCount * ChromosomeEvaluator.ConflictPenalty + results[i].BestColorCount)
            .AddColumn("Поколінь до зупинки", i => results[i].GenerationsExecuted);
    }

    private static void ExportAxisChart(ParameterTuneResult[] results, string title, string outputPath)
    {
        string[] operators = ExtractDistinctOperators(results);
        int[] passes = ExtractDistinctPasses(results);

        Plot plot = new Plot();
        Color[] palette =
        [
            Color.FromHex("#4E79A7"),
            Color.FromHex("#F28E2B"),
            Color.FromHex("#59A14F"),
            Color.FromHex("#E15759")
        ];

        double totalGroupWidth = 0.75;
        double barWidth = totalGroupWidth / passes.Length;
        double maxColors = 0;

        for (int p = 0; p < passes.Length; p++)
        {
            int pass = passes[p];
            double[] positions = new double[operators.Length];
            double[] values = new double[operators.Length];
            double offset = -totalGroupWidth / 2.0 + barWidth * (p + 0.5);

            for (int opIdx = 0; opIdx < operators.Length; opIdx++)
            {
                positions[opIdx] = opIdx + offset;
                int colors = FindColorCount(results, pass, operators[opIdx]);
                values[opIdx] = colors;
                if (colors > maxColors)
                {
                    maxColors = colors;
                }
            }

            var barPlot = plot.Add.Bars(positions, values);
            barPlot.LegendText = $"Прохід {pass + 1}";
            barPlot.Color = palette[p % palette.Length];

            for (int b = 0; b < barPlot.Bars.Count; b++)
            {
                barPlot.Bars[b].Size = barWidth * 0.9;
                barPlot.Bars[b].Label = values[b].ToString();
            }
        }

        double[] tickPositions = new double[operators.Length];
        for (int i = 0; i < operators.Length; i++)
        {
            tickPositions[i] = i;
        }

        plot.Axes.Bottom.SetTicks(tickPositions, operators);
        plot.Axes.SetLimitsY(0, maxColors * 1.2 + 1);
        plot.Title(title);
        plot.YLabel("Кількість кольорів");
        plot.XLabel("Варіант оператора");
        plot.ShowLegend(Alignment.UpperRight);

        plot.SavePng(outputPath, 900, 500);
    }

    private static ParameterTuneResult[] FilterByAxis(ParameterTuneResult[] metrics, string axis)
    {
        List<ParameterTuneResult> filtered = new List<ParameterTuneResult>();
        for (int i = 0; i < metrics.Length; i++)
        {
            if (metrics[i].ParameterAxis == axis)
            {
                filtered.Add(metrics[i]);
            }
        }

        return filtered.ToArray();
    }

    private static string[] ExtractDistinctOperators(ParameterTuneResult[] results)
    {
        List<string> operators = new List<string>();
        for (int i = 0; i < results.Length; i++)
        {
            string name = results[i].OperatorName;
            if (!operators.Contains(name))
            {
                operators.Add(name);
            }
        }

        return operators.ToArray();
    }

    private static int[] ExtractDistinctPasses(ParameterTuneResult[] results)
    {
        List<int> passes = new List<int>();
        for (int i = 0; i < results.Length; i++)
        {
            int pass = results[i].PassNumber;
            if (!passes.Contains(pass))
            {
                passes.Add(pass);
            }
        }

        return passes.ToArray();
    }

    private static int FindColorCount(ParameterTuneResult[] results, int pass, string operatorName)
    {
        for (int i = 0; i < results.Length; i++)
        {
            ParameterTuneResult item = results[i];
            if (item.PassNumber == pass && item.OperatorName == operatorName)
            {
                return item.BestColorCount;
            }
        }

        return 0;
    }

    private static XElement CreateChartImageNode(string chartFileName)
    {
        return new XElement(
            "img",
            new XAttribute("src", chartFileName),
            new XAttribute("style", "max-width: 100%; margin-top: 12px; margin-bottom: 24px; border: 1px solid #ccc;")
        );
    }

    private static void PrintTuneResults(AdjacencyGraph graph, ReadOnlySpan<ParameterTuneResult> metrics)
    {
        Console.WriteLine($"Graph: V = {graph.VertexCount}, E = {graph.EdgeCount}");
        Console.WriteLine(new string('-', 88));
        Console.WriteLine($"{"Pass",-6} | {"Axis",-13} | {"Operator",-28} | {"Colors",-7} | {"Conflicts",-9} | {"Generations",-11}");
        Console.WriteLine(new string('-', 88));

        int currentPass = -1;
        string currentAxis = string.Empty;

        for (int i = 0; i < metrics.Length; i++)
        {
            ParameterTuneResult item = metrics[i];
            if (currentPass != -1 && (item.PassNumber != currentPass || item.ParameterAxis != currentAxis))
            {
                Console.WriteLine(new string('-', 88));
            }

            currentPass = item.PassNumber;
            currentAxis = item.ParameterAxis;

            Console.WriteLine(
                $"{item.PassNumber,-6} | {item.ParameterAxis,-13} | {item.OperatorName,-28} | {item.BestColorCount,-7} | {item.ConflictCount,-9} | {item.GenerationsExecuted,-11}");
        }

        Console.WriteLine(new string('-', 88));
    }
}