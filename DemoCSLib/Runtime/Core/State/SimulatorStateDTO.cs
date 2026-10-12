using System.Collections.Generic;

namespace DialogueSystem.Core
{

public class SimulatorStateDTO
{
    public string CurrentBeatId { get; set; } = string.Empty;
    public int NextLineIndex { get; set; } = 0;
    public List<StoryVarSnapshot> BlackboardState { get; set; } = new();
}
}
