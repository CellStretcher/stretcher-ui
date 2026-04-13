using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace StretcherUI.Views.Components;

public partial class IconRepeatButton : UserControl
{
    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<IconRepeatButton, ICommand?>(nameof(Command));

    public static readonly StyledProperty<double> IconWidthProperty =
        AvaloniaProperty.Register<IconRepeatButton, double>(nameof(IconWidth), 16);

    public static readonly StyledProperty<double> IconHeightProperty =
        AvaloniaProperty.Register<IconRepeatButton, double>(nameof(IconHeight), 16);

    public static readonly StyledProperty<Geometry?> IconDataProperty =
        AvaloniaProperty.Register<IconRepeatButton, Geometry?>(nameof(IconData));

    public IconRepeatButton()
    {
        InitializeComponent();
    }

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public double IconWidth
    {
        get => GetValue(IconWidthProperty);
        set => SetValue(IconWidthProperty, value);
    }

    public double IconHeight
    {
        get => GetValue(IconHeightProperty);
        set => SetValue(IconHeightProperty, value);
    }

    public Geometry? IconData
    {
        get => GetValue(IconDataProperty);
        set => SetValue(IconDataProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == CommandProperty)
            InnerButton.Command = Command;
        else if (change.Property == IconWidthProperty)
            IconPath.Width = IconWidth;
        else if (change.Property == IconHeightProperty)
            IconPath.Height = IconHeight;
        else if (change.Property == IconDataProperty)
            IconPath.Data = IconData;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        InnerButton.Command = Command;
        IconPath.Width = IconWidth;
        IconPath.Height = IconHeight;
        IconPath.Data = IconData;
    }
}
