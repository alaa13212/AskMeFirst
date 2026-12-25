using System.Text.Json;
using System.Text.Json.Serialization;

namespace AskMeFirst.Core.Config;

[JsonSourceGenerationOptions(
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true)]
[JsonSerializable(typeof(AppConfig))]
[JsonSerializable(typeof(Settings))]
[JsonSerializable(typeof(BrowserSpec))]
[JsonSerializable(typeof(ProfileSpec))]
[JsonSerializable(typeof(PickerItem))]
[JsonSerializable(typeof(Rule))]
[JsonSerializable(typeof(RuleWhen))]
[JsonSerializable(typeof(RuleThen))]
internal partial class ConfigJsonContext : JsonSerializerContext;