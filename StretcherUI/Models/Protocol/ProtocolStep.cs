using Newtonsoft.Json;
using NJsonSchema.NewtonsoftJson.Converters;

namespace StretcherUI.Models.Protocol;

/// <summary>
///     Abstract base for a single step within a <see cref="Protocol"/>.
///     Inherited by <see cref="StretchStep"/>, <see cref="WaitStep"/>, and <see cref="LoopStep"/>.
///     Polymorphic (de)serialization and JSON Schema discriminator are driven by the
///     <see cref="JsonInheritanceAttribute"/>s below.
/// </summary>
[JsonConverter(typeof(JsonInheritanceConverter), "type")]
[JsonInheritanceAttribute("STRETCH", typeof(StretchStep))]
[JsonInheritanceAttribute("WAIT", typeof(WaitStep))]
[JsonInheritanceAttribute("LOOP", typeof(LoopStep))]
public abstract class ProtocolStep;
