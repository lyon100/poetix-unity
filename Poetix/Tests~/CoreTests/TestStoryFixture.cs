using System;
using System.IO;

using PoetixSDK.Core;

namespace PoetixSDK.Tests
{
    /// <summary>
    /// Centralized fixture loader for story payload assets used across tests.
    /// Resolves from the build output directory or the project fixtures. The demo project has its own, newer story;
    /// this frozen copy keeps the tests independent of it.
    /// </summary>
    public static class TestStoryFixture
    {
        public static string GetSampleStoryPath()
        {
            // 1. Output directory (copied via MSBuild)
            string outDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fixtures", "sample_adventure.poetix");
            if (File.Exists(outDir)) return outDir;

            // 2. Relative to bin/Debug/net8.0
            string relativeFixtures = Path.Combine("..", "..", "..", "Fixtures", "sample_adventure.poetix");
            if (File.Exists(relativeFixtures)) return relativeFixtures;

            throw new FileNotFoundException("Could not locate sample_adventure.poetix fixture in any expected path.");
        }

        public static string LoadSampleStoryJson()
        {
            return File.ReadAllText(GetSampleStoryPath());
        }

        public static Story LoadSampleStory()
        {
            return JsonParser.ParseStory(LoadSampleStoryJson());
        }
    }
}
