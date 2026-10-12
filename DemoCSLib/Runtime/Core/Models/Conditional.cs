using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DialogueSystem.Core
{

public abstract class Conditional
{
    [JsonPropertyName("conditions")]
    public List<Condition> Conditions { get; set; } = new();

    [JsonPropertyName("logic")]
    public string Logic { get; set; } = "&&";
}
}
