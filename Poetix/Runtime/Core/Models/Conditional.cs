using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace PoetixSDK.Core
{

    /// <summary>
    /// Abstract base class for story elements (lines, choices, beats) that support conditional evaluation.
    /// </summary>
    public abstract class Conditional
    {
        /// <summary>List of conditions that must be satisfied for this element to be active.</summary>
        [JsonPropertyName("conditions")]
        public List<Condition> Conditions { get; set; } = new();

        /// <summary>Logical operator combining conditions ("&amp;&amp;" for AND, "||" for OR).</summary>
        [JsonPropertyName("logic")]
        public string Logic { get; set; } = "&&";
    }
}
