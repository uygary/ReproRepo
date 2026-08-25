using System;
using System.Threading.Tasks;
using VulkanLargeTextures.Core;

internal class Program
{
    /// <summary>
    /// The main entry point for the application. 
    /// This creates an instance of your game and calls the Run() method 
    /// </summary>
    /// <param name="args">Command-line arguments passed to the application.</param>
    private static void Main(string[] args)
    {
        // Catch exceptions on the main thread
        AppDomain.CurrentDomain.UnhandledException += (sender, exArgs) =>
        {
            var ex = exArgs.ExceptionObject as Exception;
            Console.WriteLine($"Unhandled Exception from sender: {sender}\nException: {ex.Message}\n{ex.StackTrace}");
        };

        // Catch exceptions from background tasks/threads
        TaskScheduler.UnobservedTaskException += (sender, exArgs) =>
        {
            Console.WriteLine($@"Unobserved Task Exception from sender: {sender}
Exception: {exArgs.Exception.Message}
{exArgs.Exception.StackTrace}");
            exArgs.SetObserved();
        };
        using var game = new VulkanLargeTexturesGame();
        game.Run();
    }
}