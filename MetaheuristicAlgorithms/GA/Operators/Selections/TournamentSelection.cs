namespace MetaheuristicAlgorithms.GA.Operators.Selections;

public sealed class TournamentSelection : ISelectionOperator
{
    private readonly int _tournamentSize;

    public string Name => "TournamentSelection";

    public TournamentSelection(int tournamentSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(tournamentSize, 1);
        _tournamentSize = tournamentSize;
    }

    public Chromosome Select(ReadOnlySpan<Chromosome> population, Random rng)
    {
        int populationSize = population.Length;
        Chromosome best = population[rng.Next(populationSize)];

        for (int i = 1; i < _tournamentSize; i++)
        {
            Chromosome candidate = population[rng.Next(populationSize)];
            if (candidate.Fitness < best.Fitness)
            {
                best = candidate;
            }
        }

        return best;
    }
}