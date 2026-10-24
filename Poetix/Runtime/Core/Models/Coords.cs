using System.Text.Json.Serialization;

namespace PoetixSDK.Core
{

    /// <summary>Canvas coordinates for a beat node in the story editor.</summary>
    public class Coords
    {
        /// <summary>Gets or sets the horizontal canvas position.</summary>
        [JsonPropertyName("x")]
        public double X { get; set; }

        /// <summary>Gets or sets the vertical canvas position.</summary>
        [JsonPropertyName("y")]
        public double Y { get; set; }
    }
}
