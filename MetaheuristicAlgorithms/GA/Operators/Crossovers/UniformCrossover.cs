namespace MetaheuristicAlgorithms.GA.Operators.Crossovers;

public sealed class UniformCrossover : ICrossoverOperator
{
    public string Name => "UniformCrossover";

    public void Crossover(Chromosome parent1, Chromosome parent2, Chromosome child, Random rng)
    {
        ReadOnlySpan<int> source1 = parent1.Genes;
        ReadOnlySpan<int> source2 = parent2.Genes;
        Span<int> target = child.Genes;

        for (int i = 0; i < target.Length; i++)
        {
            target[i] = rng.Next(2) == 0 ? source1[i] : source2[i];
        }
    }
}