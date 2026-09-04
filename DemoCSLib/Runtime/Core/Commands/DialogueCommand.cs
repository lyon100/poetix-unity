using System;

namespace DialogueSystem.Core
{
    /// <summary>
    /// Represents an executable narrative command parsed from dialogue markup,
    /// e.g. &lt;&lt;give_gold 50&gt;&gt; or &lt;&lt;sfx door_open&gt;&gt;.
    /// </summary>
    public readonly struct DialogueCommand : IEquatable<DialogueCommand>
    {
        /// <summary>Gets the command identifier (e.g. "give_gold", "sfx", "emotion").</summary>
        public string Name { get; }

        /// <summary>Gets the array of positional arguments passed to the command.</summary>
        public string[] Args { get; }

        public DialogueCommand(string name, string[]? args = null)
        {
            Name = name ?? string.Empty;
            Args = args ?? Array.Empty<string>();
        }

        public override string ToString()
        {
            if (Args.Length == 0) return $"<<{Name}>>";
            return $"<<{Name} {string.Join(" ", Args)}>>";
        }

        public bool Equals(DialogueCommand other)
        {
            if (!string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase)) return false;
            if (Args.Length != other.Args.Length) return false;
            for (int i = 0; i < Args.Length; i++)
            {
                if (!string.Equals(Args[i], other.Args[i], StringComparison.Ordinal)) return false;
            }
            return true;
        }

        public override bool Equals(object? obj) => obj is DialogueCommand other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (Name != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(Name) : 0) * 397;
                hash ^= Args.Length;
                return hash;
            }
        }

        public static bool operator ==(DialogueCommand left, DialogueCommand right) => left.Equals(right);
        public static bool operator !=(DialogueCommand left, DialogueCommand right) => !left.Equals(right);
    }
}
