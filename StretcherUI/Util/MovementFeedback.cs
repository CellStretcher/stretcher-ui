using Stretcher.Models;

namespace StretcherUI.Util;

/// <summary>
///     Turns a device <see cref="MovementResult"/> into user-facing text explaining why a movement
///     command was rejected.
/// </summary>
public static class MovementFeedback
{
    /// <summary>
    ///     Maps a <see cref="ValidationError"/> to a short clause that completes a sentence such as
    ///     "Stretch to X% &lt;clause&gt;." or "it &lt;clause&gt;.".
    /// </summary>
    /// <param name="error">The validation error reported by the stretcher.</param>
    /// <returns>A readable clause describing the error.</returns>
    public static string Describe(ValidationError error) => error switch
    {
        ValidationError.MinPositionExceeded => "would move below the minimum position",
        ValidationError.MaxPositionExceeded => "would move beyond the maximum position",
        ValidationError.MaxTimeExceeded => "would take longer than the device allows",
        ValidationError.MinSpeedExceeded => "would exceed the minimum speed",
        ValidationError.MaxSpeedExceeded => "would exceed the maximum speed",
        ValidationError.MinDistanceExceeded => "would bring the arms too close together",
        ValidationError.ForbiddenAsymmetricCompletion => "cannot complete both axes symmetrically",
        ValidationError.PositionNotReachable => "is not reachable from the current position",
        ValidationError.StretcherAlreadyInUse => "cannot run while the stretcher is busy",
        ValidationError.NotConnectedOrNotInitialized => "cannot run while the stretcher is disconnected or not initialized",
        _ => "was rejected"
    };

    /// <summary>
    ///     When <paramref name="result"/> represents a rejected movement (a non-success status or
    ///     any validation errors), returns <c>true</c> and sets <paramref name="reason"/> to a clause
    ///     describing why; otherwise returns <c>false</c> and sets it to an empty string.
    /// </summary>
    /// <param name="result">The movement result returned by a stretcher command.</param>
    /// <param name="reason">On a rejection, the explanatory clause (e.g. "would stretch beyond the maximum position").</param>
    /// <returns><c>true</c> when the movement was rejected; otherwise <c>false</c>.</returns>
    public static bool TryGetRejection(MovementResult result, out string reason)
    {
        if (result is { Status: MovementResultStatus.Success, Errors.Count: 0 })
        {
            reason = string.Empty;
            return false;
        }

        reason = DescribeRejection(result);
        return true;
    }

    /// <summary>
    ///     Returns the clause describing why <paramref name="result"/> was rejected, taken from its
    ///     first validation error, or a generic fallback when no specific error is present.
    /// </summary>
    /// <param name="result">The movement result returned by a stretcher command.</param>
    /// <returns>An explanatory clause such as "would stretch beyond the maximum position".</returns>
    public static string DescribeRejection(MovementResult result) =>
        result.Errors.Count > 0
            ? Describe(result.Errors[0].Error)
            : "was rejected";
}
