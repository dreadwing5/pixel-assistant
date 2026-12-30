using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using PixelAssistant.Voice;

namespace PixelAssistant.UI;

/// <summary>Shows what is being said and done. Click it to start or stop talking; drag it to move it.</summary>
internal sealed class TalkWindow : Window
{
    private const double ClickDistance = 4;

    private readonly TextBlock mood = Line(24, Look.Amber);
    private readonly TextBlock user = Line(18, Look.Blue);
    private readonly TextBlock cat = Line(20, Look.Text);
    private readonly TextBlock job = Line(16, Look.Muted);
    private bool userDone = true, catDone = true;
    private PixelPoint pressedAt;

    public event Action? Clicked;

    public TalkWindow()
    {
        Title = "Pixel Assistant";
        (Width, SizeToContent) = (420, SizeToContent.Height);
        (WindowDecorations, CanResize, Topmost, Background) = (WindowDecorations.None, false, true, Brushes.Transparent);
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        FontFamily = Look.Font;
        Content = new Panel
        {
            Children =
            {
                new Frame(),
                new StackPanel { Margin = new Thickness(24, 18), Spacing = 6, Children = { mood, user, cat, job } },
            },
        };
        Show(Mood.Idle);
    }

    public void Show(Mood now) => mood.Text = now switch
    {
        Mood.Idle => "Click to talk",
        Mood.Waking => "Waking up",
        Mood.Listening => "Listening",
        Mood.Working => "Working",
        _ => "Talking",
    };

    public void Add(Speech speech)
    {
        var line = speech.ByUser ? user : cat;
        ref var done = ref speech.ByUser ? ref userDone : ref catDone;
        line.Text = speech.IsFinal || done ? speech.Text.Trim() : line.Text + speech.Text;
        done = speech.IsFinal;
    }

    public void ShowJob(string request, string? answer) => job.Text = answer ?? $"Claude: {request}";

    public void ShowProblem(string text) => cat.Text = text;

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        pressedAt = Position;
        // NOTE: This returns when the drag ends, and Windows then sends no release for the button.
        BeginMoveDrag(e);
        var moved = Position - pressedAt;
        if (Math.Abs(moved.X) < ClickDistance && Math.Abs(moved.Y) < ClickDistance) Clicked?.Invoke();
    }

    private static TextBlock Line(double size, IBrush colour) =>
        new() { FontSize = size, Foreground = colour, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };

    private sealed class Frame : Control
    {
        public override void Render(DrawingContext context) => Look.DrawPanel(context, new Rect(Bounds.Size).Deflate(2));
    }
}
