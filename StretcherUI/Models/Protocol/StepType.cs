using System.Runtime.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace StretcherUI.Models.Protocol;

/// <summary>
///     Defines the supported protocol step types.
///     Serialized/deserialized as string values (e.g., "MOVE", "WAIT", "LOOP").
/// </summary>
[JsonConverter(typeof(StringEnumConverter))]
public enum StepType
{
    /// <summary>
    ///     A movement step describing a stretch or contract move.
    /// </summary>
    [EnumMember(Value = "MOVE")] Move,

    /// <summary>
    ///     A wait step describing a pause.
    /// </summary>
    [EnumMember(Value = "WAIT")] Wait,

    /// <summary>
    ///     A loop step describing repeated execution of other steps.
    /// </summary>
    [EnumMember(Value = "LOOP")] Loop
}