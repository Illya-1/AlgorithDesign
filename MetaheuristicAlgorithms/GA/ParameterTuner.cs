using MetaheuristicAlgorithms.GA.Operators.Crossovers;
using MetaheuristicAlgorithms.GA.Operators.Mutations;
using MetaheuristicAlgorithms.GA.Operators.Searches;
using MetaheuristicAlgorithms.GA.Operators.Selections;

namespace MetaheuristicAlgorithms.GA;

public class ParameterTuner
{
    private readonly ISelectionOperator _selection;
    private readonly IReadOnlyList<ICrossoverOperator> _crossovers;
    private readonly IReadOnlyList<IMutationOperator> _mutations;
    private readonly IReadOnlyList<ILocalSearchOperator> _localSearches;

    private List<ParameterTuneResult> _results;
    
    private ICrossoverOperator _bestCrossover;
    private IMutationOperator _bestMutation;
    private ILocalSearchOperator _bestLocalSearch;

    private Chromosome? _bestChromosome;

    public ParameterTuner(ISelectionOperator selection, IReadOnlyList<ICrossoverOperator> crossovers, IReadOnlyList<IMutationOperator> mutations, IReadOnlyList<ILocalSearchOperator> localSearches)
    {
        if (crossovers.Count == 0 || mutations.Count == 0 || localSearches.Count == 0)
        {
            throw new ArgumentException("Operator collections must not be empty.");
        }
        
        _selection = selection;
        _crossovers = crossovers;
        _mutations = mutations;
        _localSearches = localSearches;
    }

    public ParameterTuneResult[] Tune(
        AdjacencyGraph graph,
        GaConfig config
    )
    {
        _results = new();
        _bestCrossover = _crossovers[0];
        _bestMutation = _mutations[0];
        _bestLocalSearch = _localSearches[0];
        _bestChromosome = null;

        Chromosome? previousChromosome;
        int pass = 0;
        do
        {
            previousChromosome = _bestChromosome;
            CoordinateDescent(graph, config, pass);
            pass++;
        } while (previousChromosome != _bestChromosome);
        
        return _results.ToArray();
    }

    private void CoordinateDescent(
        AdjacencyGraph graph,
        GaConfig config,
        int pass
    )
    {
        foreach (var crossover in _crossovers)
        {
            var solver = new GaSolver(config, _selection, crossover, _bestMutation, _bestLocalSearch);
            var chromosome = solver.Solve(graph);
            if (_bestChromosome == null)
            {
                _bestChromosome = chromosome;
                _bestCrossover = crossover;
            }
            else if (chromosome.Fitness < _bestChromosome.Fitness)
            {
                _bestChromosome = chromosome;
                _bestCrossover = crossover;
            }
            _results.Add(
                new ParameterTuneResult(
                    pass, 
                    "Crossover", 
                    crossover.Name, 
                    chromosome.ColorCount, 
                    chromosome.ConflictCount, 
                    solver.GenerationsExecuted
                )
            ); 
        }
        
        foreach (var mutation in _mutations)
        {
            var solver = new GaSolver(config, _selection, _bestCrossover, mutation, _bestLocalSearch);
            var chromosome = solver.Solve(graph);
            if (chromosome.Fitness < _bestChromosome!.Fitness)
            {
                _bestChromosome = chromosome;
                _bestMutation = mutation;
            }

            _results.Add(
                new ParameterTuneResult(
                    pass, 
                    "Mutation", 
                    mutation.Name, 
                    chromosome.ColorCount, 
                    chromosome.ConflictCount, 
                    solver.GenerationsExecuted
                )
            );
        }
        
        foreach (var localSearch in _localSearches)
        {
            var solver = new GaSolver(config, _selection, _bestCrossover, _bestMutation, localSearch);
            var chromosome = solver.Solve(graph);
            if (chromosome.Fitness < _bestChromosome!.Fitness)
            {
                _bestChromosome = chromosome;
                _bestLocalSearch = localSearch;
            }

            _results.Add(
                new ParameterTuneResult(pass, 
                    "Local Search",
                    localSearch.Name, 
                    chromosome.ColorCount, 
                    chromosome.ConflictCount, 
                    solver.GenerationsExecuted
                )
            );
        }
    }
}