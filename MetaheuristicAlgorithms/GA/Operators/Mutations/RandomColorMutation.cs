namespace MetaheuristicAlgorithms.GA.Operators.Mutations;

public sealed class RandomColorMutation : IMutationOperator
{
    public string Name => "RandomColorMutation";

    public void Mutate(Chromosome chromosome, AdjacencyGraph graph, double mutationRate, Random rng)
    {
        Span<int> genes = chromosome.Genes;
        if (genes.IsEmpty)
        {
            return;
        }

        int maxColor = MutationHelper.GetMaxColor(genes);
        if (maxColor <= 0)
        {
            return;
        }

        int paletteSize = maxColor + 1;
        for (int i = 0; i < genes.Length; i++)
        {
            if (rng.NextDouble() < mutationRate)
            {
                genes[i] = rng.Next(paletteSize);
            }
        }
    }
}