namespace MetaheuristicAlgorithms.GA.Operators.Mutations;

public interface IMutationOperator
{
    string Name { get; }
    void Mutate(Chromosome chromosome, AdjacencyGraph graph, double mutationRate, Random rng);
}