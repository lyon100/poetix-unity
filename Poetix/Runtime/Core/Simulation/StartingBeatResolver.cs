#nullable enable
using System;

namespace Poetix.Core
{
    /// <summary>
    /// Pure C# starting beat resolver supporting default beat names, programmatic delegates, and contextual routing.
    /// Can be used standalone in pure C# or as the foundational logic behind game-specific selectors.
    /// </summary>
    public class StartingBeatResolver : IStartingBeatProvider
    {
        /// <summary>
        /// Gets or sets the default starting beat name (e.g. configured via Inspector or data asset).
        /// </summary>
        public string? StartingBeatName { get; set; }

        /// <summary>
        /// Gets or sets an optional delegate hook for programmatic beat selection.
        /// When set and returns a valid non-empty string, it overrides <see cref="StartingBeatName"/>.
        /// </summary>
        public Func<object?, string?>? DynamicResolver { get; set; }

        /// <summary>
        /// Initializes a new instance of <see cref="StartingBeatResolver"/>.
        /// </summary>
        /// <param name="startingBeatName">The default starting beat name.</param>
        /// <param name="dynamicResolver">Optional programmatic resolver delegate.</param>
        public StartingBeatResolver(string? startingBeatName = null, Func<object?, string?>? dynamicResolver = null)
        {
            StartingBeatName = startingBeatName;
            DynamicResolver = dynamicResolver;
        }

        /// <summary>
        /// Resolves the starting beat name. Checks the dynamic resolver first,
        /// falling back to <see cref="StartingBeatName"/> if the resolver is null or returns null/empty.
        /// </summary>
        /// <param name="context">Optional context or caller-supplied data.</param>
        /// <returns>The resolved beat name, or null/empty if no beat is specified.</returns>
        public virtual string? GetStartingBeatName(object? context = null)
        {
            if (DynamicResolver != null)
            {
                var dynamicBeat = DynamicResolver.Invoke(context);
                if (!string.IsNullOrEmpty(dynamicBeat))
                {
                    return dynamicBeat;
                }
            }

            return StartingBeatName;
        }
    }
}
