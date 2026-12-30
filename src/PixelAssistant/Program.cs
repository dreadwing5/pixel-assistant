namespace PixelAssistant;

public static class Program
{
    public static int Main(string[] args)
    {
        if (args is ["--version"])
        {
            Console.WriteLine(typeof(Program).Assembly.GetName().Version!.ToString(3));
            return 0;
        }
        if (!Console.IsInputRedirected)
        {
            Console.Error.WriteLine("This is the engine of Pixel Assistant. The add-on in the top bar starts it.");
            return 2;
        }
        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "pixel-assistant");
        var output = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
        new Loop().Run(async () =>
        {
            using var engine = new Engine(data, output.WriteLine);
            await engine.RunAsync(Console.OpenStandardInput());
        });
        return 0;
    }
}
