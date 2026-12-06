using MetaheuristicAlgorithms.GA.Operators.Crossovers;
using MetaheuristicAlgorithms.GA.Operators.Mutations;
using MetaheuristicAlgorithms.GA.Operators.Searches;
using MetaheuristicAlgorithms.GA.Operators.Selections;

namespace MetaheuristicAlgorithms.GA;

public sealed class GaSolver : IGraphColoringSolver
{
    private const int SeedStride = 10007;

    private static readonly Comparison<Chromosome> FitnessComparison =
        static (left, right) => left.Fitness.CompareTo(right.Fitness);

    private readonly GaConfig _config;
    private readonly ISelectionOperator _selection;
    private readonly ICrossoverOperator _crossover;
    private readonly IMutationOperator _mutation;
    private readonly ILocalSearchOperator _localSearch;

    public int GenerationsExecuted { get; private set; }

    public GaSolver(
        GaConfig config,
        ISelectionOperator selection,
        ICrossoverOperator crossover,
        IMutationOperator mutation,
        ILocalSearchOperator localSearch)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(config.PopulationSize, 2);
        ArgumentOutOfRangeException.ThrowIfLessThan(config.ElitismCount, 0);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(config.ElitismCount, config.PopulationSize);
        ArgumentOutOfRangeException.ThrowIfLessThan(config.MaxGenerations, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(config.MaxStagnantGenerations, 1);

        _config = config;
        _selection = selection;
        _crossover = crossover;
        _mutation = mutation;
        _localSearch = localSearch;
    }

    public Chromosome Solve(AdjacencyGraph graph)
    {
        int populationSize = _config.PopulationSize;
        int vertexCount = graph.VertexCount;

        Chromosome[] currentPop = AllocatePopulation(populationSize, vertexCount);
        Chromosome[] nextPop = AllocatePopulation(populationSize, vertexCount);

        Random initRng = new Random(_config.Seed);
        InitializePopulation(currentPop, graph, initRng);
        Array.Sort(currentPop, FitnessComparison);

        Chromosome bestSolution = new Chromosome(vertexCount);
        bestSolution.CopyFrom(currentPop[0]);

        int seedCounter = _config.Seed;
        ThreadLocal<Random> threadRng = new ThreadLocal<Random>(
            () => new Random(Interlocked.Add(ref seedCounter, SeedStride)));

        int stagnantGenerations = 0;
        int executedGenerations = 0;

        for (int gen = 1; gen <= _config.MaxGenerations; gen++)
        {
            executedGenerations = gen;

            CopyElites(currentPop, nextPop, _config.ElitismCount);
            GenerateOffspringParallel(currentPop, nextPop, graph, threadRng);

            (currentPop, nextPop) = (nextPop, currentPop);
            Array.Sort(currentPop, FitnessComparison);

            if (currentPop[0].Fitness < bestSolution.Fitness)
            {
                bestSolution.CopyFrom(currentPop[0]);
                stagnantGenerations = 0;
            }
            else
            {
                stagnantGenerations++;
            }

            if (ShouldStop(stagnantGenerations, bestSolution.Fitness))
            {
                break;
            }
        }

        GenerationsExecuted = executedGenerations;
        return bestSolution;
    }

    private static Chromosome[] AllocatePopulation(int populationSize, int vertexCount)
    {
        Chromosome[] population = new Chromosome[populationSize];
        for (int i = 0; i < populationSize; i++)
        {
            population[i] = new Chromosome(vertexCount);
        }

        return population;
    }

    private static void InitializePopulation(Chromosome[] population, AdjacencyGraph graph, Random rng)
    {
        for (int i = 0; i < population.Length; i++)
        {
            ChromosomeEvaluator.InitializeRandomized(population[i], graph, rng);
            ChromosomeEvaluator.Evaluate(population[i], graph);
        }
    }

    private static void CopyElites(Chromosome[] source, Chromosome[] destination, int elitismCount)
    {
        for (int i = 0; i < elitismCount; i++)
        {
            destination[i].CopyFrom(source[i]);
        }
    }

    private void GenerateOffspringParallel(
        Chromosome[] currentPop,
        Chromosome[] nextPop,
        AdjacencyGraph graph,
        ThreadLocal<Random> threadRng)
    {
        int elitismCount = _config.ElitismCount;
        int populationSize = _config.PopulationSize;

        Parallel.For(elitismCount, populationSize, i =>
        {
            Random rng = threadRng.Value!;
            Chromosome child = nextPop[i];

            Chromosome parent1 = _selection.Select(currentPop, rng);
            Chromosome parent2 = _selection.Select(currentPop, rng);

            if (rng.NextDouble() < _config.CrossoverRate)
            {
                _crossover.Crossover(parent1, parent2, child, rng);
            }
            else
            {
                Chromosome betterParent = parent1.Fitness <= parent2.Fitness ? parent1 : parent2;
                child.CopyFrom(betterParent);
            }

            _mutation.Mutate(child, graph, _config.MutationRate, rng);

            if (rng.NextDouble() < _config.LocalSearchRate)
            {
                _localSearch.Improve(child, graph, rng);
            }

            ChromosomeEvaluator.Evaluate(child, graph);
        });
    }

    private bool ShouldStop(int stagnantGenerations, int bestFitness)
    {
        if (stagnantGenerations >= _config.MaxStagnantGenerations)
        {
            return true;
        }

        return _config.TargetFitness is int targetFitness && bestFitness <= targetFitness;
    }
}