using Newtonsoft.Json;
using NJsonSchema.Converters;

namespace StretcherUI.Models.Protocol;

/// <summary>
///     Marker interface for a single step within a <see cref="Protocol"/>.
///     Implemented by <see cref="MoveStep"/>, <see cref="WaitStep"/>, and <see cref="LoopStep"/>.
///     Polymorphic (de)serialization and JSON Schema discriminator are driven by the
///     <see cref="JsonInheritanceAttribute"/>s below.
/// </summary>
[JsonConverter(typeof(JsonInheritanceConverter<IProtocolStep>), "type")]
[JsonInheritanceAttribute("MOVE", typeof(MoveStep))]
[JsonInheritanceAttribute("WAIT", typeof(WaitStep))]
[JsonInheritanceAttribute("LOOP", typeof(LoopStep))]
public interface IProtocolStep;
