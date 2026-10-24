using System.Collections.Generic;

namespace PoetixSDK.Core
{

    /// <summary>
    /// Data transfer object representing a serialized snapshot of the scene simulation state,
    /// including current beat position, line cursor, and blackboard variable values.
    /// </summary>
    public class SimulatorStateDTO
    {
        /// <summary>The unique ID of the beat currently active in the simulation.</summary>
        public string CurrentBeatId { get; set; } = string.Empty;

        /// <summary>The zero-based index of the next dialogue line to be presented.</summary>
        public int NextLineIndex { get; set; } = 0;

        /// <summary>The snapshot list of all variables stored in the blackboard at export time.</summary>
        public List<StoryVarSnapshot> BlackboardState { get; set; } = new();
    }
}
