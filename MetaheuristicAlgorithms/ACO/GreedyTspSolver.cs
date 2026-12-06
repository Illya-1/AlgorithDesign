using System.Buffers;

namespace MetaheuristicAlgorithms.ACO;

public static class GreedyTspSolver
{
    private const int MaxStackAllocSize = 4096;

    public static int FindMinTourLength(SymmetricMatrix<int> distances)
    {
        int size = distances.Size;
        int globalMinLength = int.MaxValue;

        for (int startNode = 0; startNode < size; startNode++)
        {
            int tourLength = ComputeTourLengthFromStart(distances, startNode);
            if (tourLength < globalMinLength)
            {
                globalMinLength = tourLength;
            }
        }

        return globalMinLength;
    }

    private static int ComputeTourLengthFromStart(SymmetricMatrix<int> distances, int startNode)
    {
        int size = distances.Size;

        if (size is <= MaxStackAllocSize)
        {
            Span<bool> stackVisited = stackalloc bool[size];
            return RunGreedyPass(distances, startNode, stackVisited);
        }

        bool[] rentedBuffer = ArrayPool<bool>.Shared.Rent(size);
        try
        {
            Span<bool> pooledVisited = rentedBuffer.AsSpan(0, size);
            pooledVisited.Clear();
            return RunGreedyPass(distances, startNode, pooledVisited);
        }
        finally
        {
            ArrayPool<bool>.Shared.Return(rentedBuffer);
        }
    }

    private static int RunGreedyPass(
        SymmetricMatrix<int> distances,
        int startNode,
        Span<bool> visited)
    {
        int size = distances.Size;
        visited[startNode] = true;

        int currentNode = startNode;
        int totalLength = 0;

        for (int step = 1; step < size; step++)
        {
            int nextNode = FindNearestUnvisitedNode(distances, currentNode, visited);
            visited[nextNode] = true;
            totalLength += distances[currentNode, nextNode];
            currentNode = nextNode;
        }

        totalLength += distances[currentNode, startNode];
        return totalLength;
    }

    private static int FindNearestUnvisitedNode(
        SymmetricMatrix<int> distances,
        int currentNode,
        ReadOnlySpan<bool> visited)
    {
        int size = distances.Size;
        int nearestNode = -1;
        int minDistance = int.MaxValue;

        for (int candidate = 0; candidate < size; candidate++)
        {
            if (visited[candidate])
            {
                continue;
            }

            int distance = distances[currentNode, candidate];
            if (distance < minDistance)
            {
                minDistance = distance;
                nearestNode = candidate;
            }
        }

        return nearestNode;
    }
}