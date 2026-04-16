using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace StretcherUI.Views.Components.UI;

/// <summary>
///     Generic modal confirmation overlay styled the same as the settings danger-zone prompt.
///     Renders a centered title, a caller-supplied <see cref="Body"/> slot, and cancel/confirm
///     buttons. Set <see cref="IsDestructive"/> to surface the confirm button in the red
///     <c>DangerConfirm</c> style for destructive actions.
/// </summary>
public partial class ConfirmationOverlayView : UserControl
{
    /// <summary>
    ///     Controls the overlay's visibility. Bind to a view-model flag.
    /// </summary>
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<ConfirmationOverlayView, bool>(nameof(IsOpen));

    /// <summary>
    ///     Headline question rendered in the large <c>SettingsBindingOverlayText</c> style.
    /// </summary>
    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<ConfirmationOverlayView, string>(nameof(Title), string.Empty);

    /// <summary>
    ///     Free-form content rendered between the title and the buttons. Typically a
    ///     <c>StackPanel</c> of <c>TextBlock</c>s for simple confirmations, but any control tree is
    ///     accepted. Hidden when null.
    /// </summary>
    public static readonly StyledProperty<object?> BodyProperty =
        AvaloniaProperty.Register<ConfirmationOverlayView, object?>(nameof(Body));

    /// <summary>
    ///     Label shown on the primary confirm button.
    /// </summary>
    public static readonly StyledProperty<string> ConfirmTextProperty =
        AvaloniaProperty.Register<ConfirmationOverlayView, string>(nameof(ConfirmText), "Confirm");

    /// <summary>
    ///     Label shown on the secondary cancel button.
    /// </summary>
    public static readonly StyledProperty<string> CancelTextProperty =
        AvaloniaProperty.Register<ConfirmationOverlayView, string>(nameof(CancelText), "Cancel");

    /// <summary>
    ///     When true, applies the <c>DangerConfirm</c> (red) class to the confirm button.
    /// </summary>
    public static readonly StyledProperty<bool> IsDestructiveProperty =
        AvaloniaProperty.Register<ConfirmationOverlayView, bool>(nameof(IsDestructive));

    /// <summary>
    ///     Command invoked when the user clicks the confirm button.
    /// </summary>
    public static readonly StyledProperty<ICommand?> ConfirmCommandProperty =
        AvaloniaProperty.Register<ConfirmationOverlayView, ICommand?>(nameof(ConfirmCommand));

    /// <summary>
    ///     Command invoked when the user clicks the cancel button.
    /// </summary>
    public static readonly StyledProperty<ICommand?> CancelCommandProperty =
        AvaloniaProperty.Register<ConfirmationOverlayView, ICommand?>(nameof(CancelCommand));

    public ConfirmationOverlayView()
    {
        InitializeComponent();
    }

    /// <inheritdoc cref="IsOpenProperty"/>
    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <inheritdoc cref="TitleProperty"/>
    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <inheritdoc cref="BodyProperty"/>
    public object? Body
    {
        get => GetValue(BodyProperty);
        set => SetValue(BodyProperty, value);
    }

    /// <inheritdoc cref="ConfirmTextProperty"/>
    public string ConfirmText
    {
        get => GetValue(ConfirmTextProperty);
        set => SetValue(ConfirmTextProperty, value);
    }

    /// <inheritdoc cref="CancelTextProperty"/>
    public string CancelText
    {
        get => GetValue(CancelTextProperty);
        set => SetValue(CancelTextProperty, value);
    }

    /// <inheritdoc cref="IsDestructiveProperty"/>
    public bool IsDestructive
    {
        get => GetValue(IsDestructiveProperty);
        set => SetValue(IsDestructiveProperty, value);
    }

    /// <inheritdoc cref="ConfirmCommandProperty"/>
    public ICommand? ConfirmCommand
    {
        get => GetValue(ConfirmCommandProperty);
        set => SetValue(ConfirmCommandProperty, value);
    }

    /// <inheritdoc cref="CancelCommandProperty"/>
    public ICommand? CancelCommand
    {
        get => GetValue(CancelCommandProperty);
        set => SetValue(CancelCommandProperty, value);
    }
}
