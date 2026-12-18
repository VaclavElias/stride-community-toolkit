using Stride.Core.Mathematics;

namespace E03_2D_HUD;

/// <summary>The pattern of a panel's glass. The values are what the shader reads.</summary>
public enum GlassPattern
{
    /// <summary>Two dark pixel rows in every four.</summary>
    Lines,

    /// <summary>Five-pixel squares, each at one of five opacities.</summary>
    Squares,

    /// <summary>A field of fine dots.</summary>
    Dots,

    /// <summary>A hexagonal mesh.</summary>
    Hexagons,
}

/// <summary>
/// The frame every panel shares: a chamfered outline over the ground colour, the glass shader over
/// that, and an optional header with a title. The frame brightens while the pointer is over the
/// panel or anything inside it.
/// </summary>
public static class HudPanel
{
    /// <summary>The height of the header strip.</summary>
    public const float Header = 0.6f;

    /// <summary>How much is cut off each corner.</summary>
    public const float Cut = 0.22f;

    /// <summary>The space between the frame and what is inside it.</summary>
    public const float Margin = 0.3f;

    /// <summary>Draws a panel's frame and header.</summary>
    /// <param name="canvas">The canvas to draw on.</param>
    /// <param name="bounds">The whole panel.</param>
    /// <param name="name">The widget's name: the panel's tag for the pointer.</param>
    /// <param name="title">The title in the header, or <c>null</c> for a panel without a header.</param>
    /// <param name="detail">A short figure at the right of the header, such as a range.</param>
    /// <returns>The rectangle inside the frame and under the header: where the content goes.</returns>
    public static HudRect Panel(this HudCanvas canvas, HudRect bounds, string name, string? title = null, string? detail = null)
    {
        var theme = canvas.Theme;
        var accent = theme.For(HudRole.Frame);
        var hover = canvas.Animate(new(name, "hover"), canvas.HoversPanel(name) ? 1f : 0f);

        if (canvas.Skin.Panels != PanelStyle.Chamfered) return InstrumentPanel(canvas, bounds, name, title, detail, accent, hover);

        // The body, tagged so the pointer finds the panel
        canvas.Style(new HudStyle(HudCanvas.Thin + 0.6f * hover, 0.62f, theme.Ground) { Glow = 3f * hover, GlowColour = theme.Glow, Additive = true });
        canvas.Tag(name);
        canvas.ChamferedPanel(bounds.Center, bounds.Size, Cut, accent.WithAlpha(0.55f + 0.45f * hover));
        canvas.Untag();

        // The glass over it: the batch's fill source, tinted by the accent. Squares cover less of
        // the panel than lines, so they are drawn stronger.
        canvas.Style(new HudStyle(0f, canvas.Glass switch { GlassPattern.Squares => 0.16f, GlassPattern.Lines => 0.115f, _ => 0.05f }, accent) { Textured = true });
        canvas.ChamferedPanel(bounds.Center, bounds.Size - new Vector2(0.08f), Cut, accent);

        if (title is null) return bounds.Inset(Margin);

        var header = bounds.TakeTop(Header).Inset(Margin, 0f);
        var middle = header.Center.Y - 0.04f;

        // A tab, the title, a rule under them and three ticks at the far end
        canvas.Style(0f, 1f, accent);
        canvas.Box(new Vector2(header.Left + 0.05f, middle), new Vector2(0.1f, 0.3f), accent);
        canvas.Text(new(name, "title"), title, new Vector2(header.Left + 0.28f, middle), HudText.Title, accent);

        canvas.Style(HudCanvas.Thin, 0f);
        canvas.Line(new Vector2(header.Left, header.Bottom), new Vector2(header.Right, header.Bottom), HudCanvas.Thin, theme.Dim(HudRole.Frame));

        if (detail is not null)
        {
            canvas.Text(new(name, "detail"), detail, new Vector2(header.Right, middle), HudText.Small.Right, theme.Text.WithAlpha(0.7f));
        }
        else
        {
            for (var i = 0; i < 3; i++)
            {
                canvas.Style(0f, 0.6f, accent);
                canvas.Box(new Vector2(header.Right - 0.08f - i * 0.2f, middle), new Vector2(0.1f, 0.1f), accent);
            }
        }

        return bounds.DropTop(Header).Inset(Margin, Margin * 0.6f);
    }

    private static HudRect InstrumentPanel(HudCanvas canvas, HudRect bounds, string name, string? title, string? detail, Color accent, float hover)
    {
        var theme = canvas.Theme;
        const float Inset = 0.24f;
        const float Strip = 0.69f;
        var vector = canvas.Skin.Panels == PanelStyle.Open;

        canvas.Style(new HudStyle(vector ? 0f : 1f, vector ? 0.21f : 0.42f, theme.Ground) { Glow = 3f * hover, GlowColour = accent });
        canvas.Tag(name);
        canvas.ChamferedPanel(bounds.Center, bounds.Size, 0.32f, accent.WithAlpha(0.48f + 0.48f * hover));
        canvas.Untag();

        canvas.Style(new HudStyle(0f, canvas.Glass switch
        {
            GlassPattern.Lines => 0.023f,
            GlassPattern.Squares => 0.045f,
            GlassPattern.Dots => 0.043f,
            _ => 0.018f,
        }, accent) { Textured = true });
        canvas.ChamferedPanel(bounds.Center, bounds.Size - new Vector2(0.04f), 0.3f, accent);
        if (vector) return DrawVectorHeader(canvas, bounds, name, title, detail, accent);

        canvas.Style(new HudStyle(1f, 0f) { Glow = 3f, GlowColour = theme.Glow, Additive = true });
        canvas.Line(bounds.At(0.07f, 1f), bounds.At(0.22f, 1f), 1.6f, accent);
        canvas.Line(bounds.At(0.8f, 0f), bounds.At(0.93f, 0f), 1f, accent.WithAlpha(0.7f));

        if (title is null) return bounds.Inset(Inset);

        var header = bounds.TakeTop(Strip);
        var tab = MathF.Max(2.55f, title.Length * 0.24f + 0.8f);
        canvas.Style(1f, 0f);
        ReadOnlySpan<Vector2> rule = [header.At(0f, 0f), new(header.Left + tab, header.Bottom), new(header.Left + tab + Strip, header.Top)];
        canvas.Shapes.DrawPixelPolyline(rule, 1f, accent.WithAlpha(0.75f));
        canvas.Line(rule[1], header.At(1f, 0f), 1f, theme.Dim(HudRole.Frame));
        canvas.Text(new(name, "title"), title, new Vector2(header.Left + 0.36f, header.Center.Y), HudText.Title, theme.Text);
        if (detail is not null)
        {
            canvas.Text(new(name, "detail"), detail, new Vector2(header.Right - 0.3f, header.Center.Y), HudText.Small.Right, accent);
        }

        return bounds.DropTop(Strip).Inset(Inset, 0.16f);
    }

    private static HudRect DrawVectorHeader(HudCanvas canvas, HudRect bounds, string name, string? title, string? detail, Color accent)
    {
        canvas.Style(1f, 0f);
        canvas.Line(bounds.At(0f, 1f), bounds.At(1f, 1f), 1f, accent.WithAlpha(0.64f));
        canvas.Bracket(bounds.At(0f, 1f), new Vector2(-0.33f, 0.33f), 2f, accent);
        canvas.Bracket(bounds.At(1f, 0f), new Vector2(0.33f, -0.33f), 2f, accent);
        if (title is null) return bounds.Inset(0.24f);

        var line = bounds.TakeTop(0.69f).Inset(0.24f, 0f);
        canvas.Text(new(name, "title"), title, line.At(0f, 0.5f), HudText.Title, canvas.Theme.Text);
        if (detail is not null) canvas.Text(new(name, "detail"), detail, line.At(1f, 0.5f), HudText.Small.Right, accent);
        canvas.Line(line.At(0f, 0f), line.At(1f, 0f), 1f, canvas.Theme.Dim(HudRole.Frame));
        return bounds.DropTop(0.69f).Inset(0.24f, 0.16f);
    }
}