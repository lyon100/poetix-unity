using System.Text.Json.Serialization;

namespace DialogueSystem.Core
{

public class StoryVar
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public DynamicValue Value { get; set; } = new();
}
}
