namespace MetaheuristicAlgorithms.GA.Operators.Mutations;

internal static class MutationHelper
{
    public static int GetMaxColor(ReadOnlySpan<int> genes)
    {
        int maxColor = 0;
        for (int i = 0; i < genes.Length; i++)
        {
            int color = genes[i];
            if (color > maxColor)
            {
                maxColor = color;
            }
        }

        return maxColor;
    }
}