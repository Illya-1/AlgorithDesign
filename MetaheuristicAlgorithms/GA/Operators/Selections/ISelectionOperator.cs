namespace MetaheuristicAlgorithms.GA.Operators.Selections;

public interface ISelectionOperator
{
    string Name { get; }
    Chromosome Select(ReadOnlySpan<Chromosome> population, Random rng);
}