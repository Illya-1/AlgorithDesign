namespace MetaheuristicAlgorithms.GA;

public readonly record struct ParameterTuneResult(
    int PassNumber,
    string ParameterAxis,
    string OperatorName,
    int BestColorCount,
    int ConflictCount,
    int GenerationsExecuted
);