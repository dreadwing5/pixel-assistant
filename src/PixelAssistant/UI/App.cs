using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace PixelAssistant.UI;

internal sealed class App(Func<Conversation> open, string? log, bool startNow) : Application
{
    public override void Initialize()
    {
        RequestedThemeVariant = ThemeVariant.Dark;
        Styles.Add(new FluentTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop) return;
        var conversation = open();
        var window = new TalkWindow();
        desktop.MainWindow = window;
        conversation.MoodChanged += window.Show;
        conversation.JobChanged += window.ShowJob;
        conversation.Failed += window.ShowProblem;
        conversation.Heard += window.Add;
        window.Clicked += () => _ = conversation.StartOrStopAsync();
        var quit = new MenuItem { Header = "Quit" };
        quit.Click += (_, _) => window.Close();
        window.ContextMenu = new ContextMenu { Items = { quit } };
        desktop.Exit += (_, _) => conversation.Dispose();
        if (log is not null) Log(conversation, log);
        if (startNow) window.Opened += (_, _) => Dispatcher.UIThread.Post(() => _ = conversation.StartOrStopAsync());
        base.OnFrameworkInitializationCompleted();
    }

    private static void Log(Conversation conversation, string path)
    {
        var clock = Stopwatch.StartNew();
        File.WriteAllText(path, "");
        void Write(string text) => File.AppendAllText(path, $"{clock.Elapsed.TotalSeconds:0.0} {text}{Environment.NewLine}");
        conversation.MoodChanged += mood => Write($"[{mood}]");
        conversation.Heard += speech =>
        {
            if (speech.IsFinal) Write($"{(speech.ByUser ? "User" : "Cat")}: {speech.Text}");
        };
        conversation.JobChanged += (job, answer) => Write(answer is null ? $"Job: {job}" : $"Answer: {answer}");
        conversation.Failed += problem => Write($"Problem: {problem}");
    }
}
