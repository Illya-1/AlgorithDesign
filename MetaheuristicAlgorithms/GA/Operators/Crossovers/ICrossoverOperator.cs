namespace MetaheuristicAlgorithms.GA.Operators.Crossovers;

public interface ICrossoverOperator
{
    string Name { get; }
    void Crossover(Chromosome parent1, Chromosome parent2, Chromosome child, Random rng);
}