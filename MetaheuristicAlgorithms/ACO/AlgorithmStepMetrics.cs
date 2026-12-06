namespace MetaheuristicAlgorithms.ACO;

public readonly record struct AlgorithmStepMetrics(
    int Iteration,
    int GlobalBestLength,
    int IterationBestLength
);