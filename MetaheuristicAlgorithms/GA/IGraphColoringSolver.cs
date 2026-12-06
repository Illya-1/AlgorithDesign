namespace MetaheuristicAlgorithms.GA;

public interface IGraphColoringSolver
{
    int GenerationsExecuted { get; }
    Chromosome Solve(AdjacencyGraph graph);
}