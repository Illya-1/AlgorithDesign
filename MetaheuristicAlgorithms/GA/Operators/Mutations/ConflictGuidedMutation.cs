namespace MetaheuristicAlgorithms.GA.Operators.Mutations;

public sealed class ConflictGuidedMutation : IMutationOperator
{
    public string Name => "ConflictGuidedMutation";

    public void Mutate(Chromosome chromosome, AdjacencyGraph graph, double mutationRate, Random rng)
    {
        Span<int> genes = chromosome.Genes;
        int vertexCount = graph.VertexCount;
        if (vertexCount == 0)
        {
            return;
        }

        int maxColor = MutationHelper.GetMaxColor(genes);
        if (maxColor <= 0)
        {
            return;
        }

        Span<int> colorConflicts = stackalloc int[maxColor + 1];

        for (int vertex = 0; vertex < vertexCount; vertex++)
        {
            ReadOnlySpan<int> neighbors = graph.GetNeighbors(vertex);
            if (!HasConflict(genes, vertex, neighbors))
            {
                continue;
            }

            if (rng.NextDouble() < mutationRate)
            {
                genes[vertex] = SelectBestColor(genes, neighbors, colorConflicts, rng);
            }
        }
    }

    private static bool HasConflict(ReadOnlySpan<int> genes, int vertex, ReadOnlySpan<int> neighbors)
    {
        int vertexColor = genes[vertex];
        for (int i = 0; i < neighbors.Length; i++)
        {
            if (genes[neighbors[i]] == vertexColor)
            {
                return true;
            }
        }

        return false;
    }

    private static int SelectBestColor(
        ReadOnlySpan<int> genes,
        ReadOnlySpan<int> neighbors,
        Span<int> colorConflicts,
        Random rng)
    {
        colorConflicts.Clear();

        for (int i = 0; i < neighbors.Length; i++)
        {
            int neighborColor = genes[neighbors[i]];
            if ((uint)neighborColor < (uint)colorConflicts.Length)
            {
                colorConflicts[neighborColor]++;
            }
        }

        int bestColor = 0;
        int minConflicts = int.MaxValue;
        int tieCount = 0;

        for (int color = 0; color < colorConflicts.Length; color++)
        {
            int conflicts = colorConflicts[color];
            if (conflicts < minConflicts)
            {
                minConflicts = conflicts;
                bestColor = color;
                tieCount = 1;
            }
            else if (conflicts == minConflicts)
            {
                tieCount++;
                if (rng.Next(tieCount) == 0)
                {
                    bestColor = color;
                }
            }
        }

        return bestColor;
    }
}