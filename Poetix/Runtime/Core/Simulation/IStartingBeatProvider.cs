#nullable enable
namespace Poetix.Core
{
    /// <summary>
    /// Contract for resolving a starting dialogue beat name for an interaction or NPC.
    /// Enables both Inspector-driven beat picking and dynamic programmatic routing.
    /// </summary>
    public interface IStartingBeatProvider
    {
        /// <summary>
        /// Resolves and returns the beat name to begin the conversation with.
        /// </summary>
        /// <param name="context">Optional context or caller-supplied data (such as the interacting player, quest state, or runner).</param>
        /// <returns>The resolved beat name, or null/empty to auto-detect the root beat.</returns>
        string? GetStartingBeatName(object? context = null);
    }
}
