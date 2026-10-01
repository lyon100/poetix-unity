#nullable enable
namespace Poetix.Core
{
    /// <summary>
    /// Contract for resolving a starting dialogue beat name for an interaction or NPC.
    /// Implement this interface or inherit from <see cref="StartingBeatResolver"/> to provide custom beat routing.
    /// </summary>
    public interface IStartingBeatProvider
    {
        /// <summary>
        /// Resolves and returns the beat name to begin the conversation with.
        /// </summary>
        /// <returns>The resolved beat name, or null/empty to auto-detect the root beat.</returns>
        string? GetStartingBeatName();
    }
}
