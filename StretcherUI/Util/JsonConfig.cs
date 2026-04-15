using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using NJsonSchema.NewtonsoftJson.Generation;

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

    /// <summary>
    ///     Schema generator settings that mirror <see cref="SerializerSettings"/> so that generated
    ///     JSON schemas use the same property naming (camel case) as the serialized JSON they validate.
    /// </summary>
    public static readonly NewtonsoftJsonSchemaGeneratorSettings SchemaGeneratorSettings = new()
    {
        SerializerSettings = SerializerSettings,
        AlwaysAllowAdditionalObjectProperties = true
    };
}