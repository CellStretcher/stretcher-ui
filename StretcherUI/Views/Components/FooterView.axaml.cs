using Avalonia.Controls;
using System.Reflection;

namespace StretcherUI.Views.Components;

public partial class FooterView : UserControl
{
    public FooterView()
    {
        InitializeComponent();
        VersionText.Text = $"CellStretcher v{GetApplicationVersion()}";
    }

    private static string GetApplicationVersion()
    {
        var assembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
        var informationalVersion = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        if (!string.IsNullOrWhiteSpace(informationalVersion))
        {
            return informationalVersion.Split('+')[0];
        }

        return assembly.GetName().Version?.ToString(3)
               ?? "1.0.0";
    }
}