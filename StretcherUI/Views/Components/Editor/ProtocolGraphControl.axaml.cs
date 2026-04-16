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

        Placeholder.IsVisible = false;
        Chart.IsVisible = true;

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

        Chart.XAxes =
        [
            new Axis
            {
                Labeler = value => value < 1000 ? $"{value:0} ms" : $"{value / 1000:0.#} s",
                LabelsPaint = new SolidColorPaint(secondary),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(border) { StrokeThickness = 1 }
            }
        ];

        Chart.YAxes =
        [
            new Axis
            {
                Labeler = value => $"{value:0.#} %",
                LabelsPaint = new SolidColorPaint(secondary),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(border) { StrokeThickness = 1 }
            }
        ];
    }

    /// <summary>
    ///     Hides the chart and shows <paramref name="message" /> centered in the control.
    /// </summary>
    /// <param name="message">Text to display instead of the graph.</param>
    private void ShowPlaceholder(string message)
    {
        Chart.IsVisible = false;
        Placeholder.IsVisible = true;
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