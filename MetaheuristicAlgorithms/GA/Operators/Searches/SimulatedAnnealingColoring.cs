using MetaheuristicAlgorithms.GA.Operators.Mutations;

namespace MetaheuristicAlgorithms.GA.Operators.Searches;

public sealed class SimulatedAnnealingColoring : ILocalSearchOperator
{
    private const int ConflictPenalty = 1000;

    private readonly int _iterations;
    private readonly double _initialTemperature;
    private readonly double _coolingRate;

    public string Name => "SimulatedAnnealingColoring";

    public SimulatedAnnealingColoring(int iterations, double initialTemperature, double coolingRate)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(iterations, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(initialTemperature, 0.0);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(coolingRate, 0.0);

        _iterations = iterations;
        _initialTemperature = initialTemperature;
        _coolingRate = coolingRate;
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

        int paletteSize = maxColor + 1;
        Span<int> colorCounts = stackalloc int[paletteSize];
        Span<int> conflictVertices = stackalloc int[vertexCount];
        Span<int> posInConflict = stackalloc int[vertexCount];
        posInConflict.Fill(-1);

        int conflictVertexCount = InitializeState(genes, graph, colorCounts, conflictVertices, posInConflict);
        double temperature = _initialTemperature;

        for (int step = 0; step < _iterations; step++)
        {
            int vertex = conflictVertexCount > 0 && rng.NextDouble() < 0.8
                ? conflictVertices[rng.Next(conflictVertexCount)]
                : rng.Next(vertexCount);

            int oldColor = genes[vertex];
            int newColor = rng.Next(paletteSize - 1);
            if (newColor >= oldColor)
            {
                newColor++;
            }

            ReadOnlySpan<int> neighbors = graph.GetNeighbors(vertex);
            CountPairConflicts(genes, neighbors, oldColor, newColor, out int oldConflicts, out int newConflicts);

            int deltaConflicts = newConflicts - oldConflicts;
            int deltaColors = (colorCounts[newColor] == 0 ? 1 : 0) - (colorCounts[oldColor] == 1 ? 1 : 0);
            int deltaEnergy = deltaConflicts * ConflictPenalty + deltaColors;

            if (deltaEnergy <= 0 || rng.NextDouble() < Math.Exp(-deltaEnergy / temperature))
            {
                ApplyMove(
                    genes,
                    graph,
                    vertex,
                    oldColor,
                    newColor,
                    newConflicts > 0,
                    colorCounts,
                    conflictVertices,
                    posInConflict,
                    ref conflictVertexCount);
            }

            temperature *= _coolingRate;
        }
    }

    private static int InitializeState(
        ReadOnlySpan<int> genes,
        AdjacencyGraph graph,
        Span<int> colorCounts,
        Span<int> conflictVertices,
        Span<int> posInConflict)
    {
        int conflictVertexCount = 0;

        for (int u = 0; u < genes.Length; u++)
        {
            int color = genes[u];
            colorCounts[color]++;

            if (HasVertexConflict(genes, u, graph.GetNeighbors(u)))
            {
                AddConflictVertex(u, conflictVertices, posInConflict, ref conflictVertexCount);
            }
        }

        return conflictVertexCount;
    }

    private static void ApplyMove(
        Span<int> genes,
        AdjacencyGraph graph,
        int vertex,
        int oldColor,
        int newColor,
        bool vertexHasConflict,
        Span<int> colorCounts,
        Span<int> conflictVertices,
        Span<int> posInConflict,
        ref int conflictVertexCount)
    {
        genes[vertex] = newColor;
        colorCounts[oldColor]--;
        colorCounts[newColor]++;

        if (vertexHasConflict)
        {
            AddConflictVertex(vertex, conflictVertices, posInConflict, ref conflictVertexCount);
        }
        else
        {
            RemoveConflictVertex(vertex, conflictVertices, posInConflict, ref conflictVertexCount);
        }

        ReadOnlySpan<int> neighbors = graph.GetNeighbors(vertex);
        for (int i = 0; i < neighbors.Length; i++)
        {
            int neighbor = neighbors[i];
            int neighborColor = genes[neighbor];

            if (neighborColor == newColor)
            {
                AddConflictVertex(neighbor, conflictVertices, posInConflict, ref conflictVertexCount);
            }
            else if (neighborColor == oldColor)
            {
                if (!HasVertexConflict(genes, neighbor, graph.GetNeighbors(neighbor)))
                {
                    RemoveConflictVertex(neighbor, conflictVertices, posInConflict, ref conflictVertexCount);
                }
            }
        }
    }

    private static void CountPairConflicts(
        ReadOnlySpan<int> genes,
        ReadOnlySpan<int> neighbors,
        int oldColor,
        int newColor,
        out int oldConflicts,
        out int newConflicts)
    {
        oldConflicts = 0;
        newConflicts = 0;

        for (int i = 0; i < neighbors.Length; i++)
        {
            int color = genes[neighbors[i]];
            if (color == oldColor)
            {
                oldConflicts++;
            }
            else if (color == newColor)
            {
                newConflicts++;
            }
        }
    }

    private static bool HasVertexConflict(ReadOnlySpan<int> genes, int vertex, ReadOnlySpan<int> neighbors)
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

    private static void AddConflictVertex(
        int vertex,
        Span<int> conflictVertices,
        Span<int> posInConflict,
        ref int conflictVertexCount)
    {
        if (posInConflict[vertex] >= 0)
        {
            return;
        }

        posInConflict[vertex] = conflictVertexCount;
        conflictVertices[conflictVertexCount] = vertex;
        conflictVertexCount++;
    }

    private static void RemoveConflictVertex(
        int vertex,
        Span<int> conflictVertices,
        Span<int> posInConflict,
        ref int conflictVertexCount)
    {
        int pos = posInConflict[vertex];
        if (pos < 0)
        {
            return;
        }

        conflictVertexCount--;
        int lastVertex = conflictVertices[conflictVertexCount];
        conflictVertices[pos] = lastVertex;
        posInConflict[lastVertex] = pos;
        posInConflict[vertex] = -1;
    }
}