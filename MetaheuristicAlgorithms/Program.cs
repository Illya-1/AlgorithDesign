using MetaheuristicAlgorithms.ACO;
using MetaheuristicAlgorithms.ACO.Gemini;
using MetaheuristicAlgorithms.GA;
using MetaheuristicAlgorithms.GA.Gemini;

namespace MetaheuristicAlgorithms;

static class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("Hello, World!");
        var acoGraph = GraphAcoGenerator.CreateGraph(250, 1, 40, 42);
        var gaGraph = GraphGaGenerator.CreateGraph(300, 2, 30, 42);
        
        // AcoRunner.RunAco(false, graph);
        // GeminiRunner.Run(graph);
        
        GaRunner.RunGa(false, gaGraph);
        GeminiGaSolver.RunGa(gaGraph);
    }
}