using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using KLoud.App.ViewModels;

namespace KLoud.App.Behaviors;

/// <summary>App trascinata: nome processo + encoder da cui proviene (null se dal pool).</summary>
public sealed record AppDropInfo(string ProcessName, ChannelViewModel? Source);

/// <summary>
/// Drag &amp; drop delle app fra pool ed encoder, come nella versione Windows, tramite attached
/// properties: <c>App</c> rende trascinabile un elemento, <c>DropCommand</c> lo rende una
/// destinazione (il comando riceve un <see cref="AppDropInfo"/>); la destinazione sotto il
/// cursore che accetta l'app riceve la classe <c>dragover</c> (per lo stile).
/// Il trascinamento è interno alla finestra: una copia semitrasparente dell'elemento segue
/// il cursore e fuori dalle destinazioni il rilascio non ha effetto.
/// </summary>
public static class AppDragDrop
{
    private const double MinimumDragDistance = 4;
    private const string DragOverClass = "dragover";

    public static readonly AttachedProperty<AudioAppViewModel?> AppProperty =
        AvaloniaProperty.RegisterAttached<Control, AudioAppViewModel?>("App", typeof(AppDragDrop));

    /// <summary>Encoder a cui appartiene l'elemento trascinato (chip assegnati).</summary>
    public static readonly AttachedProperty<ChannelViewModel?> SourceChannelProperty =
        AvaloniaProperty.RegisterAttached<Control, ChannelViewModel?>("SourceChannel", typeof(AppDragDrop));

    public static readonly AttachedProperty<ICommand?> DropCommandProperty =
        AvaloniaProperty.RegisterAttached<Control, ICommand?>("DropCommand", typeof(AppDragDrop));

    private static Control? _pressed;
    private static Point _start;
    private static Point _grab;
    private static Drag? _drag;

    private sealed class Drag
    {
        public required Control Source { get; init; }
        public required TopLevel Root { get; init; }
        public required AppDropInfo Info { get; init; }
        public Border? Ghost { get; init; }
        public OverlayLayer? Layer { get; init; }
        public Control? Hovered { get; set; }
    }

    static AppDragDrop()
    {
        AppProperty.Changed.AddClassHandler<Control>((control, e) =>
        {
            if (e.OldValue != null || e.NewValue == null) return;
            control.AddHandler(InputElement.PointerPressedEvent, OnPressed, handledEventsToo: true);
            control.AddHandler(InputElement.PointerMovedEvent, OnMoved, handledEventsToo: true);
            control.AddHandler(InputElement.PointerReleasedEvent, OnReleased, handledEventsToo: true);
            control.AddHandler(InputElement.PointerCaptureLostEvent, OnCaptureLost, handledEventsToo: true);
        });
    }

    public static AudioAppViewModel? GetApp(Control c) => c.GetValue(AppProperty);

    public static void SetApp(Control c, AudioAppViewModel? value) => c.SetValue(AppProperty, value);

    public static ChannelViewModel? GetSourceChannel(Control c) => c.GetValue(SourceChannelProperty);

    public static void SetSourceChannel(Control c, ChannelViewModel? value) => c.SetValue(SourceChannelProperty, value);

    public static ICommand? GetDropCommand(Control c) => c.GetValue(DropCommandProperty);

    public static void SetDropCommand(Control c, ICommand? value) => c.SetValue(DropCommandProperty, value);

    private static void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control control || !e.GetCurrentPoint(control).Properties.IsLeftButtonPressed) return;
        // Il pulsante ✕ del chip non avvia il trascinamento.
        if (e.Source is Visual v && v.FindAncestorOfType<Button>(includeSelf: true) is { } button &&
            control.IsVisualAncestorOf(button)) return;
        if (TopLevel.GetTopLevel(control) is not { } root) return;

        _pressed = control;
        _start = e.GetPosition(root);
        _grab = e.GetPosition(control);
    }

    private static void OnMoved(object? sender, PointerEventArgs e)
    {
        if (_drag != null)
        {
            if (ReferenceEquals(sender, _drag.Source)) Track(e.GetPosition(_drag.Root));
            return;
        }
        if (_pressed == null || !ReferenceEquals(sender, _pressed)) return;
        if (!e.GetCurrentPoint(_pressed).Properties.IsLeftButtonPressed)
        {
            _pressed = null;
            return;
        }
        if (TopLevel.GetTopLevel(_pressed) is not { } root) return;
        var delta = e.GetPosition(root) - _start;
        if (Math.Abs(delta.X) < MinimumDragDistance && Math.Abs(delta.Y) < MinimumDragDistance) return;
        if (GetApp(_pressed) is not { } app) return;

        var source = _pressed;
        _pressed = null;
        e.Pointer.Capture(source);
        Begin(source, root, new AppDropInfo(app.ProcessName, GetSourceChannel(source)), e.GetPosition(root));
    }

    private static void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        _pressed = null;
        if (_drag == null || !ReferenceEquals(sender, _drag.Source)) return;
        var drag = _drag;
        Track(e.GetPosition(drag.Root));
        var target = drag.Hovered;
        End();
        e.Pointer.Capture(null);
        if (target != null && GetDropCommand(target) is { } command && command.CanExecute(drag.Info)) command.Execute(drag.Info);
        e.Handled = true;
    }

    private static void OnCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_drag != null && ReferenceEquals(sender, _drag.Source)) End();
    }

    private static void Begin(Control source, TopLevel root, AppDropInfo info, Point position)
    {
        var layer = OverlayLayer.GetOverlayLayer(source);
        Border? ghost = null;
        if (layer != null)
        {
            ghost = new Border
            {
                Width = source.Bounds.Width,
                Height = source.Bounds.Height,
                Background = new VisualBrush(source)
                {
                    Stretch = Stretch.None,
                    AlignmentX = AlignmentX.Left,
                    AlignmentY = AlignmentY.Top,
                },
                Opacity = 0.8,
                IsHitTestVisible = false,
            };
            layer.Children.Add(ghost);
        }
        _drag = new Drag { Source = source, Root = root, Info = info, Ghost = ghost, Layer = layer };
        Track(position);
    }

    private static void Track(Point position)
    {
        if (_drag == null) return;
        if (_drag.Ghost != null && _drag.Layer != null)
        {
            var p = _drag.Root.TranslatePoint(position, _drag.Layer) ?? position;
            Canvas.SetLeft(_drag.Ghost, p.X - _grab.X);
            Canvas.SetTop(_drag.Ghost, p.Y - _grab.Y);
        }

        var target = FindTarget(_drag.Root, position, _drag.Info);
        SetHovered(target);
        var cursor = new Cursor(target == null
            ? StandardCursorType.No
            : _drag.Info.Source != null ? StandardCursorType.DragMove : StandardCursorType.DragCopy);
        _drag.Source.Cursor = cursor;
    }

    private static Control? FindTarget(TopLevel root, Point position, AppDropInfo info)
    {
        if (root.InputHitTest(position) is not Visual hit) return null;
        foreach (var visual in hit.GetSelfAndVisualAncestors())
        {
            if (visual is Control c && GetDropCommand(c) is { } command)
            {
                return command.CanExecute(info) ? c : null;
            }
        }
        return null;
    }

    /// <summary>Al più una destinazione evidenziata alla volta.</summary>
    private static void SetHovered(Control? target)
    {
        if (_drag == null || ReferenceEquals(_drag.Hovered, target)) return;
        _drag.Hovered?.Classes.Set(DragOverClass, false);
        _drag.Hovered = target;
        target?.Classes.Set(DragOverClass, true);
    }

    private static void End()
    {
        var drag = _drag;
        if (drag == null) return;
        SetHovered(null);
        _drag = null;
        drag.Source.Cursor = new Cursor(StandardCursorType.Hand);
        if (drag.Ghost != null) drag.Layer?.Children.Remove(drag.Ghost);
    }
}
