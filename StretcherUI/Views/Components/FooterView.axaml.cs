using System.Reflection;
using Avalonia.Controls;

namespace StretcherUI.Views.Components;

/// <summary>
///     User control that displays footer information, including the app version.
/// </summary>
public partial class FooterView : UserControl
{
    /// <summary>
    ///     Initializes the footer view and sets the displayed application version text.
    /// </summary>
    public FooterView()
    {
        InitializeComponent();
        VersionText.Text = $"CellStretcher v{GetApplicationVersion()}";
    }

    /// <summary>
    ///     Resolves the best available application version string from assembly metadata.
    /// </summary>
    /// <returns>The informational or assembly version in display-friendly format.</returns>
    private static string GetApplicationVersion()
    {
        var assembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
        var informationalVersion = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        if (!string.IsNullOrWhiteSpace(informationalVersion)) 
            return informationalVersion.Split('+')[0];

        return assembly.GetName().Version?.ToString(3)
               ?? "1.0.0";
    }
}