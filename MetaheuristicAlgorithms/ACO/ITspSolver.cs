namespace MetaheuristicAlgorithms.ACO;

public interface ITspSolver<TConfig>
{
    int CurrentIteration { get; }
    int BestTourLength { get; }
    ReadOnlySpan<int> BestTour { get; }

    void Initialize(SymmetricMatrix<int> distances, TConfig config);
    void Step();
    void Run(int iterations, Action<AlgorithmStepMetrics>? onStepCompleted = null);
}