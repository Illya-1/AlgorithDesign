namespace MetaheuristicAlgorithms.GA.Operators.Crossovers;

public sealed class TwoPointCrossover : ICrossoverOperator
{
    public string Name => "TwoPointCrossover";

    public void Crossover(Chromosome parent1, Chromosome parent2, Chromosome child, Random rng)
    {
        ReadOnlySpan<int> source1 = parent1.Genes;
        ReadOnlySpan<int> source2 = parent2.Genes;
        Span<int> target = child.Genes;
        int length = target.Length;

        if (length < 2)
        {
            source1.CopyTo(target);
            return;
        }

        int point1 = rng.Next(length);
        int point2 = rng.Next(length - 1);
        if (point2 >= point1)
        {
            point2++;
        }

        if (point1 > point2)
        {
            (point1, point2) = (point2, point1);
        }

        source1[..point1].CopyTo(target[..point1]);
        source2[point1..point2].CopyTo(target[point1..point2]);
        source1[point2..].CopyTo(target[point2..]);
    }
}