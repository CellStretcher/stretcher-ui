using System;
using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using StretcherUI.ViewModels;

namespace StretcherUI;

/// <summary>
///     Given a view model, returns the corresponding view if possible.
/// </summary>
[RequiresUnreferencedCode(
    "Default implementation of ViewLocator involves reflection which may be trimmed away.",
    Url = "https://docs.avaloniaui.net/docs/concepts/view-locator")]
public class ViewLocator : IDataTemplate
{
    /// <summary>
    ///     Builds a view instance that corresponds to the provided view model.
    /// </summary>
    /// <param name="param">The view model instance for which a view should be created.</param>
    /// <returns>
    ///     The resolved view control, or <see langword="null" /> when <paramref name="param" /> is
    ///     <see langword="null" />.
    /// </returns>
    public Control? Build(object? param)
    {
        if (param is null)
            return null;

        var name = param.GetType().FullName!.Replace("ViewModel", "View", StringComparison.Ordinal);
        var type = Type.GetType(name);

        if (type != null)
        {
            return (Control)Activator.CreateInstance(type)!;
        }

        return new TextBlock { Text = "Not Found: " + name };
    }

    /// <summary>
    ///     Determines whether the provided data object is supported by this template.
    /// </summary>
    /// <param name="data">The data object to evaluate.</param>
    /// <returns>
    ///     <see langword="true" /> when the object is a <see cref="ViewModelBase" />; otherwise, <see langword="false"/>.
    /// </returns>
    public bool Match(object? data)
    {
        return data is ViewModelBase;
    }
}