using Avalonia;
using Avalonia.Media;

namespace PixelAssistant.UI;

/// <summary>Space Kickers' font, colours and panel shape, from its Theme.uss.</summary>
internal static class Look
{
    public static readonly FontFamily Font = new("avares://PixelAssistant/Assets/Rajdhani-Medium.ttf#Rajdhani");
    public static readonly IBrush Background = Brush.Parse("#0b1020");
    public static readonly IBrush Text = Brush.Parse("#f7faff");
    public static readonly IBrush Muted = Brush.Parse("#a8b8d6");
    public static readonly IBrush Blue = Brush.Parse("#73abff");
    public static readonly IBrush Amber = Brush.Parse("#f2b03d");
    private static readonly IBrush Border = Brush.Parse("#4d73c7");

    public static void DrawPanel(DrawingContext context, Rect r)
    {
        const double cut = 16, bracket = 34;
        context.DrawGeometry(Background, new Pen(Border, 1.5), Shape(true,
            new(r.Left + cut, r.Top), new(r.Right, r.Top), new(r.Right, r.Bottom - cut),
            new(r.Right - cut, r.Bottom), new(r.Left, r.Bottom), new(r.Left, r.Top + cut)));
        var amber = new Pen(Amber, 3);
        context.DrawGeometry(null, amber, Shape(false, new(r.Left, r.Top + bracket), new(r.Left, r.Top + cut),
            new(r.Left + cut, r.Top), new(r.Left + bracket, r.Top)));
        context.DrawGeometry(null, amber, Shape(false, new(r.Right, r.Bottom - bracket), new(r.Right, r.Bottom - cut),
            new(r.Right - cut, r.Bottom), new(r.Right - bracket, r.Bottom)));
    }

    private static Geometry Shape(bool closed, params Point[] points) => new PolylineGeometry(points, closed);
}
