using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using StretcherUI.Models.Protocol;

namespace StretcherUI.Views.Components.Editor;

/// <summary>
///     Hosts a LiveCharts2 <c>CartesianChart</c> that plots a <see cref="Protocol" />'s
///     stretch-over-time polyline, with x-axis zoom/pan, value tooltips on hover, and
///     animated transitions when the bound <see cref="Points" /> list changes. Falls back
///     to a centered placeholder when no protocol is loaded or the loaded one is empty.
/// </summary>
public partial class ProtocolGraphControl : UserControl
{
    /// <summary>
    ///     Avalonia <see cref="StyledProperty{T}" /> backing <see cref="Points" />. A change
    ///     triggers <see cref="UpdateChart" /> via the subscription set up in the constructor.
    /// </summary>
    public static readonly StyledProperty<IReadOnlyList<TimelinePoint>?> PointsProperty =
        AvaloniaProperty.Register<ProtocolGraphControl, IReadOnlyList<TimelinePoint>?>(nameof(Points));

    /// <summary>
    ///     Builds the control and paints the initial placeholder/chart state. Subsequent
    ///     repaints are driven by <see cref="OnPropertyChanged" /> when <see cref="Points" />
    ///     changes.
    /// </summary>
    public ProtocolGraphControl()
    {
        InitializeComponent();
        UpdateChart();
    }

    /// <summary>
    ///     Timeline points rendered by the chart. <c>null</c> shows the "No protocol selected"
    ///     placeholder; an empty list shows "Protocol has no steps"; any list with &gt;= 2
    ///     points is plotted as a line series with linear segments.
    /// </summary>
    public IReadOnlyList<TimelinePoint>? Points
    {
        get => GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    /// <summary>
    ///     Avalonia hook invoked on every styled-property change. Filters for
    ///     <see cref="PointsProperty" /> and rebuilds the chart when it changes.
    /// </summary>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PointsProperty)
            UpdateChart();
    }

    /// <summary>
    ///     Reconciles the chart's series, axes, and visibility with the current
    ///     <see cref="Points" /> value. Called whenever the bound list changes.
    /// </summary>
    private void UpdateChart()
    {
        var points = Points;

        if (points is null)
        {
            ShowPlaceholder("No protocol selected");
            return;
        }

        if (points.Count < 2)
        {
            ShowPlaceholder("Protocol has no steps");
            return;
        }

        PlaceholderOverlay.IsVisible = false;
        Chart.Opacity = 1;

        var primary = GetColor("PrimaryText", SKColors.White);
        var border = GetColor("Border", SKColors.Gray);
        var secondary = GetColor("SecondaryText", SKColors.LightGray);

        Chart.Series =
        [
            new LineSeries<ObservablePoint>
            {
                Values = points.Select(p => new ObservablePoint(p.TimeMs, p.Amount)).ToArray(),
                Stroke = new SolidColorPaint(primary, 2),
                Fill = null,
                GeometryFill = new SolidColorPaint(primary),
                GeometryStroke = new SolidColorPaint(primary, 2),
                GeometrySize = 6,
                LineSmoothness = 0,
                Name = "Stretch"
            }
        ];

        var xAxis = new Axis
        {
            Labeler = value => value < 1000 ? $"{value:0} ms" : $"{value / 1000:0.#} s",
            LabelsPaint = new SolidColorPaint(secondary),
            TextSize = 11,
            SeparatorsPaint = new SolidColorPaint(border) { StrokeThickness = 1 }
        };

        var yAxis = new Axis
        {
            Labeler = value => $"{value:0.#} %",
            LabelsPaint = new SolidColorPaint(secondary),
            TextSize = 11,
            SeparatorsPaint = new SolidColorPaint(border) { StrokeThickness = 1 }
        };

        Chart.XAxes = [xAxis];
        Chart.YAxes = [yAxis];

        // Fit Y to the full data range initially, then keep it fitted to the visible
        // X window on every zoom/pan. Without this, LiveCharts' auto-scaler collapses
        // the Y axis when the visible subset shares one stretch amount (zero range).
        ApplyYLimitsForVisibleRange(xAxis, yAxis, points);
        xAxis.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(Axis.MinLimit) or nameof(Axis.MaxLimit))
                ApplyYLimitsForVisibleRange(xAxis, yAxis, points);
        };
    }

    /// <summary>
    ///     Computes Y-axis bounds from the segments overlapping the X axis' current visible
    ///     range and assigns them to <paramref name="yAxis" />. Falls back to the full data
    ///     range when no X zoom is active. Enforces a minimum span and adds 10 % padding so
    ///     a flat (constant-amount) visible segment stays centered and visible.
    /// </summary>
    private static void ApplyYLimitsForVisibleRange(
        Axis xAxis,
        Axis yAxis,
        IReadOnlyList<TimelinePoint> points)
    {
        var xMin = xAxis.MinLimit ?? double.NegativeInfinity;
        var xMax = xAxis.MaxLimit ?? double.PositiveInfinity;

        var minA = double.PositiveInfinity;
        var maxA = double.NegativeInfinity;
        for (var i = 0; i < points.Count - 1; i++)
        {
            var a = points[i];
            var b = points[i + 1];
            if (a.TimeMs > xMax || b.TimeMs < xMin) continue;
            if (a.Amount < minA) minA = a.Amount;
            if (a.Amount > maxA) maxA = a.Amount;
            if (b.Amount < minA) minA = b.Amount;
            if (b.Amount > maxA) maxA = b.Amount;
        }

        if (double.IsPositiveInfinity(minA)) return;

        const double minSpan = 10.0;
        const double paddingRatio = 0.1;
        var span = maxA - minA;
        if (span < minSpan)
        {
            var center = (minA + maxA) / 2.0;
            minA = center - minSpan / 2.0;
            maxA = center + minSpan / 2.0;
            span = minSpan;
        }
        var padding = span * paddingRatio;
        yAxis.MinLimit = minA - padding;
        yAxis.MaxLimit = maxA + padding;
    }

    /// <summary>
    ///     Shows <paramref name="message" /> centered over the chart. The chart control
    ///     itself stays in the layout tree so it receives measure/arrange passes even while
    ///     hidden — flipping its <c>IsVisible</c> the first time data arrives leaves
    ///     LiveCharts without a valid render size and the graph fails to appear on the
    ///     first selection. The chart is hidden via <c>Opacity</c> rather than relying on
    ///     the opaque overlay alone: when an ancestor has a render <c>Effect</c> (e.g. the
    ///     home tab's blur while an overlay is open), the chart's Skia canvas is composited
    ///     without respecting sibling z-order and would bleed through the overlay.
    /// </summary>
    /// <param name="message">Text to display instead of the graph.</param>
    private void ShowPlaceholder(string message)
    {
        PlaceholderOverlay.IsVisible = true;
        Chart.Opacity = 0;
        Placeholder.Text = message;
    }

    /// <summary>
    ///     Resolves a themed <see cref="ISolidColorBrush" /> resource by key and converts it
    ///     to a <see cref="SKColor" /> for LiveCharts' SkiaSharp-based painting. Falls back
    ///     to <paramref name="fallback" /> when the resource is missing or of the wrong type.
    /// </summary>
    /// <param name="key">Theme resource key (e.g. <c>"PrimaryText"</c>).</param>
    /// <param name="fallback">Color returned when the resource cannot be resolved.</param>
    private SKColor GetColor(string key, SKColor fallback)
    {
        if (this.TryFindResource(key, out var res) && res is ISolidColorBrush brush)
            return new SKColor(brush.Color.R, brush.Color.G, brush.Color.B, brush.Color.A);
        return fallback;
    }
}