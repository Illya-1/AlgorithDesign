namespace MetaheuristicAlgorithms.GA;

public sealed class Chromosome
{
    public int[] Genes { get; }
    public int ConflictCount { get; set; }
    public int ColorCount { get; set; }
    public int Fitness { get; set; }

    public Chromosome(int vertexCount)
    {
        Genes = new int[vertexCount];
    }

    public void CopyFrom(Chromosome source)
    {
        source.Genes.AsSpan().CopyTo(Genes);
        ConflictCount = source.ConflictCount;
        ColorCount = source.ColorCount;
        Fitness = source.Fitness;
    }
}