using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace StretcherUI.Util;

/// <summary>
///     Provides JSON serialization settings for the application.
/// </summary>
public static class JsonConfig
{
    /// <summary>
    ///     JSON serializer settings with indented formatting and camel case naming strategy.
    /// </summary>
    public static readonly JsonSerializerSettings SerializerSettings = new()
    {
        Formatting = Formatting.Indented,
        ContractResolver = new DefaultContractResolver
        {
            NamingStrategy = new CamelCaseNamingStrategy()
        }
    };
}