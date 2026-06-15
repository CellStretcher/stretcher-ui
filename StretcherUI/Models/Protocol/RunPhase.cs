namespace StretcherUI.Models.Protocol;

/// <summary>
///     Identifies the timeline segment a live run is currently traversing, reported as execution
///     crosses each step boundary so the UI can position a progress indicator.
/// </summary>
/// <param name="SegmentIndex">
///     1-based index into the flattened timeline points (as produced by <see cref="ProtocolTimeline.Build"/>).
/// </param>
/// <param name="IsStretch">
///     <c>true</c> for a <see cref="StretchStep"/> (progress is tracked using the motor position);
///		<c>false</c> for a <see cref="WaitStep"/> (progress is tracked by a timer).
/// </param>
/// <param name="Motor">For a stretch, the motor whose position is used to compute progress. </param>
/// <param name="Start">For a stretch, <paramref name="Motor"/>'s position before the move. </param>
/// <param name="Delta">For a stretch, the distance <paramref name="Motor"/> travels during the move. </param>
public readonly record struct RunPhase(
    int SegmentIndex,
    bool IsStretch,
    TrackedMotor Motor = TrackedMotor.YAxis,
    int Start = 0,
    int Delta = 0
    );
