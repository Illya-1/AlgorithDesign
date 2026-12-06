using System.Diagnostics;

namespace MetaheuristicAlgorithms.GA.Gemini;

public sealed class GeminiGaSolver : IGraphColoringSolver
{
    // Подобранные параметры меметического ГА для графов ~300 вершин (степени 2..30)
    private const int PopulationSize = 60;
    private const int MaxGenerations = 400;
    private const int StagnationLimit = 80;
    private const int EliteCount = 4;
    private const int TournamentSize = 4;
    private const double CrossoverRate = 0.85;
    private const double MutationRate = 0.35;
    private const double LocalSearchRate = 0.85;
    private const int TabuIterations = 250;
    private const int ConflictPenalty = 10_000;

    private readonly Random _random;

    public int GenerationsExecuted { get; private set; }

    public GeminiGaSolver() : this(42)
    {
    }

    public GeminiGaSolver(int seed)
    {
        _random = new Random(seed);
    }

    public Chromosome Solve(AdjacencyGraph graph)
    {
        ArgumentNullException.ThrowIfNull(graph);

        GenerationsExecuted = 0;
        int n = graph.VertexCount;

        if (n == 0)
        {
            return new Chromosome(0)
            {
                ColorCount = 0,
                ConflictCount = 0,
                Fitness = 0
            };
        }

        Chromosome[] population = InitializePopulation(graph);
        Chromosome[] nextPopulation = new Chromosome[PopulationSize];
        for (int i = 0; i < PopulationSize; i++)
        {
            nextPopulation[i] = new Chromosome(n);
        }

        Chromosome bestSolution = new Chromosome(n);
        int bestIndex = 0;
        for (int i = 1; i < PopulationSize; i++)
        {
            if (population[i].Fitness < population[bestIndex].Fitness)
            {
                bestIndex = i;
            }
        }
        bestSolution.CopyFrom(population[bestIndex]);

        int stagnationCounter = 0;

        for (int gen = 1; gen <= MaxGenerations; gen++)
        {
            GenerationsExecuted = gen;

            // Сортируем популяцию по возрастанию Fitness (минимизация)
            Array.Sort(population, static (a, b) => a.Fitness.CompareTo(b.Fitness));

            if (population[0].Fitness < bestSolution.Fitness)
            {
                bestSolution.CopyFrom(population[0]);
                stagnationCounter = 0;
            }
            else
            {
                stagnationCounter++;
            }

            // Критерий остановки по стагнации при наличии корректной раскраски
            if (bestSolution.ConflictCount == 0 && stagnationCounter >= StagnationLimit)
            {
                break;
            }

            // Перенос элитных особей с периодическим глубоким локальным поиском лидера
            for (int e = 0; e < EliteCount; e++)
            {
                nextPopulation[e].CopyFrom(population[e]);
                if (e == 0 && gen % 5 == 0)
                {
                    LocalSearch(graph, nextPopulation[e], TabuIterations * 2);
                    Evaluate(graph, nextPopulation[e]);
                    if (nextPopulation[e].Fitness < bestSolution.Fitness)
                    {
                        bestSolution.CopyFrom(nextPopulation[e]);
                        stagnationCounter = 0;
                    }
                }
            }

            // Генерация потомков
            for (int i = EliteCount; i < PopulationSize; i++)
            {
                Chromosome parent1 = SelectParent(population);
                Chromosome child = nextPopulation[i];

                if (_random.NextDouble() < CrossoverRate)
                {
                    Chromosome parent2 = SelectParent(population);
                    Crossover(graph, parent1, parent2, child);
                }
                else
                {
                    child.CopyFrom(parent1);
                }

                if (_random.NextDouble() < MutationRate)
                {
                    Mutate(graph, child);
                }

                if (_random.NextDouble() < LocalSearchRate)
                {
                    LocalSearch(graph, child, TabuIterations);
                }

                Evaluate(graph, child);
            }

            (population, nextPopulation) = (nextPopulation, population);
        }

        // Финальная проверка лучшей особи в последней популяции
        for (int i = 0; i < PopulationSize; i++)
        {
            if (population[i].Fitness < bestSolution.Fitness)
            {
                bestSolution.CopyFrom(population[i]);
            }
        }

        return bestSolution;
    }

    public static void RunGa(AdjacencyGraph? inputGraph = null)
    {
        AdjacencyGraph graph = inputGraph ?? GraphGaGenerator.CreateGraph(300, 2, 30, 42);

        var solver = new GeminiGaSolver();
        var stopwatch = Stopwatch.StartNew();
        Chromosome solution = solver.Solve(graph);
        stopwatch.Stop();

        Console.WriteLine("=== Результаты работы генетического алгоритма (раскраска графа) ===");
        Console.WriteLine($"Вершин: {graph.VertexCount}, Рёбер: {graph.EdgeCount}");
        Console.WriteLine($"Найдено цветов: {solution.ColorCount}");
        Console.WriteLine($"Число конфликтов: {solution.ConflictCount}");
        Console.WriteLine($"Пройдено поколений: {solver.GenerationsExecuted}");
        Console.WriteLine($"Время выполнения: {stopwatch.Elapsed.TotalMilliseconds:F2} мс");
    }

    // -------------------------------------------------------------------------
    // Операторы эволюции (private методы)
    // -------------------------------------------------------------------------

    private Chromosome[] InitializePopulation(AdjacencyGraph graph)
    {
        int n = graph.VertexCount;
        var population = new Chromosome[PopulationSize];

        for (int i = 0; i < PopulationSize; i++)
        {
            var chromosome = new Chromosome(n);
            if (i < PopulationSize / 2)
            {
                InitializeDsaturGreedy(graph, chromosome);
            }
            else
            {
                InitializeRandomOrderGreedy(graph, chromosome);
            }

            LocalSearch(graph, chromosome, TabuIterations / 2);
            Evaluate(graph, chromosome);
            population[i] = chromosome;
        }

        return population;
    }

    private void InitializeDsaturGreedy(AdjacencyGraph graph, Chromosome chromosome)
    {
        int n = graph.VertexCount;
        int[] genes = chromosome.Genes;
        Array.Fill(genes, -1);

        int[] saturation = new int[n];
        bool[] colored = new bool[n];
        // Битовые маски или списки занятых цветов соседями
        var neighborColors = new HashSet<int>[n];
        for (int i = 0; i < n; i++)
        {
            neighborColors[i] = new HashSet<int>();
        }

        bool[] usedColors = new bool[n + 1];

        for (int step = 0; step < n; step++)
        {
            // Выбор вершины с максимальной степенью насыщения (при равенстве — по степени + случайный tie-break)
            int selected = -1;
            int bestSat = -1;
            int bestDeg = -1;

            for (int v = 0; v < n; v++)
            {
                if (colored[v]) continue;

                int sat = saturation[v];
                int deg = graph.GetDegree(v);

                if (sat > bestSat ||
                    (sat == bestSat && deg > bestDeg) ||
                    (sat == bestSat && deg == bestDeg && _random.Next(2) == 0))
                {
                    bestSat = sat;
                    bestDeg = deg;
                    selected = v;
                }
            }

            ReadOnlySpan<int> neighbors = graph.GetNeighbors(selected);
            Array.Clear(usedColors, 0, n + 1);

            for (int i = 0; i < neighbors.Length; i++)
            {
                int c = genes[neighbors[i]];
                if (c >= 0)
                {
                    usedColors[c] = true;
                }
            }

            int chosenColor = 0;
            while (usedColors[chosenColor])
            {
                chosenColor++;
            }

            genes[selected] = chosenColor;
            colored[selected] = true;

            for (int i = 0; i < neighbors.Length; i++)
            {
                int u = neighbors[i];
                if (!colored[u] && neighborColors[u].Add(chosenColor))
                {
                    saturation[u]++;
                }
            }
        }
    }

    private void InitializeRandomOrderGreedy(AdjacencyGraph graph, Chromosome chromosome)
    {
        int n = graph.VertexCount;
        int[] genes = chromosome.Genes;
        Array.Fill(genes, -1);

        int[] order = new int[n];
        for (int i = 0; i < n; i++) order[i] = i;

        // Перемешивание Фишера-Йетса
        for (int i = n - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }

        bool[] usedColors = new bool[n + 1];
        for (int idx = 0; idx < n; idx++)
        {
            int v = order[idx];
            ReadOnlySpan<int> neighbors = graph.GetNeighbors(v);
            Array.Clear(usedColors, 0, n + 1);

            for (int i = 0; i < neighbors.Length; i++)
            {
                int c = genes[neighbors[i]];
                if (c >= 0)
                {
                    usedColors[c] = true;
                }
            }

            int color = 0;
            while (usedColors[color]) color++;
            genes[v] = color;
        }
    }

    private void Evaluate(AdjacencyGraph graph, Chromosome chromosome)
    {
        int n = graph.VertexCount;
        int[] genes = chromosome.Genes;

        // Канонизация индексов цветов в диапазон [0 .. k-1] для устранения избыточности кодировки
        int maxColor = 0;
        for (int i = 0; i < n; i++)
        {
            if (genes[i] > maxColor) maxColor = genes[i];
        }

        int[] colorMap = new int[maxColor + 1];
        Array.Fill(colorMap, -1);
        int nextColorId = 0;

        for (int i = 0; i < n; i++)
        {
            int c = genes[i];
            int mapped = colorMap[c];
            if (mapped == -1)
            {
                mapped = nextColorId++;
                colorMap[c] = mapped;
            }
            genes[i] = mapped;
        }

        int conflicts = 0;
        for (int v = 0; v < n; v++)
        {
            int cv = genes[v];
            ReadOnlySpan<int> neighbors = graph.GetNeighbors(v);
            for (int i = 0; i < neighbors.Length; i++)
            {
                int u = neighbors[i];
                if (u > v && genes[u] == cv)
                {
                    conflicts++;
                }
            }
        }

        chromosome.ColorCount = nextColorId;
        chromosome.ConflictCount = conflicts;
        chromosome.Fitness = conflicts * ConflictPenalty + nextColorId;
    }

    private Chromosome SelectParent(Chromosome[] population)
    {
        int bestIdx = _random.Next(PopulationSize);
        int bestFitness = population[bestIdx].Fitness;

        for (int i = 1; i < TournamentSize; i++)
        {
            int candidateIdx = _random.Next(PopulationSize);
            int candidateFitness = population[candidateIdx].Fitness;
            if (candidateFitness < bestFitness)
            {
                bestIdx = candidateIdx;
                bestFitness = candidateFitness;
            }
        }

        return population[bestIdx];
    }

    /// <summary>
    /// Greedy Partition Crossover (GPX): поочерёдно выбирает самые крупные цветовые классы
    /// из обоих родителей, формируя независимые множества в потомке.
    /// </summary>
    private void Crossover(AdjacencyGraph graph, Chromosome parent1, Chromosome parent2, Chromosome child)
    {
        int n = graph.VertexCount;
        int[] p1 = parent1.Genes;
        int[] p2 = parent2.Genes;
        int[] childGenes = child.Genes;
        Array.Fill(childGenes, -1);

        int k1 = parent1.ColorCount > 0 ? parent1.ColorCount : GetMaxColor(p1) + 1;
        int k2 = parent2.ColorCount > 0 ? parent2.ColorCount : GetMaxColor(p2) + 1;

        var classes1 = new List<int>[k1];
        for (int c = 0; c < k1; c++) classes1[c] = new List<int>();
        for (int v = 0; v < n; v++) classes1[p1[v]].Add(v);

        var classes2 = new List<int>[k2];
        for (int c = 0; c < k2; c++) classes2[c] = new List<int>();
        for (int v = 0; v < n; v++) classes2[p2[v]].Add(v);

        bool[] assigned = new bool[n];
        int assignedCount = 0;
        int newColor = 0;
        int maxSteps = Math.Max(k1, k2);

        for (int step = 0; step < maxSteps && assignedCount < n; step++)
        {
            List<int>[] activeClasses = (step % 2 == 0) ? classes1 : classes2;
            List<int>[] otherClasses = (step % 2 == 0) ? classes2 : classes1;

            int bestClassIdx = -1;
            int bestSize = 0;

            for (int c = 0; c < activeClasses.Length; c++)
            {
                if (activeClasses[c].Count > bestSize)
                {
                    bestSize = activeClasses[c].Count;
                    bestClassIdx = c;
                }
            }

            if (bestClassIdx == -1 || bestSize == 0)
            {
                continue;
            }

            List<int> chosenVertices = activeClasses[bestClassIdx];
            for (int i = 0; i < chosenVertices.Count; i++)
            {
                int v = chosenVertices[i];
                if (!assigned[v])
                {
                    assigned[v] = true;
                    childGenes[v] = newColor;
                    assignedCount++;

                    // Удаляем вершину из второго родителя
                    int otherColor = (step % 2 == 0) ? p2[v] : p1[v];
                    otherClasses[otherColor].Remove(v);
                }
            }

            chosenVertices.Clear();
            newColor++;
        }

        // Оставшиеся неназначенные вершины докрашиваем жадно без конфликтов
        if (assignedCount < n)
        {
            bool[] usedColors = new bool[n + 1];
            for (int v = 0; v < n; v++)
            {
                if (assigned[v]) continue;

                ReadOnlySpan<int> neighbors = graph.GetNeighbors(v);
                int limit = Math.Min(newColor + 1, usedColors.Length);
                Array.Clear(usedColors, 0, limit);

                for (int i = 0; i < neighbors.Length; i++)
                {
                    int c = childGenes[neighbors[i]];
                    if (c >= 0 && c < usedColors.Length)
                    {
                        usedColors[c] = true;
                    }
                }

                int color = 0;
                while (usedColors[color]) color++;
                childGenes[v] = color;
                if (color >= newColor) newColor = color + 1;
            }
        }
    }

    /// <summary>
    /// Мутация: перекрашивание связной компоненты (цепи Кемпе) между двумя цветами
    /// с сохранением допустимости раскраски.
    /// </summary>
    private void Mutate(AdjacencyGraph graph, Chromosome chromosome)
    {
        int n = graph.VertexCount;
        int[] genes = chromosome.Genes;
        int k = GetMaxColor(genes) + 1;
        if (k < 2) return;

        int startVertex = _random.Next(n);
        int c1 = genes[startVertex];
        int c2 = _random.Next(k - 1);
        if (c2 >= c1) c2++;

        SwapKempeChain(graph, genes, startVertex, c1, c2);
    }

    /// <summary>
    /// Локальный поиск:
    /// 1) Попытка ликвидировать самый малочисленный цветовой класс через прямую перекраску или цепи Кемпе.
    /// 2) При наличии конфликтов — быстрый табу-поиск (TabuCol) для их устранения.
    /// </summary>
    private void LocalSearch(AdjacencyGraph graph, Chromosome chromosome, int maxTabuSteps)
    {
        int n = graph.VertexCount;
        int[] genes = chromosome.Genes;
        int k = GetMaxColor(genes) + 1;
        if (k <= 1) return;

        // Шаг 1: Попытка уменьшить число цветов на 1 за счёт ликвидации самого редкого цвета
        int[] colorCounts = new int[k];
        for (int v = 0; v < n; v++)
        {
            colorCounts[genes[v]]++;
        }

        int targetColor = 0;
        for (int c = 1; c < k; c++)
        {
            if (colorCounts[c] < colorCounts[targetColor])
            {
                targetColor = c;
            }
        }

        bool[] forbidden = new bool[k];
        for (int v = 0; v < n; v++)
        {
            if (genes[v] != targetColor) continue;

            Array.Clear(forbidden, 0, k);
            forbidden[targetColor] = true;

            ReadOnlySpan<int> neighbors = graph.GetNeighbors(v);
            for (int i = 0; i < neighbors.Length; i++)
            {
                forbidden[genes[neighbors[i]]] = true;
            }

            int freeColor = -1;
            for (int c = 0; c < k; c++)
            {
                if (!forbidden[c])
                {
                    freeColor = c;
                    break;
                }
            }

            if (freeColor != -1)
            {
                genes[v] = freeColor;
            }
            else if (k > 2)
            {
                // Пробуем освободить цвет для вершины v с помощью цепи Кемпе у одного из соседей
                int neighbor = neighbors[_random.Next(neighbors.Length)];
                int nc = genes[neighbor];
                int altColor = _random.Next(k - 1);
                if (altColor >= targetColor) altColor++;

                if (altColor != nc)
                {
                    SwapKempeChain(graph, genes, neighbor, nc, altColor);

                    // Повторно проверяем, освободился ли цвет nc для вершины v
                    bool stillBlocked = false;
                    for (int i = 0; i < neighbors.Length; i++)
                    {
                        if (genes[neighbors[i]] == nc)
                        {
                            stillBlocked = true;
                            break;
                        }
                    }

                    if (!stillBlocked)
                    {
                        genes[v] = nc;
                    }
                }
            }
        }

        // Пересчитываем актуальное число цветов после сжатия
        int newK = GetMaxColor(genes) + 1;

        // Шаг 2: Табу-поиск для разрешения конфликтов (если они присутствуют)
        RunTabuSearch(graph, genes, newK, maxTabuSteps);
    }

    private void RunTabuSearch(AdjacencyGraph graph, int[] genes, int k, int maxIterations)
    {
        int n = graph.VertexCount;
        // gamma[v * k + c] — количество соседей вершины v, окрашенных в цвет c
        int[] gamma = new int[n * k];
        int conflicts = 0;

        for (int v = 0; v < n; v++)
        {
            int cv = genes[v];
            ReadOnlySpan<int> neighbors = graph.GetNeighbors(v);
            for (int i = 0; i < neighbors.Length; i++)
            {
                int u = neighbors[i];
                int cu = genes[u];
                gamma[v * k + cu]++;
                if (u > v && cu == cv)
                {
                    conflicts++;
                }
            }
        }

        if (conflicts == 0) return;

        int[] tabuUntil = new int[n * k];
        int bestConflicts = conflicts;
        int[] bestGenes = (int[])genes.Clone();

        for (int iter = 1; iter <= maxIterations && conflicts > 0; iter++)
        {
            int bestVertex = -1;
            int bestColor = -1;
            int bestDelta = int.MaxValue;
            int tieCount = 0;

            for (int v = 0; v < n; v++)
            {
                int currentColor = genes[v];
                int currentVertexConflicts = gamma[v * k + currentColor];
                if (currentVertexConflicts == 0) continue;

                int rowOffset = v * k;
                for (int c = 0; c < k; c++)
                {
                    if (c == currentColor) continue;

                    int delta = gamma[rowOffset + c] - currentVertexConflicts;
                    bool isTabu = tabuUntil[rowOffset + c] >= iter;

                    // Критерий аспирации: разрешаем табу-ход, если он бьёт глобальный рекорд
                    if (isTabu && conflicts + delta >= bestConflicts)
                    {
                        continue;
                    }

                    if (delta < bestDelta)
                    {
                        bestDelta = delta;
                        bestVertex = v;
                        bestColor = c;
                        tieCount = 1;
                    }
                    else if (delta == bestDelta)
                    {
                        tieCount++;
                        if (_random.Next(tieCount) == 0)
                        {
                            bestVertex = v;
                            bestColor = c;
                        }
                    }
                }
            }

            if (bestVertex == -1) break;

            int oldColor = genes[bestVertex];
            genes[bestVertex] = bestColor;
            conflicts += bestDelta;

            // Динамический срок табу пропорционален числу конфликтов
            int tenure = conflicts + _random.Next(10) + 1;
            tabuUntil[bestVertex * k + oldColor] = iter + tenure;

            ReadOnlySpan<int> affectedNeighbors = graph.GetNeighbors(bestVertex);
            for (int i = 0; i < affectedNeighbors.Length; i++)
            {
                int u = affectedNeighbors[i];
                int uOffset = u * k;
                gamma[uOffset + oldColor]--;
                gamma[uOffset + bestColor]++;
            }

            if (conflicts < bestConflicts)
            {
                bestConflicts = conflicts;
                Array.Copy(genes, bestGenes, n);
            }
        }

        if (bestConflicts < conflicts)
        {
            Array.Copy(bestGenes, genes, n);
        }
    }

    private static void SwapKempeChain(AdjacencyGraph graph, int[] genes, int startVertex, int c1, int c2)
    {
        if (c1 == c2 || genes[startVertex] != c1) return;

        int n = graph.VertexCount;
        bool[] visited = new bool[n];
        var queue = new Queue<int>();

        visited[startVertex] = true;
        queue.Enqueue(startVertex);

        while (queue.Count > 0)
        {
            int v = queue.Dequeue();
            genes[v] = (genes[v] == c1) ? c2 : c1;

            ReadOnlySpan<int> neighbors = graph.GetNeighbors(v);
            for (int i = 0; i < neighbors.Length; i++)
            {
                int u = neighbors[i];
                if (!visited[u] && (genes[u] == c1 || genes[u] == c2))
                {
                    visited[u] = true;
                    queue.Enqueue(u);
                }
            }
        }
    }

    private static int GetMaxColor(int[] genes)
    {
        int max = 0;
        for (int i = 0; i < genes.Length; i++)
        {
            if (genes[i] > max) max = genes[i];
        }
        return max;
    }
}