namespace StretcherUI.Models.Protocol;

/// <summary>
///     The motor whose movement is tracked to update the progress indicator.
/// </summary>
public enum TrackedMotor
{
	/// <summary>
	///		The right arm is used.
	/// </summary>
	RightArm,

	/// <summary>
	///		The left arm is used.
	/// </summary>
	LeftArm,

	/// <summary>
	///		The Y-axis motor position is used.
	/// </summary>
	YAxis
}