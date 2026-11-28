#nullable enable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using PoetixSDK.Core;
using PoetixSDK.Core.Layout;
using PoetixSDK.UI;
using PoetixSDK.UI.Audio;

namespace PoetixSDK.Tests.Editor
{
    /// <summary>
    /// The API Reference page on poetix.app/docs is written by hand. These tests keep it honest: every public member of
    /// the documented types is listed in DocumentedApi.txt, and poetix-app's tests check the page covers that list.
    /// </summary>
    public class DocumentedApiTests
    {
        // The types game code uses, in the order the reference page shows them.
        private static readonly Type[] DocumentedTypes =
        {
            typeof(Poetix),
            typeof(DialogueState),
            typeof(DialogueInput),
            typeof(DialogueStarter),
            typeof(DialogueBox),
            typeof(DialogueAudioConfig),
            typeof(DialogueManager),
            typeof(StoryAsset),
            typeof(BeatPickerAttribute),
            typeof(SimLine),
            typeof(SimChoice),
            typeof(SimResult),
            typeof(ConditionEval),
            typeof(DialogueHistoryEntry),
            typeof(OnVarChangedDetails),
            typeof(ChoiceDisplayBuilder),
            typeof(ChoiceDisplayEntry),
            typeof(LayoutPreset),
            typeof(LockedChoiceDisplay),
        };

        internal const string ListPath = "Packages/com.poetix.sdk/Tests/Editor/DocumentedApi.txt";

        [Test]
        public void EveryPublicMember_IsOnTheApiReferencePage()
        {
            var actual = PublicApi();
            var documented = ReadList();

            var missing = actual.Except(documented).ToList();
            var gone = documented.Except(actual).ToList();

            Assert.IsTrue(missing.Count == 0 && gone.Count == 0,
                "The public API changed. Update the API Reference page in poetix-app " +
                "(app/(root)/docs/content/api-reference/), then replace DocumentedApi.txt with the list below.\n" +
                (missing.Count > 0 ? "\nNot documented yet:\n  " + string.Join("\n  ", missing) + "\n" : "") +
                (gone.Count > 0 ? "\nDocumented but gone:\n  " + string.Join("\n  ", gone) + "\n" : "") +
                "\nFull list:\n" + string.Join("\n", actual));
        }

        private static List<string> ReadList()
        {
            Assert.IsTrue(File.Exists(ListPath), $"{ListPath} is missing.");
            return File.ReadAllLines(ListPath)
                .Select(line => line.Trim())
                .Where(line => line.Length > 0 && !line.StartsWith("#", StringComparison.Ordinal))
                .ToList();
        }

        /// <summary>"Type" and "Type.Member" for each documented type; overloads share one entry, like on the page.</summary>
        internal static List<string> PublicApi()
        {
            var names = new List<string>();
            foreach (var type in DocumentedTypes)
            {
                names.Add(type.Name);
                if (type.IsEnum)
                {
                    names.AddRange(Enum.GetNames(type).Select(n => $"{type.Name}.{n}"));
                    continue;
                }

                const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
                var members = type.GetMembers(flags)
                    .Where(m => !IsHidden(m))
                    // Accessors, event add/remove and constructors: games read these types, they don't build them.
                    .Where(m => m is not MethodBase method || !method.IsSpecialName)
                    .Where(m => m is not Type) // nested types are documented with their parent's members
                    .Where(m => !IsObjectOverride(m))
                    .Select(m => $"{type.Name}.{m.Name}")
                    .Distinct()
                    .OrderBy(n => n, StringComparer.Ordinal);
                names.AddRange(members);
            }
            return names;
        }

        private static bool IsHidden(MemberInfo member) =>
            member.GetCustomAttribute<ObsoleteAttribute>() != null ||
            member.GetCustomAttribute<EditorBrowsableAttribute>()?.State == EditorBrowsableState.Never;

        // Equals, GetHashCode and ToString overrides say nothing a game developer needs.
        private static bool IsObjectOverride(MemberInfo member) =>
            member is MethodInfo method && method.GetBaseDefinition().DeclaringType == typeof(object);
    }
}
