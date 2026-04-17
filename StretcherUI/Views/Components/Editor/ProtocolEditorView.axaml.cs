using Avalonia.Controls;

namespace StretcherUI.Views.Components.Editor;

/// <summary>
///     Drag-and-drop editor pane that hosts the step-type palette and the editable protocol step sequence.
/// </summary>
public partial class ProtocolEditorView : UserControl
{
    /// <summary>
    ///     Initializes the protocol editor view and loads its XAML components.
    /// </summary>
    public ProtocolEditorView()
    {
        InitializeComponent();
    }
}