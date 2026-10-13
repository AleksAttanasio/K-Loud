using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using KLoud.App.ViewModels;

namespace KLoud.App.Behaviors;

/// <summary>App trascinata: nome processo + encoder da cui proviene (null se dal pool).</summary>
public sealed record AppDropInfo(string ProcessName, ChannelViewModel? Source);

/// <summary>
/// Drag &amp; drop delle app fra pool ed encoder tramite attached properties:
/// <c>App</c> rende trascinabile un elemento, <c>DropCommand</c> lo rende una
/// destinazione (il comando riceve un <see cref="AppDropInfo"/>), <c>IsDragOver</c>
/// è true mentre un'app accettabile passa sopra la destinazione (per lo stile).
/// </summary>
public static class AppDragDrop
{
    private const string Format = "KLoud.AppDropInfo";

    private static Point _start;
    private static bool _pressed;
    private static DependencyObject? _hovered;

    // --- Sorgente ------------------------------------------------------------

    public static readonly DependencyProperty AppProperty = DependencyProperty.RegisterAttached(
        "App", typeof(AudioAppViewModel), typeof(AppDragDrop), new PropertyMetadata(null, OnAppChanged));

    public static AudioAppViewModel? GetApp(DependencyObject d) => (AudioAppViewModel?)d.GetValue(AppProperty);

    public static void SetApp(DependencyObject d, AudioAppViewModel? value) => d.SetValue(AppProperty, value);

    /// <summary>Encoder a cui appartiene l'elemento trascinato (chip assegnati).</summary>
    public static readonly DependencyProperty SourceChannelProperty = DependencyProperty.RegisterAttached(
        "SourceChannel", typeof(ChannelViewModel), typeof(AppDragDrop), new PropertyMetadata(null));

    public static ChannelViewModel? GetSourceChannel(DependencyObject d) => (ChannelViewModel?)d.GetValue(SourceChannelProperty);

    public static void SetSourceChannel(DependencyObject d, ChannelViewModel? value) => d.SetValue(SourceChannelProperty, value);

    // --- Destinazione --------------------------------------------------------

    public static readonly DependencyProperty DropCommandProperty = DependencyProperty.RegisterAttached(
        "DropCommand", typeof(ICommand), typeof(AppDragDrop), new PropertyMetadata(null, OnDropCommandChanged));

    public static ICommand? GetDropCommand(DependencyObject d) => (ICommand?)d.GetValue(DropCommandProperty);

    public static void SetDropCommand(DependencyObject d, ICommand? value) => d.SetValue(DropCommandProperty, value);

    public static readonly DependencyProperty IsDragOverProperty = DependencyProperty.RegisterAttached(
        "IsDragOver", typeof(bool), typeof(AppDragDrop), new PropertyMetadata(false));

    public static bool GetIsDragOver(DependencyObject d) => (bool)d.GetValue(IsDragOverProperty);

    public static void SetIsDragOver(DependencyObject d, bool value) => d.SetValue(IsDragOverProperty, value);

    private static void OnAppChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement el || e.OldValue != null) return;
        el.PreviewMouseLeftButtonDown += (_, args) =>
        {
            _start = args.GetPosition(null);
            _pressed = true;
        };
        el.PreviewMouseLeftButtonUp += (_, _) => _pressed = false;
        el.PreviewMouseMove += OnSourceMouseMove;
    }

    private static void OnSourceMouseMove(object sender, MouseEventArgs e)
    {
        if (!_pressed || e.LeftButton != MouseButtonState.Pressed || sender is not FrameworkElement el) return;
        var delta = e.GetPosition(null) - _start;
        if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        if (GetApp(el) is not { } app) return;

        _pressed = false;
        var info = new AppDropInfo(app.ProcessName, GetSourceChannel(el));
        var window = Window.GetWindow(el);
        var layer = window?.Content is Visual root ? AdornerLayer.GetAdornerLayer(root) : null;
        var ghost = layer != null && window!.Content is UIElement adorned ? new GhostAdorner(adorned, el, e.GetPosition(el)) : null;

        void Track(object s, DragEventArgs a) => ghost?.MoveTo(a.GetPosition(ghost.AdornedElement));

        if (ghost != null)
        {
            layer!.Add(ghost);
            window!.PreviewDragOver += Track;
        }
        try
        {
            DragDrop.DoDragDrop(el, new DataObject(Format, info), DragDropEffects.Copy | DragDropEffects.Move);
        }
        finally
        {
            // Con Esc o rilascio fuori dalla finestra DragLeave può non arrivare.
            SetHovered(null);
            if (ghost != null)
            {
                window!.PreviewDragOver -= Track;
                layer!.Remove(ghost);
            }
        }
        e.Handled = true;
    }

    private static void OnDropCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement el || e.OldValue != null) return;
        el.AllowDrop = true;
        el.DragEnter += OnDragOver;
        el.DragOver += OnDragOver;
        el.DragLeave += OnDragLeave;
        el.Drop += OnDrop;
    }

    private static bool TryGet(object sender, DragEventArgs e, out AppDropInfo info, out ICommand command)
    {
        info = null!;
        command = null!;
        if (sender is not DependencyObject d || GetDropCommand(d) is not { } cmd) return false;
        if (e.Data.GetData(Format) is not AppDropInfo data || !cmd.CanExecute(data)) return false;
        info = data;
        command = cmd;
        return true;
    }

    private static void OnDragOver(object sender, DragEventArgs e)
    {
        var ok = TryGet(sender, e, out var info, out _);
        e.Effects = !ok ? DragDropEffects.None : info.Source != null ? DragDropEffects.Move : DragDropEffects.Copy;
        SetHovered(ok ? (DependencyObject)sender : null);
        e.Handled = true;
    }

    private static void OnDragLeave(object sender, DragEventArgs e)
    {
        // DragLeave arriva anche passando sopra un elemento figlio: si ignora se il cursore è ancora dentro.
        if (sender is FrameworkElement el)
        {
            var p = e.GetPosition(el);
            if (p.X >= 0 && p.Y >= 0 && p.X < el.ActualWidth && p.Y < el.ActualHeight) return;
        }
        if (_hovered == sender) SetHovered(null);
    }

    /// <summary>Al più una destinazione evidenziata alla volta.</summary>
    private static void SetHovered(DependencyObject? target)
    {
        if (_hovered == target) return;
        if (_hovered != null) SetIsDragOver(_hovered, false);
        _hovered = target;
        if (target != null) SetIsDragOver(target, true);
    }

    private static void OnDrop(object sender, DragEventArgs e)
    {
        SetHovered(null);
        if (TryGet(sender, e, out var info, out var command)) command.Execute(info);
        e.Handled = true;
    }

    /// <summary>Copia semitrasparente dell'elemento che segue il cursore.</summary>
    private sealed class GhostAdorner : Adorner
    {
        private readonly VisualBrush _brush;
        private readonly Size _size;
        private readonly Point _offset;
        private Point _position;

        public GhostAdorner(UIElement adorned, FrameworkElement source, Point grab) : base(adorned)
        {
            _brush = new VisualBrush(source) { Opacity = 0.8, Stretch = Stretch.None };
            _size = new Size(source.ActualWidth, source.ActualHeight);
            _offset = grab;
            _position = new Point(-10000, -10000);
            IsHitTestVisible = false;
        }

        public void MoveTo(Point p)
        {
            _position = p;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc) =>
            dc.DrawRectangle(_brush, null, new Rect(new Point(_position.X - _offset.X, _position.Y - _offset.Y), _size));
    }
}
