namespace StretcherUI.ViewModels;

/// <summary>
///     Helpers for managing the transient <see cref="DropPlaceholderViewModel"/> inside an
///     <see cref="IStepContainer"/>.
/// </summary>
public static class StepContainerExtensions
{
    /// <summary>
    ///     Index of the current placeholder in <paramref name="host"/>'s items, or <c>-1</c>
    ///     when none is present.
    /// </summary>
    public static int IndexOfPlaceholder(this IStepContainer host)
    {
        for (var i = 0; i < host.Items.Count; i++)
            if (host.Items[i] is DropPlaceholderViewModel)
                return i;
        return -1;
    }

    /// <summary>
    ///     Removes the placeholder from <paramref name="host"/> if present. Safe to call
    ///     when none exists.
    /// </summary>
    public static void RemovePlaceholder(this IStepContainer host)
    {
        var index = host.IndexOfPlaceholder();
        if (index >= 0) host.Items.RemoveAt(index);
    }

    /// <summary>
    ///     Ensures a placeholder of the given size lives at the real-list slot
    ///     <paramref name="targetSlot"/> in <paramref name="host"/>.
    ///     is already at the requested slot.
    /// </summary>
    public static void EnsurePlaceholderAt(this IStepContainer host, int targetSlot, double width, double height)
    {
        var existingIndex = host.IndexOfPlaceholder();
        if (existingIndex >= 0)
        {
            if (existingIndex == targetSlot) return;
            host.Items.RemoveAt(existingIndex);
        }
        if (targetSlot < 0) targetSlot = 0;
        if (targetSlot > host.Items.Count) targetSlot = host.Items.Count;
        host.Items.Insert(targetSlot, new DropPlaceholderViewModel(width, height));
    }
}
