#nullable enable
namespace Poetix.Core
{
    /// <summary>
    /// Pure C# starting beat resolver providing a default beat name.
    /// Inherit from this class or implement <see cref="IStartingBeatProvider"/> to provide custom dynamic beat routing.
    /// </summary>
    public class StartingBeatResolver : IStartingBeatProvider
    {
        /// <summary>
        /// Gets or sets the default starting beat name.
        /// </summary>
        public string StartingBeatName { get; set; } = string.Empty;

        /// <summary>
        /// Initializes a new instance of <see cref="StartingBeatResolver"/>.
        /// </summary>
        /// <param name="startingBeatName">The default starting beat name.</param>
        public StartingBeatResolver(string? startingBeatName = null)
        {
            StartingBeatName = startingBeatName ?? string.Empty;
        }

        /// <summary>
        /// Resolves and returns the starting beat name.
        /// Override this method in subclasses to provide custom dynamic routing.
        /// </summary>
        /// <returns>The resolved beat name.</returns>
        public virtual string GetStartingBeatName()
        {
            return StartingBeatName;
        }
    }
}
