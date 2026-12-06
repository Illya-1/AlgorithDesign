namespace MetaheuristicAlgorithms.GA;

public sealed class AdjacencyGraph
{
    private readonly int[] _offsets;
    private readonly int[] _neighbors;

    public int VertexCount { get; }
    public int EdgeCount { get; }

    public AdjacencyGraph(int vertexCount, int[] offsets, int[] neighbors)
    {
        VertexCount = vertexCount;
        _offsets = offsets;
        _neighbors = neighbors;
        EdgeCount = neighbors.Length / 2;
    }

    public ReadOnlySpan<int> GetNeighbors(int vertex)
    {
        int start = _offsets[vertex];
        int length = _offsets[vertex + 1] - start;
        return _neighbors.AsSpan(start, length);
    }

    public int GetDegree(int vertex)
    {
        return _offsets[vertex + 1] - _offsets[vertex];
    }
}