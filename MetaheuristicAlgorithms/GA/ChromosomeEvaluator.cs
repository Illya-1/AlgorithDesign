using System.Numerics;

namespace MetaheuristicAlgorithms.GA;

public static class ChromosomeEvaluator
{
    public const int ConflictPenalty = 1000;
    private const int BitMaskLength = 5;
    private const int MaxSupportedColors = BitMaskLength << 6;

    public static void Evaluate(Chromosome chromosome, AdjacencyGraph graph)
    {
        int[] genes = chromosome.Genes;
        int vertexCount = graph.VertexCount;
        int conflicts = 0;

        for (int u = 0; u < vertexCount; u++)
        {
            int uColor = genes[u];
            ReadOnlySpan<int> neighbors = graph.GetNeighbors(u);

            for (int i = 0; i < neighbors.Length; i++)
            {
                int v = neighbors[i];
                if (v > u && uColor == genes[v])
                {
                    conflicts++;
                }
            }
        }

        int uniqueColors = CountUniqueColors(genes);
        chromosome.ConflictCount = conflicts;
        chromosome.ColorCount = uniqueColors;
        chromosome.Fitness = conflicts * ConflictPenalty + uniqueColors;
    }

    public static void InitializeRandomized(
        Chromosome chromosome,
        AdjacencyGraph graph,
        Random rng,
        int initialColorCount = 31)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(initialColorCount, 1);

        int paletteSize = Math.Min(initialColorCount, MaxSupportedColors);
        Span<int> genes = chromosome.Genes.AsSpan(0, graph.VertexCount);

        for (int i = 0; i < genes.Length; i++)
        {
            genes[i] = rng.Next(paletteSize);
        }
    }

    private static int CountUniqueColors(ReadOnlySpan<int> vertexColors)
    {
        Span<ulong> colorMask = stackalloc ulong[BitMaskLength];

        for (int i = 0; i < vertexColors.Length; i++)
        {
            int color = vertexColors[i];
            colorMask[color >> 6] |= 1UL << (color & 63);
        }

        int count = 0;
        for (int i = 0; i < BitMaskLength; i++)
        {
            count += BitOperations.PopCount(colorMask[i]);
        }

        return count;
    }
}