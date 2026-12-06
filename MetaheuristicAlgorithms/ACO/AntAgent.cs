using System.Runtime.CompilerServices;

namespace MetaheuristicAlgorithms.ACO;

public sealed class AntAgent
{
    private readonly int[] _tour;
    private readonly int[] _unvisitedNodes;
    private readonly Random _rng;
    private int _unvisitedCount;

    public bool IsWild { get; }
    public int TourLength { get; private set; }
    public ReadOnlySpan<int> Tour => _tour;

    public AntAgent(int nodeCount, bool isWild, int seed)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(nodeCount);

        IsWild = isWild;
        _tour = new int[nodeCount + 1];
        _unvisitedNodes = new int[nodeCount];
        _rng = new Random(seed);
    }

    public void ConstructTour(
        int startNode,
        SymmetricMatrix<int> distances,
        SymmetricMatrix<double> transitionWeights)
    {
        int nodeCount = _unvisitedNodes.Length;
        InitializeTourState(startNode);

        _tour[0] = startNode;
        int currentNode = startNode;
        int totalLength = 0;

        for (int step = 1; step < nodeCount; step++)
        {
            int nextNode = IsWild
                ? SelectWildNextNode()
                : SelectStandardNextNode(currentNode, transitionWeights);

            _tour[step] = nextNode;
            totalLength += distances[currentNode, nextNode];
            currentNode = nextNode;
        }

        _tour[nodeCount] = startNode;
        totalLength += distances[currentNode, startNode];
        TourLength = totalLength;
    }

    private void InitializeTourState(int startNode)
    {
        int nodeCount = _unvisitedNodes.Length;

        for (int i = 0; i < nodeCount; i++)
        {
            _unvisitedNodes[i] = i;
        }

        _unvisitedCount = nodeCount;
        RemoveAt(startNode);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int SelectWildNextNode()
    {
        int index = _rng.Next(0, _unvisitedCount);
        return RemoveAt(index);
    }

    private int SelectStandardNextNode(int currentNode, SymmetricMatrix<double> transitionWeights)
    {
        int size = transitionWeights.Size;
        ReadOnlySpan<double> rowWeights = transitionWeights
            .AsReadOnlySpan()
            .Slice(currentNode * size, size);

        double sum = 0.0;
        for (int i = 0; i < _unvisitedCount; i++)
        {
            sum += rowWeights[_unvisitedNodes[i]];
        }

        if (sum is <= 0.0 || !double.IsFinite(sum))
        {
            return SelectWildNextNode();
        }

        double threshold = _rng.NextDouble() * sum;
        double cumulative = 0.0;
        int lastIndex = _unvisitedCount - 1;

        for (int i = 0; i < lastIndex; i++)
        {
            cumulative += rowWeights[_unvisitedNodes[i]];
            if (cumulative >= threshold)
            {
                return RemoveAt(i);
            }
        }

        return RemoveAt(lastIndex);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int RemoveAt(int index)
    {
        int node = _unvisitedNodes[index];
        _unvisitedNodes[index] = _unvisitedNodes[--_unvisitedCount];
        return node;
    }
}