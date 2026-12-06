using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace MetaheuristicAlgorithms.ACO;

public sealed class AcoSolver: ITspSolver<AcoConfig>
{
    private SymmetricMatrix<int> _distances = null!;
    private SymmetricMatrix<double> _heuristicMatrix = null!;
    private SymmetricMatrix<double> _pheromones = null!;
    private SymmetricMatrix<double> _transitionWeights = null!;
    private AntAgent[] _ants = null!;
    private int[] _startNodesPool = null!;
    private int[] _bestTour = null!;
    private Random _masterRng = null!;
    private Action<int> _constructTourAction = null!;
    private AcoConfig _config;
    private double _lMin;
    private int _bestTourLength;
    private int _lastIterationBestLength;

    public int CurrentIteration { get; private set; }
    public int BestTourLength => _bestTourLength;
    public ReadOnlySpan<int> BestTour => _bestTour;

    public void Initialize(SymmetricMatrix<int> distances, AcoConfig config)
    {
        ArgumentNullException.ThrowIfNull(distances);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(config.TotalAnts);
        ArgumentOutOfRangeException.ThrowIfNegative(config.WildAnts);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(config.WildAnts, config.TotalAnts);

        int size = distances.Size;
        _distances = distances;
        _config = config;
        _heuristicMatrix = new SymmetricMatrix<double>(size);
        _pheromones = new SymmetricMatrix<double>(size);
        _transitionWeights = new SymmetricMatrix<double>(size);
        _ants = new AntAgent[config.TotalAnts];
        _startNodesPool = new int[size];
        _bestTour = new int[size + 1];
        _masterRng = new Random(config.Seed);
        _constructTourAction = ConstructAntTour;
        _bestTourLength = int.MaxValue;
        _lastIterationBestLength = int.MaxValue;
        CurrentIteration = 0;

        InitializeMatrices(size);
        InitializeColony(size);
        _lMin = GreedyTspSolver.FindMinTourLength(distances);
        RecalculateTransitionWeights();
    }

    public void Step()
    {
        ShuffleStartNodes();
        Parallel.For(0, _ants.Length, _constructTourAction);
        _lastIterationBestLength = UpdateGlobalBest();
        EvaporatePheromones();
        DepositPheromones();
        RecalculateTransitionWeights();
        CurrentIteration++;
    }

    public void Run(int iterations, Action<AlgorithmStepMetrics>? onStepCompleted = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(iterations);

        for (int i = 0; i < iterations; i++)
        {
            Step();
            onStepCompleted?.Invoke(
                new AlgorithmStepMetrics(CurrentIteration, _bestTourLength, _lastIterationBestLength));
        }
    }

    private void InitializeMatrices(int size)
    {
        _pheromones.AsSpan().Fill(_config.InitialPheromone);

        for (int row = 0; row < size; row++)
        {
            _heuristicMatrix[row, row] = 0.0;
            _pheromones[row, row] = 0.0;

            for (int col = row + 1; col < size; col++)
            {
                int distance = _distances[row, col];
                double heuristic = distance > 0
                    ? Math.Pow(1.0 / distance, _config.Beta)
                    : 0.0;
                _heuristicMatrix[row, col] = heuristic;
            }
        }
    }

    private void InitializeColony(int size)
    {
        int standardAntCount = _config.TotalAnts - _config.WildAnts;

        for (int i = 0; i < _config.TotalAnts; i++)
        {
            bool isWild = i >= standardAntCount;
            _ants[i] = new AntAgent(size, isWild, _masterRng.Next());
        }

        for (int i = 0; i < size; i++)
        {
            _startNodesPool[i] = i;
        }
    }

    private void ShuffleStartNodes()
    {
        int count = _startNodesPool.Length;

        for (int i = count - 1; i > 0; i--)
        {
            int j = _masterRng.Next(0, i + 1);
            (_startNodesPool[i], _startNodesPool[j]) = (_startNodesPool[j], _startNodesPool[i]);
        }
    }

    private void ConstructAntTour(int antIndex)
    {
        int startNode = _startNodesPool[antIndex % _startNodesPool.Length];
        _ants[antIndex].ConstructTour(startNode, _distances, _transitionWeights);
    }

    private int UpdateGlobalBest()
    {
        int iterationBest = int.MaxValue;
        AntAgent? bestAnt = null;

        for (int i = 0; i < _ants.Length; i++)
        {
            AntAgent ant = _ants[i];
            if (ant.TourLength < iterationBest)
            {
                iterationBest = ant.TourLength;
                bestAnt = ant;
            }
        }

        if (bestAnt is not null && iterationBest < _bestTourLength)
        {
            _bestTourLength = iterationBest;
            bestAnt.Tour.CopyTo(_bestTour);
        }

        return iterationBest;
    }

    private void EvaporatePheromones()
    {
        Span<double> pheromoneSpan = _pheromones.AsSpan();
        Span<Vector<double>> vectors = MemoryMarshal.Cast<double, Vector<double>>(pheromoneSpan);

        double evaporationFactor = 1.0 - _config.Rho;
        double minPheromone = _config.MinPheromone;
        Vector<double> factorVec = new(evaporationFactor);
        Vector<double> minVec = new(minPheromone);

        for (int i = 0; i < vectors.Length; i++)
        {
            vectors[i] = Vector.Max(vectors[i] * factorVec, minVec);
        }

        int scalarStart = vectors.Length * Vector<double>.Count;
        for (int i = scalarStart; i < pheromoneSpan.Length; i++)
        {
            double evaporated = pheromoneSpan[i] * evaporationFactor;
            pheromoneSpan[i] = evaporated < minPheromone ? minPheromone : evaporated;
        }
    }

    private void DepositPheromones()
    {
        for (int k = 0; k < _ants.Length; k++)
        {
            AntAgent ant = _ants[k];
            double delta = _lMin / ant.TourLength;
            ReadOnlySpan<int> tour = ant.Tour;
            int edgeCount = tour.Length - 1;

            for (int step = 0; step < edgeCount; step++)
            {
                _pheromones[tour[step], tour[step + 1]] += delta;
            }
        }
    }

    private void RecalculateTransitionWeights()
    {
        ReadOnlySpan<double> tauSpan = _pheromones.AsReadOnlySpan();
        ReadOnlySpan<double> heuristicSpan = _heuristicMatrix.AsReadOnlySpan();
        Span<double> weightsSpan = _transitionWeights.AsSpan();

        if (_config.Alpha is 4.0)
        {
            RecalculateWeightsAlphaFour(tauSpan, heuristicSpan, weightsSpan);
            return;
        }

        RecalculateWeightsGeneral(tauSpan, heuristicSpan, weightsSpan, _config.Alpha);
    }

    private static void RecalculateWeightsAlphaFour(
        ReadOnlySpan<double> tauSpan,
        ReadOnlySpan<double> heuristicSpan,
        Span<double> weightsSpan)
    {
        ReadOnlySpan<Vector<double>> tauVectors = MemoryMarshal.Cast<double, Vector<double>>(tauSpan);
        ReadOnlySpan<Vector<double>> heuristicVectors = MemoryMarshal.Cast<double, Vector<double>>(heuristicSpan);
        Span<Vector<double>> weightVectors = MemoryMarshal.Cast<double, Vector<double>>(weightsSpan);

        for (int i = 0; i < weightVectors.Length; i++)
        {
            Vector<double> tau = tauVectors[i];
            Vector<double> tau2 = tau * tau;
            Vector<double> tau4 = tau2 * tau2;
            weightVectors[i] = tau4 * heuristicVectors[i];
        }

        int scalarStart = weightVectors.Length * Vector<double>.Count;
        for (int i = scalarStart; i < weightsSpan.Length; i++)
        {
            double tau = tauSpan[i];
            double tau2 = tau * tau;
            weightsSpan[i] = tau2 * tau2 * heuristicSpan[i];
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void RecalculateWeightsGeneral(
        ReadOnlySpan<double> tauSpan,
        ReadOnlySpan<double> heuristicSpan,
        Span<double> weightsSpan,
        double alpha)
    {
        for (int i = 0; i < weightsSpan.Length; i++)
        {
            weightsSpan[i] = Math.Pow(tauSpan[i], alpha) * heuristicSpan[i];
        }
    }
}