using System.Text.Json.Serialization;

[JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[JsonSerializable(typeof(Components))]
internal sealed partial class ComponentsContext : JsonSerializerContext
{

}

internal class Components
{
    [JsonPropertyName("platformDependent")]
    public required Platformdependent[] PlatformDependent { get; set; }
    [JsonPropertyName("platformIndependent")]
    public required Platformindependent[] PlatformIndependent { get; set; }
}

internal class Platformdependent
{
    [JsonPropertyName("name")]
    public required string Name { get; set; }
    [JsonPropertyName("assetData")]
    public required Assetdata[] AssetData { get; set; }
}

internal class Assetdata
{
    [JsonPropertyName("url")]
    public required string Url { get; set; }
    [JsonPropertyName("platform")]
    public required Platform Platform { get; set; }
    [JsonPropertyName("checksum")]
    public required string Checksum { get; set; }
    [JsonPropertyName("action")]
    public required Action Action { get; set; }
}

internal enum Platform
{
    [JsonStringEnumMemberName("unknown")]
    Unknown,
    [JsonStringEnumMemberName("windowsX64")]
    WindowsX64,
    [JsonStringEnumMemberName("linuxX64")]
    LinuxX64,
}

internal class Action
{
    [JsonPropertyName("type")]
    public required ActionType Type { get; set; }
    [JsonPropertyName("what")]
    public required string What { get; set; }
    [JsonPropertyName("where")]
    public required string Where { get; set; }
}

internal enum ActionType
{
    [JsonStringEnumMemberName("unknown")]
    Unknown,
    [JsonStringEnumMemberName("extract")]
    Extract,
}

internal class Platformindependent
{
    [JsonPropertyName("action")]
    public required PlatformIntependentAction Action { get; set; }

    [JsonPropertyName("targetFolder")]
    public required string TargetFolder { get; set; }
    [JsonPropertyName("urls")]
    public required string[] Urls { get; set; }
}

internal enum PlatformIntependentAction
{
    [JsonStringEnumMemberName("unknown")]
    Unknown,
    [JsonStringEnumMemberName("download")]
    Download,
}
