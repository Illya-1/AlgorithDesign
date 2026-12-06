namespace MetaheuristicAlgorithms.GA;

public readonly record struct GaConfig(
    int PopulationSize,
    double CrossoverRate,
    double MutationRate,
    double LocalSearchRate,
    int ElitismCount,
    int MaxGenerations,
    int MaxStagnantGenerations,
    int? TargetFitness,
    int Seed);