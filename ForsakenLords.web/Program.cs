using Godot;
using Engine = twodog.Engine;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        Console.WriteLine("Forsaken Lords (web) starting...");

        Engine.RegisterWebPluginsInitializer(TwoDogWebBoot.PluginsInitializer());

        var engine = new Engine("ForsakenLords", args: args);
        try
        {
            engine.Start();
            GD.Print("Forsaken Lords 2dog WebAssembly running!");
            engine.Run();
        }
        catch
        {
            await engine.DisposeAsync();
            throw;
        }

        return 0;
    }
}
