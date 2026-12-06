namespace MetaheuristicAlgorithms.ACO.Gemini;

public sealed record GeminiAcoConfig(
    double Alpha = 4.0,
    double Beta = 2.0,
    double Rho = 0.3,
    int AntCount = 45,
    int WildAntCount = 10,
    int? Seed = null
)
{
    public static GeminiAcoConfig Default => new();
}