using System.Linq;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core.Plugins;
using Avalonia.Markup.Xaml;
using StretcherUI.Models;
using StretcherUI.ViewModels;
using StretcherUI.Views;

namespace StretcherUI;

/// <summary>
///     Represents the Avalonia application root and framework initialization flow.
/// </summary>
public class App : Application
{
    /// <summary>
    ///     Loads application-level XAML resources.
    /// </summary>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <summary>
    ///     Completes framework startup and sets the main window for desktop lifetime.
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Avoid duplicate validations from both Avalonia and the CommunityToolkit. 
            // More info: https://docs.avaloniaui.net/docs/guides/development-guides/data-validation#manage-validationplugins
            DisableAvaloniaDataAnnotationValidation();
            var appContext = new SharedContext();
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel(appContext)
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    ///     Removes the default Avalonia data-annotation validator to avoid duplicate validation messages.
    /// </summary>
    private static void DisableAvaloniaDataAnnotationValidation()
    {
        // Get an array of plugins to remove
        var dataValidationPluginsToRemove =
            BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();

        // remove each entry found
        foreach (var plugin in dataValidationPluginsToRemove)
        {
            BindingPlugins.DataValidators.Remove(plugin);
        }
    }
}