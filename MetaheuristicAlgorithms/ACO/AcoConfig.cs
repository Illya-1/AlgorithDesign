namespace MetaheuristicAlgorithms.ACO;

public readonly record struct AcoConfig(
    double Alpha = 4.0,
    double Beta = 2.0,
    double Rho = 0.3,
    int TotalAnts = 45,
    int WildAnts = 10,
    double InitialPheromone = 1.0 / 250.0,
    double MinPheromone = 1e-15,
    int Seed = 42
);