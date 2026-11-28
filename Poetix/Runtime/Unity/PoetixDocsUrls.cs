#nullable enable

namespace PoetixSDK
{
    /// <summary>
    /// The Poetix website guides that the editor opens: <c>Tools &gt; Poetix &gt; Documentation</c>, the <b>?</b> icon on
    /// each component (<see cref="UnityEngine.HelpURLAttribute"/>) and the Dialogue Manager's <b>Using Your Own UI</b>.
    /// The slugs are the guides' in poetix-app (<c>app/(root)/docs/guides.ts</c>), which keeps them stable.
    /// </summary>
    internal static class PoetixDocsUrls
    {
        public const string Docs = "https://www.poetix.app/docs";

        public const string Quickstart = Docs + "/unity-quickstart";
        public const string ImportingAndSyncing = Docs + "/unity-importing-and-syncing";
        public const string DialogueStarter = Docs + "/unity-dialogue-starter";
        public const string DialogueBox = Docs + "/unity-dialogue-box";
        public const string ThemesAndLayouts = Docs + "/unity-themes-and-layouts";
        public const string Scripting = Docs + "/unity-scripting";
        public const string VariablesAndSaving = Docs + "/unity-variables-and-saving";
        public const string CustomUi = Docs + "/unity-custom-ui";
        public const string Debugging = Docs + "/unity-debugging";
        public const string ApiReference = Docs + "/unity-api-reference";
    }
}
