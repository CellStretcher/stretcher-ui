using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using System;

namespace StretcherUI.Views.Components.Editor;

/// <summary>
///     Static helpers shared by the editor's drag-source code-behinds. Centralizes the
///     drag-start gesture threshold and the rule that drags originating inside a form
///     control (TextBox, NumericUpDown, ToggleSwitch, ButtonSpinner) must be ignored.
/// </summary>
internal static class StepDragHelper
{
    /// <summary>
    ///     Pixel distance from the press point that the cursor must travel before a drag
    ///     starts. Smaller values cause spurious drags from imprecise clicks; larger
    ///     values feel sluggish.
    /// </summary>
    private const double DragThreshold = 5.0;

    /// <summary>
    ///     True when <paramref name="source"/> sits inside a form control whose own pointer
    ///     handling must not be pre-empt with a drag (text editing, value spinning, toggling).
    /// </summary>
    public static bool IsInteractiveControl(object? source)
    {
        var visual = source as Visual;
        while (visual is not null)
        {
            if (visual is TextBox or NumericUpDown or ToggleSwitch or Button or ButtonSpinner)
                return true;
            visual = visual.GetVisualParent();
        }
        return false;
    }

    /// <summary>
    ///     True when the cursor has moved beyond <see cref="DragThreshold"/> on either axis
    ///     since the press point.
    /// </summary>
    public static bool IsBeyondThreshold(Point origin, Point current)
        => Math.Abs(origin.X - current.X) > DragThreshold ||
           Math.Abs(origin.Y - current.Y) > DragThreshold;
}
