using System.Runtime.CompilerServices;

namespace MetaheuristicAlgorithms.ACO.Gemini;

public class GeminiAcoSolver : ITspSolver<GeminiAcoConfig>
{
    private SymmetricMatrix<int>? _distances;
    private GeminiAcoConfig _config = GeminiAcoConfig.Default;
    private Random _random = Random.Shared;

    private int _vertexCount;
    private double _qParameter;
    private double _minPheromone;
    private int _lastIterationBestLength;
    
    private double[] _pheromones = [];
    private double[] _pheromoneDelta = [];
    private double[] _heuristicBeta = [];
    private int[] _tours = [];
    private int[] _tourLengths = [];
    private int[] _bestTour = [];
    private int[] _unvisited = [];
    private int[] _startVertices = [];
    private double[] _weights = [];

    public int CurrentIteration { get; private set; }
    public int BestTourLength { get; private set; } = int.MaxValue;
    public ReadOnlySpan<int> BestTour => _bestTour;

    public void Initialize(SymmetricMatrix<int> distances, GeminiAcoConfig config)
    {
        ArgumentNullException.ThrowIfNull(distances);
        ArgumentNullException.ThrowIfNull(config);

        if (config.AntCount <= 0 || config.AntCount > distances.Size)
            throw new ArgumentOutOfRangeException(nameof(config), "Количество муравьёв должно быть в диапазоне [1, N].");

        if (config.WildAntCount < 0 || config.WildAntCount > config.AntCount)
            throw new ArgumentOutOfRangeException(nameof(config), "Количество диких муравьёв не может превышать общее число муравьёв.");

        if (config.Rho is <= 0.0 or >= 1.0)
            throw new ArgumentOutOfRangeException(nameof(config), "Коэффициент испарения Rho должен быть в интервале (0, 1).");

        _distances = distances;
        _config = config;
        _vertexCount = distances.Size;
        _random = config.Seed.HasValue ? new Random(config.Seed.Value) : new Random();

        CurrentIteration = 0;
        BestTourLength = int.MaxValue;
        _lastIterationBestLength = int.MaxValue;

        int matrixLength = _vertexCount * _vertexCount;
        _pheromones = new double[matrixLength];
        _pheromoneDelta = new double[matrixLength];
        _heuristicBeta = new double[matrixLength];

        _tours = new int[config.AntCount * _vertexCount];
        _tourLengths = new int[config.AntCount];
        _bestTour = new int[_vertexCount];
        _unvisited = new int[_vertexCount];
        _startVertices = new int[_vertexCount];
        _weights = new double[_vertexCount];

        for (int i = 0; i < _vertexCount; i++)
        {
            _startVertices[i] = i;
        }
        
        int greedyMinLength = FindGreedyMinTourLength(distances, _bestTour);
        BestTourLength = greedyMinLength;
        _lastIterationBestLength = greedyMinLength;
        
        _qParameter = greedyMinLength;
        double initialPheromone = 1.0 / greedyMinLength;
        _minPheromone = initialPheromone * 1e-4;
        
        ReadOnlySpan<int> distSpan = distances.AsReadOnlySpan();
        for (int i = 0; i < _vertexCount; i++)
        {
            int rowOffset = i * _vertexCount;
            for (int j = 0; j < _vertexCount; j++)
            {
                if (i == j)
                {
                    _pheromones[rowOffset + j] = 0.0;
                    _heuristicBeta[rowOffset + j] = 0.0;
                    continue;
                }

                int dist = distSpan[rowOffset + j];
                _pheromones[rowOffset + j] = initialPheromone;
                _heuristicBeta[rowOffset + j] = dist > 0
                    ? Math.Pow(1.0 / dist, config.Beta)
                    : 0.0;
            }
        }
    }

    public void Step()
    {
        if (_distances is null)
            throw new InvalidOperationException("Решатель не инициализирован. Вызовите Initialize перед Step.");

        int n = _vertexCount;
        int antCount = _config.AntCount;
        int wildCount = _config.WildAntCount;
        ReadOnlySpan<int> distSpan = _distances.AsReadOnlySpan();
        
        for (int i = 0; i < antCount; i++)
        {
            int swapIndex = _random.Next(i, n);
            (_startVertices[i], _startVertices[swapIndex]) = (_startVertices[swapIndex], _startVertices[i]);
        }

        int iterationBestLength = int.MaxValue;
        int iterationBestAnt = -1;
        
        for (int ant = 0; ant < antCount; ant++)
        {
            bool isWild = ant < wildCount;
            int tourOffset = ant * n;
            int startVertex = _startVertices[ant];

            int tourLength = BuildAntTour(
                startVertex,
                isWild,
                distSpan,
                _tours.AsSpan(tourOffset, n)
            );

            _tourLengths[ant] = tourLength;

            if (tourLength < iterationBestLength)
            {
                iterationBestLength = tourLength;
                iterationBestAnt = ant;
            }
        }

        _lastIterationBestLength = iterationBestLength;

        if (iterationBestLength < BestTourLength && iterationBestAnt >= 0)
        {
            BestTourLength = iterationBestLength;
            _tours.AsSpan(iterationBestAnt * n, n).CopyTo(_bestTour);
        }

        UpdatePheromones();
        CurrentIteration++;
    }

    public void Run(int iterations, Action<AlgorithmStepMetrics>? onStepCompleted = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(iterations);

        for (int i = 0; i < iterations; i++)
        {
            Step();

            if (onStepCompleted is not null && CurrentIteration % 20 == 0)
            {
                onStepCompleted(new AlgorithmStepMetrics(
                    Iteration: CurrentIteration,
                    GlobalBestLength: BestTourLength,
                    IterationBestLength: _lastIterationBestLength
                ));
            }
        }
    }

    private int BuildAntTour(
        int startVertex,
        bool isWild,
        ReadOnlySpan<int> distSpan,
        Span<int> tour)
    {
        int n = _vertexCount;
        tour[0] = startVertex;
        
        int unvisitedCount = 0;
        for (int v = 0; v < n; v++)
        {
            if (v != startVertex)
                _unvisited[unvisitedCount++] = v;
        }

        int current = startVertex;
        int totalLength = 0;

        for (int step = 1; step < n; step++)
        {
            int chosenPoolIndex = isWild
                ? _random.Next(unvisitedCount)
                : SelectNextVertexRoulette(current, unvisitedCount);

            int nextVertex = _unvisited[chosenPoolIndex];
            
            unvisitedCount--;
            _unvisited[chosenPoolIndex] = _unvisited[unvisitedCount];

            tour[step] = nextVertex;
            totalLength += distSpan[current * n + nextVertex];
            current = nextVertex;
        }
        
        totalLength += distSpan[current * n + startVertex];
        return totalLength;
    }

    private int SelectNextVertexRoulette(int currentVertex, int unvisitedCount)
    {
        int rowOffset = currentVertex * _vertexCount;
        double alpha = _config.Alpha;
        double totalWeight = 0.0;

        for (int i = 0; i < unvisitedCount; i++)
        {
            int candidate = _unvisited[i];
            int idx = rowOffset + candidate;

            double tau = _pheromones[idx];
            double tauAlpha = FastPow(tau, alpha);
            double weight = tauAlpha * _heuristicBeta[idx];

            _weights[i] = weight;
            totalWeight += weight;
        }
        
        if (totalWeight <= 0.0 || double.IsNaN(totalWeight))
            return _random.Next(unvisitedCount);

        double threshold = _random.NextDouble() * totalWeight;
        double cumulative = 0.0;

        for (int i = 0; i < unvisitedCount; i++)
        {
            cumulative += _weights[i];
            if (cumulative >= threshold)
                return i;
        }

        return unvisitedCount - 1;
    }

    private void UpdatePheromones()
    {
        int n = _vertexCount;
        int antCount = _config.AntCount;
        Array.Clear(_pheromoneDelta);
        
        for (int ant = 0; ant < antCount; ant++)
        {
            double deposit = _qParameter / _tourLengths[ant];
            ReadOnlySpan<int> tour = _tours.AsSpan(ant * n, n);

            for (int step = 0; step < n - 1; step++)
            {
                int from = tour[step];
                int to = tour[step + 1];
                _pheromoneDelta[from * n + to] += deposit;
                _pheromoneDelta[to * n + from] += deposit;
            }

            int last = tour[n - 1];
            int first = tour[0];
            _pheromoneDelta[last * n + first] += deposit;
            _pheromoneDelta[first * n + last] += deposit;
        }
        
        double evaporationRetention = 1.0 - _config.Rho;
        for (int i = 0; i < n; i++)
        {
            int rowOffset = i * n;
            for (int j = i + 1; j < n; j++)
            {
                int idx1 = rowOffset + j;
                int idx2 = j * n + i;

                double updated = evaporationRetention * _pheromones[idx1] + _pheromoneDelta[idx1];
                if (updated < _minPheromone)
                    updated = _minPheromone;

                _pheromones[idx1] = updated;
                _pheromones[idx2] = updated;
            }
        }
    }

    private static int FindGreedyMinTourLength(SymmetricMatrix<int> distances, Span<int> bestGreedyTour)
    {
        int n = distances.Size;
        ReadOnlySpan<int> distSpan = distances.AsReadOnlySpan();

        int globalBestLength = int.MaxValue;
        Span<bool> visited = stackalloc bool[n];
        Span<int> currentTour = stackalloc int[n];

        for (int start = 0; start < n; start++)
        {
            visited.Clear();
            int current = start;
            visited[current] = true;
            currentTour[0] = current;
            int length = 0;

            for (int step = 1; step < n; step++)
            {
                int nearestCity = -1;
                int minDistance = int.MaxValue;
                int rowOffset = current * n;

                for (int candidate = 0; candidate < n; candidate++)
                {
                    if (!visited[candidate])
                    {
                        int d = distSpan[rowOffset + candidate];
                        if (d < minDistance)
                        {
                            minDistance = d;
                            nearestCity = candidate;
                        }
                    }
                }

                visited[nearestCity] = true;
                currentTour[step] = nearestCity;
                length += minDistance;
                current = nearestCity;
            }

            length += distSpan[current * n + start];

            if (length < globalBestLength)
            {
                globalBestLength = length;
                currentTour.CopyTo(bestGreedyTour);
            }
        }

        return globalBestLength;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double FastPow(double value, double exponent)
    {
        if (exponent == 4.0)
        {
            double sq = value * value;
            return sq * sq;
        }

        return Math.Pow(value, exponent);
    }
}