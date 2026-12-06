namespace MetaheuristicAlgorithms.GA;

public static class GraphGaGenerator
{
    public static AdjacencyGraph CreateGraph(
        int vertexCount,
        int minDegree,
        int maxDegree,
        int seed)
    {
        if (vertexCount < 3 || minDegree < 2 || maxDegree < minDegree || maxDegree >= vertexCount)
        {
            throw new ArgumentException("Invalid graph degree or vertex count constraints.");
        }

        Random rng = new Random(seed);
        int[] adjacency = new int[vertexCount * maxDegree];
        int[] degrees = new int[vertexCount];

        int edgeCount = BuildHamiltonianCycle(vertexCount, maxDegree, adjacency, degrees, rng);
        edgeCount = EnsureMinimumDegrees(vertexCount, minDegree, maxDegree, adjacency, degrees, edgeCount, rng);

        int targetAverageDegree = (minDegree + maxDegree) / 2;
        int targetEdgeCount = (vertexCount * targetAverageDegree) / 2;
        edgeCount = AddRandomEdges(vertexCount, maxDegree, targetEdgeCount, adjacency, degrees, edgeCount, rng);

        return BuildCsr(vertexCount, maxDegree, edgeCount, adjacency, degrees);
    }

    private static int BuildHamiltonianCycle(
        int vertexCount,
        int maxDegree,
        int[] adjacency,
        int[] degrees,
        Random rng)
    {
        int[] order = new int[vertexCount];
        for (int i = 0; i < vertexCount; i++)
        {
            order[i] = i;
        }

        for (int i = vertexCount - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }

        int edgeCount = 0;
        for (int i = 0; i < vertexCount; i++)
        {
            int u = order[i];
            int v = order[(i + 1) % vertexCount];
            if (TryAddEdge(u, v, maxDegree, adjacency, degrees))
            {
                edgeCount++;
            }
        }

        return edgeCount;
    }

    private static int EnsureMinimumDegrees(
        int vertexCount,
        int minDegree,
        int maxDegree,
        int[] adjacency,
        int[] degrees,
        int edgeCount,
        Random rng)
    {
        for (int u = 0; u < vertexCount; u++)
        {
            while (degrees[u] < minDegree)
            {
                bool added = false;
                for (int attempt = 0; attempt < vertexCount; attempt++)
                {
                    int v = rng.Next(vertexCount);
                    if (u != v && degrees[v] < maxDegree && TryAddEdge(u, v, maxDegree, adjacency, degrees))
                    {
                        edgeCount++;
                        added = true;
                        break;
                    }
                }

                if (!added)
                {
                    for (int v = 0; v < vertexCount; v++)
                    {
                        if (u != v && degrees[v] < maxDegree && TryAddEdge(u, v, maxDegree, adjacency, degrees))
                        {
                            edgeCount++;
                            added = true;
                            break;
                        }
                    }
                }

                if (!added)
                {
                    break;
                }
            }
        }

        return edgeCount;
    }

    private static int AddRandomEdges(
        int vertexCount,
        int maxDegree,
        int targetEdgeCount,
        int[] adjacency,
        int[] degrees,
        int edgeCount,
        Random rng)
    {
        int[] eligible = new int[vertexCount];
        int[] posInEligible = new int[vertexCount];
        int eligibleCount = 0;

        for (int v = 0; v < vertexCount; v++)
        {
            if (degrees[v] < maxDegree)
            {
                eligible[eligibleCount] = v;
                posInEligible[v] = eligibleCount;
                eligibleCount++;
            }
        }

        int failedAttempts = 0;
        int maxFailedAttempts = vertexCount * 4;

        while (edgeCount < targetEdgeCount && eligibleCount >= 2 && failedAttempts < maxFailedAttempts)
        {
            int idx1 = rng.Next(eligibleCount);
            int idx2 = rng.Next(eligibleCount - 1);
            if (idx2 >= idx1)
            {
                idx2++;
            }

            int u = eligible[idx1];
            int v = eligible[idx2];

            if (TryAddEdge(u, v, maxDegree, adjacency, degrees))
            {
                edgeCount++;
                failedAttempts = 0;

                if (degrees[u] == maxDegree)
                {
                    RemoveFromEligible(u, eligible, posInEligible, ref eligibleCount);
                }

                if (degrees[v] == maxDegree)
                {
                    RemoveFromEligible(v, eligible, posInEligible, ref eligibleCount);
                }
            }
            else
            {
                failedAttempts++;
            }
        }

        return edgeCount;
    }

    private static void RemoveFromEligible(
        int vertex,
        int[] eligible,
        int[] posInEligible,
        ref int eligibleCount)
    {
        int pos = posInEligible[vertex];
        eligibleCount--;
        int lastVertex = eligible[eligibleCount];
        eligible[pos] = lastVertex;
        posInEligible[lastVertex] = pos;
    }

    private static bool TryAddEdge(
        int u,
        int v,
        int maxDegree,
        int[] adjacency,
        int[] degrees)
    {
        if (u == v || degrees[u] >= maxDegree || degrees[v] >= maxDegree)
        {
            return false;
        }

        if (HasEdge(u, v, maxDegree, adjacency, degrees))
        {
            return false;
        }

        adjacency[u * maxDegree + degrees[u]] = v;
        degrees[u]++;

        adjacency[v * maxDegree + degrees[v]] = u;
        degrees[v]++;

        return true;
    }

    private static bool HasEdge(
        int u,
        int v,
        int maxDegree,
        int[] adjacency,
        int[] degrees)
    {
        ReadOnlySpan<int> neighbors = adjacency.AsSpan(u * maxDegree, degrees[u]);
        return neighbors.IndexOf(v) >= 0;
    }

    private static AdjacencyGraph BuildCsr(
        int vertexCount,
        int maxDegree,
        int edgeCount,
        int[] adjacency,
        int[] degrees)
    {
        int[] offsets = new int[vertexCount + 1];
        int[] neighbors = new int[edgeCount * 2];

        for (int v = 0; v < vertexCount; v++)
        {
            offsets[v + 1] = offsets[v] + degrees[v];
        }

        for (int v = 0; v < vertexCount; v++)
        {
            int degree = degrees[v];
            Span<int> target = neighbors.AsSpan(offsets[v], degree);
            adjacency.AsSpan(v * maxDegree, degree).CopyTo(target);
            target.Sort();
        }

        return new AdjacencyGraph(vertexCount, offsets, neighbors);
    }
}