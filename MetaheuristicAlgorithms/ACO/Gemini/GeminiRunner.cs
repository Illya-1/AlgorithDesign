namespace MetaheuristicAlgorithms.ACO.Gemini;

public class GeminiRunner
{
    const int VertexCount = 250;
    const int MinDistance = 1;
    const int MaxDistance = 40;

    public static void Run(SymmetricMatrix<int> inputGraph = null!)
    {
        var distances = inputGraph ?? GraphAcoGenerator.CreateGraph(VertexCount, MinDistance, MaxDistance, 42);

        var config = new GeminiAcoConfig(
            Alpha: 4.0,
            Beta: 2.0,
            Rho: 0.3,
            AntCount: 45,
            WildAntCount: 10,
            Seed: 42
        );

        ITspSolver<GeminiAcoConfig> solver = new GeminiAcoSolver();
        solver.Initialize(distances, config);

        Console.WriteLine($"Lmin (жадный алгоритм): {solver.BestTourLength}");

        solver.Run(iterations: 1000, onStepCompleted: metrics =>
        {
            Console.WriteLine(
                $"Итерация {metrics.Iteration,4} | " +
                $"Лучший на итерации: {metrics.IterationBestLength,4} | " +
                $"Глобальный рекорд: {metrics.GlobalBestLength,4}"
            );
        });

        Console.WriteLine($"\nИтоговая длина маршрута: {solver.BestTourLength}");
    }
}