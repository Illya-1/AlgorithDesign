namespace MetaheuristicAlgorithms.GA.Operators.Searches;

public interface ILocalSearchOperator
{
    string Name { get; }
    void Improve(Chromosome chromosome, AdjacencyGraph graph, Random rng);
}