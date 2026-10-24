using System.Text.Json.Serialization;

namespace PoetixSDK.Core
{

    /// <summary>Canvas dimensions for a beat node in the story editor.</summary>
    public class Size
    {
        /// <summary>Gets or sets the node width in editor units.</summary>
        [JsonPropertyName("width")]
        public int Width { get; set; }

        /// <summary>Gets or sets the node height in editor units.</summary>
        [JsonPropertyName("height")]
        public int Height { get; set; }
    }
}
