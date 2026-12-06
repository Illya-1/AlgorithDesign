namespace MetaheuristicAlgorithms.ACO;

public static class GraphAcoGenerator
{
    public static SymmetricMatrix<int> CreateGraph(
        int size,
        int minWeight,
        int maxWeight,
        int seed)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minWeight, maxWeight);

        SymmetricMatrix<int> matrix = new(size);
        Random rng = new(seed);
        int upperBound = maxWeight is int.MaxValue ? int.MaxValue : maxWeight + 1;

        for (int row = 0; row < size; row++)
        {
            matrix[row, row] = 0;

            for (int col = row + 1; col < size; col++)
            {
                matrix[row, col] = rng.Next(minWeight, upperBound);
            }
        }

        return matrix;
    }
}