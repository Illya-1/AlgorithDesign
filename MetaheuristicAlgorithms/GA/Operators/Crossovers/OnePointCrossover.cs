namespace MetaheuristicAlgorithms.GA.Operators.Crossovers;

public sealed class OnePointCrossover : ICrossoverOperator
{
    public string Name => "OnePointCrossover";

    public void Crossover(Chromosome parent1, Chromosome parent2, Chromosome child, Random rng)
    {
        ReadOnlySpan<int> source1 = parent1.Genes;
        ReadOnlySpan<int> source2 = parent2.Genes;
        Span<int> target = child.Genes;
        int length = target.Length;

        if (length <= 1)
        {
            source1.CopyTo(target);
            return;
        }

        int splitPoint = rng.Next(1, length);
        source1[..splitPoint].CopyTo(target[..splitPoint]);
        source2[splitPoint..].CopyTo(target[splitPoint..]);
    }
}