using Stride.CommunityToolkit.Mathematics;
using Stride.CommunityToolkit.Rendering.Text;
using Stride.CommunityToolkit.Shapes;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Graphics;
using Stride.Graphics.Font;

namespace E03_2D_HUD;

/// <summary>
/// What a widget draws with: the shape batch, the text labels, the theme, the clock and the pointer.
/// Shapes go through one <see cref="ShapeBatch"/>. Text is a <see cref="WorldTextComponent"/> per
/// label, created the first time a widget draws it and hidden in any frame the widget does not.
/// </summary>
public sealed class HudCanvas
{
    /// <summary>The width of an ordinary line, in pixels.</summary>
    public const float Thin = 1.5f;

    /// <summary>The width of a line that matters, in pixels.</summary>
    public const float Thick = 2.5f;

    // A thin ring or a small dot is hard to hit: this many pixels outside a shape still count
    private const float PickSlack = 3f;

    // After a scheme change the widgets fade in one after another
    private const float BootStagger = 0.04f;
    private const float BootFade = 0.5f;

    private const int FontSize = 48;

    private readonly Scene _scene;
    private readonly Dictionary<HudFont, SpriteFont?> _fonts;
    private readonly Dictionary<HudId, Label> _labels = [];
    private readonly Dictionary<HudId, float> _animated = [];

    // ShapeBatch.Tag is an object. Box each distinct hit once and reuse it.
    private readonly Dictionary<HudHit, object> _tags = [];
    private readonly HudPointer _pointer = new();

    private HudHit? _hit;
    private bool _layoutChanged;
    private float _boot;
    private int _widget;
    private int _frame;

    public HudCanvas(Game game, Scene scene, ShapeBatch shapes, HudTheme theme)
    {
        _scene = scene;
        Shapes = shapes;
        // The whole cockpit fits the viewport. Keep pixel strokes fine even in a small, high-DPI window.
        Shapes.AutoScale = false;
        Theme = theme;

        _fonts = new()
        {
            [HudFont.Sans] = SystemFonts.LoadFirst(game.Services, SystemFonts.SansSerifCandidates, FontSize),
            [HudFont.Bold] = SystemFonts.LoadFirst(game.Services, SystemFonts.SansSerifCandidates, FontSize, FontStyle.Bold),
            [HudFont.Mono] = SystemFonts.LoadFirst(game.Services, SystemFonts.MonospaceCandidates, FontSize),
        };
    }

    public ShapeBatch Shapes { get; }

    public HudTheme Theme { get; private set; }

    /// <summary>The scheme-tinted texture behind each instrument.</summary>
    public PanelFinish Finish { get; set; }

    /// <summary>The ship's clock in seconds. It stops when the ship is frozen.</summary>
    public float Time { get; private set; }

    /// <summary>Whether to hold decorative motion at its current phase.</summary>
    public bool Quiet { get; set; }

    /// <summary>The time used for the finish, pulses and moving diagrams. It stops with either Q or Space.</summary>
    public float DecorationTime { get; private set; }

    /// <summary>The real time since the last frame, in seconds.</summary>
    public float Elapsed { get; private set; }

    /// <summary>The opacity of the widget being drawn, applied to every shape and label.</summary>
    public float Opacity { get; private set; } = 1f;

    public int LabelCount { get; private set; }

    public HudSkin Skin { get; private set; } = HudSkin.Classic;

    /// <summary>Releases pointer capture and discards the previous layout's pick for one update.</summary>
    public void InvalidateLayout()
    {
        _layoutChanged = true;
        _pointer.Cancel();
    }

    /// <summary>Changes the layout and restyles each label on its next use.</summary>
    /// <param name="skin">The layout and presentation to apply.</param>
    public void SetSkin(HudSkin skin)
    {
        if (Skin == skin) return;

        Skin = skin;
        InvalidateLayout();
    }

    /// <summary>Starts a frame: takes the clock and finds what is under the pointer.</summary>
    /// <param name="time">The ship's clock in seconds.</param>
    /// <param name="elapsed">The real time since the last frame, in seconds.</param>
    /// <param name="pointer">The pointer, from (0,0) top left to (1,1) bottom right.</param>
    public void Begin(float time, float elapsed, Vector2 pointer)
    {
        if (!Quiet) DecorationTime += time - Time;
        Time = time;
        Elapsed = elapsed;
        Opacity = 1f;

        _frame++;
        _widget = 0;
        _boot += elapsed;
        LabelCount = 0;

        // A pick is answered from the frame last drawn, with the shapes the widgets tagged
        _hit = !_layoutChanged && Shapes.TryPick(pointer, out var hit, PickSlack) ? hit.Tag as HudHit? : null;
        _layoutChanged = false;
    }

    /// <summary>Resolves one pick from the previous frame before the widgets draw.</summary>
    internal ShipCommand HandlePointer(bool clicked, bool down, Vector2? position) =>
        _pointer.Update(_hit, clicked, down, position);

    /// <summary>Tags the following shapes for hover feedback.</summary>
    /// <param name="id">The widget or part the shapes belong to.</param>
    public void Tag(HudId id) => Tag(new HudHit(id));

    internal void Tag(HudHit hit)
    {
        if (!_tags.TryGetValue(hit, out var tag)) _tags[hit] = tag = hit;

        Shapes.Tag = tag;
    }

    /// <summary>Stops tagging: the shapes drawn from here on are not the pointer's to find.</summary>
    public void Untag() => Shapes.Tag = null;

    /// <summary>Ends a frame: hides the labels no widget drew.</summary>
    public void End()
    {
        foreach (var label in _labels.Values)
        {
            if (label.Frame != _frame) label.Component.IsVisible = false;
        }

        Untag();
    }

    /// <summary>Changes the scheme and starts the fade-in again.</summary>
    public void Apply(HudTheme theme)
    {
        Theme = theme;

        _boot = Quiet ? float.MaxValue : 0f;
    }

    /// <summary>Called before each widget draws: sets its opacity from its place in the fade-in.</summary>
    public void NextWidget()
    {
        Opacity = Easing.CubicEaseOut(MathUtil.Clamp((_boot - _widget * BootStagger) / BootFade, 0f, 1f));

        _widget++;
    }

    /// <summary>A border and a flat fill, with everything else off.</summary>
    /// <param name="border">The outline's width, in pixels. 0 for none.</param>
    /// <param name="fillAlpha">The fill's opacity. 0 for an outline alone.</param>
    /// <param name="fill">The fill's colour, or <c>null</c> for the colour the shape is drawn with.</param>
    public void Style(float border, float fillAlpha, Color? fill = null) => Style(new HudStyle(border, fillAlpha, fill));

    /// <summary>Sets the whole of the batch's captured state at once, so no draw inherits a stale value.</summary>
    public void Style(HudStyle style)
    {
        // The rings and the arcs are strokes of the same width as the border, so one figure styles a widget
        Shapes.BorderWidth = style.Border;
        Shapes.StrokeWidth = style.Border;
        Shapes.Fill.Set(style.Fill, style.FillAlpha);
        Shapes.Glow.Set(style.Glow, style.GlowColour);
        Shapes.Glow.Additive = style.Additive;
        Shapes.Dash.Set(style.Dash, style.Gap, style.Phase);
        Shapes.Gradient.Color = style.GradientTo;
        Shapes.Gradient.Kind = style.GradientKind;
        Shapes.Gradient.Direction = style.GradientAlong ?? Vector2.UnitY;
        Shapes.Opacity = style.Opacity * Opacity;
        Shapes.Textured = style.Textured;
    }

    /// <summary>Draws a label: moves it, sets its string and its colour.</summary>
    /// <param name="id">The label's name. One name is one text component.</param>
    /// <param name="text">The string to show.</param>
    /// <param name="position">Where its anchor goes.</param>
    /// <param name="style">Font, size, anchor and glow.</param>
    /// <param name="colour">The text colour.</param>
    /// <param name="glow">The glow colour, or <c>null</c> for the theme's.</param>
    public void Text(HudId id, string text, Vector2 position, HudText style, Color colour, Color? glow = null)
    {
        style = Skin.Type(style);

        if (!_labels.TryGetValue(id, out var label))
        {
            label = CreateLabel(id, style);

            _labels[id] = label;
        }

        var component = label.Component;
        if (label.Frame != _frame) LabelCount++;

        var changed = label.Style != style;
        if (changed)
        {
            component.Font = _fonts[style.Font];
            component.Anchor = style.Anchor;
            component.GlowSize = style.Glow;
            label.Style = style;
        }

        if (changed || component.Text != text)
        {
            component.Text = text;
            component.Height = style.Height * (text.AsSpan().Count('\n') + 1);
        }

        component.IsVisible = true;
        component.TextColor = colour;
        component.GlowColor = glow ?? Theme.Glow;
        component.Opacity = Opacity;

        label.Entity.Transform.Position = new Vector3(position, 0f);
        label.Frame = _frame;
    }

    /// <summary>Whether the pointer is over the shape tagged with this id.</summary>
    public bool Hovers(HudId id) => _pointer.Hovered?.Id == id;

    /// <summary>Whether the pointer is over a panel or anything inside it.</summary>
    public bool HoversPanel(string name) => _pointer.Hovered?.Id.Name == name;

    /// <summary>A radar return and its row refer to the same contact.</summary>
    public bool HoversContact(int index) => index >= 0 && _pointer.Hovered?.Contact == index;

    /// <summary>
    /// A value that follows its target smoothly: call it every frame with where the value should
    /// be, and draw with what it returns. The target can change at any time.
    /// </summary>
    /// <param name="id">The value's name, such as a widget and the part "hover".</param>
    /// <param name="target">Where the value is heading.</param>
    /// <param name="rate">How fast it gets there. At 12 it covers most of the distance in a fifth of a second.</param>
    public float Animate(HudId id, float target, float rate = 12f)
    {
        var value = _animated.TryGetValue(id, out var current) ? MathUtil.ExpDecay(current, target, rate, Elapsed) : target;

        _animated[id] = value;

        return value;
    }

    private Label CreateLabel(HudId id, HudText style)
    {
        var component = new WorldTextComponent
        {
            Text = string.Empty,
            Height = style.Height,
            FontSize = FontSize,
            Font = _fonts[style.Font],
            Anchor = style.Anchor,
            Alignment = TextAlignment.Center,
            GlowSize = style.Glow,
            DepthTest = false,
        };

        var entity = new Entity($"{id.Name} {id.Part} {id.Index}") { component };

        entity.Scene = _scene;

        return new Label(entity, component) { Style = style };
    }

    /// <summary>A text component, the entity that positions it and the frame it was last drawn in.</summary>
    private sealed class Label(Entity entity, WorldTextComponent component)
    {
        internal Entity Entity { get; } = entity;

        internal WorldTextComponent Component { get; } = component;

        internal HudText Style { get; set; }

        internal int Frame { get; set; }
    }
}