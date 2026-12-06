using MetaheuristicAlgorithms.GA.Operators.Mutations;

namespace MetaheuristicAlgorithms.GA.Operators.Searches;

public sealed class HillClimbingColoring : ILocalSearchOperator
{
    private readonly int _maxPasses;

    public string Name => "HillClimbingColoring";

    public HillClimbingColoring(int maxPasses)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxPasses, 1);
        _maxPasses = maxPasses;
    }

    public void Improve(Chromosome chromosome, AdjacencyGraph graph, Random rng)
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

        Span<int> order = stackalloc int[vertexCount];
        Span<int> colorConflicts = stackalloc int[maxColor + 1];

        for (int pass = 0; pass < _maxPasses; pass++)
        {
            FillShuffledOrder(order, rng);
            bool improved = ResolveConflictsPass(genes, graph, order, colorConflicts[..(maxColor + 1)], rng, out bool hasConflicts);

            if (!hasConflicts)
            {
                bool reduced = TryCompactHighestColor(genes, graph, order, colorConflicts[..(maxColor + 1)], ref maxColor);
                improved = improved || reduced;
            }

            if (!improved)
            {
                break;
            }
        }
    }

    private static bool ResolveConflictsPass(
        Span<int> genes,
        AdjacencyGraph graph,
        ReadOnlySpan<int> order,
        Span<int> colorConflicts,
        Random rng,
        out bool hasConflicts)
    {
        bool improved = false;
        hasConflicts = false;

        for (int i = 0; i < order.Length; i++)
        {
            int vertex = order[i];
            int currentColor = genes[vertex];
            ReadOnlySpan<int> neighbors = graph.GetNeighbors(vertex);

            CountNeighborColors(genes, neighbors, colorConflicts);
            int currentConflicts = colorConflicts[currentColor];
            if (currentConflicts == 0)
            {
                continue;
            }

            int bestColor = SelectMinimumConflictColor(colorConflicts, currentColor, currentConflicts, rng, out int bestConflicts);
            if (bestColor != currentColor)
            {
                genes[vertex] = bestColor;
                improved = true;
            }

            if (bestConflicts > 0)
            {
                hasConflicts = true;
            }
        }

        return improved;
    }

    private static bool TryCompactHighestColor(
        Span<int> genes,
        AdjacencyGraph graph,
        ReadOnlySpan<int> order,
        Span<int> colorConflicts,
        ref int maxColor)
    {
        if (maxColor <= 0)
        {
            return false;
        }

        int targetColor = maxColor;
        int remainingHighest = 0;

        for (int i = 0; i < genes.Length; i++)
        {
            if (genes[i] == targetColor)
            {
                remainingHighest++;
            }
        }

        if (remainingHighest == 0)
        {
            maxColor = MutationHelper.GetMaxColor(genes);
            return true;
        }

        Span<int> candidateBuffer = stackalloc int[remainingHighest];
        int candidateCount = 0;

        for (int i = 0; i < order.Length; i++)
        {
            int vertex = order[i];
            if (genes[vertex] != targetColor)
            {
                continue;
            }

            ReadOnlySpan<int> neighbors = graph.GetNeighbors(vertex);
            CountNeighborColors(genes, neighbors, colorConflicts[..targetColor]);

            int replacementColor = FindZeroConflictColor(colorConflicts[..targetColor]);
            if (replacementColor < 0)
            {
                return false;
            }

            candidateBuffer[candidateCount] = (vertex << 16) | replacementColor;
            candidateCount++;
        }

        for (int i = 0; i < candidateCount; i++)
        {
            int packed = candidateBuffer[i];
            int vertex = packed >> 16;
            int newColor = packed & 0xFFFF;
            ReadOnlySpan<int> neighbors = graph.GetNeighbors(vertex);
            CountNeighborColors(genes, neighbors, colorConflicts[..targetColor]);

            int validColor = colorConflicts[newColor] == 0
                ? newColor
                : FindZeroConflictColor(colorConflicts[..targetColor]);

            if (validColor < 0)
            {
                return false;
            }

            genes[vertex] = validColor;
        }

        maxColor = MutationHelper.GetMaxColor(genes);
        return true;
    }

    private static void CountNeighborColors(
        ReadOnlySpan<int> genes,
        ReadOnlySpan<int> neighbors,
        Span<int> colorConflicts)
    {
        colorConflicts.Clear();
        for (int i = 0; i < neighbors.Length; i++)
        {
            int color = genes[neighbors[i]];
            if ((uint)color < (uint)colorConflicts.Length)
            {
                colorConflicts[color]++;
            }
        }
    }

    private static int SelectMinimumConflictColor(
        ReadOnlySpan<int> colorConflicts,
        int currentColor,
        int currentConflicts,
        Random rng,
        out int minConflicts)
    {
        int bestColor = currentColor;
        minConflicts = currentConflicts;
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
            else if (conflicts == minConflicts && color != currentColor)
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

    private static int FindZeroConflictColor(ReadOnlySpan<int> colorConflicts)
    {
        for (int color = 0; color < colorConflicts.Length; color++)
        {
            if (colorConflicts[color] == 0)
            {
                return color;
            }
        }

        return -1;
    }

    private static void FillShuffledOrder(Span<int> order, Random rng)
    {
        for (int i = 0; i < order.Length; i++)
        {
            order[i] = i;
        }

        for (int i = order.Length - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }
    }
}