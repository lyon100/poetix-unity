using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using Xunit;

namespace PoetixSDK.Tests.CoreTests
{
    /// <summary>
    /// The package must work in a project that does not contain the demo. These tests fail if anything shipped in
    /// the package names the demo project or points at one of its assets.
    /// </summary>
    public class PackageIsolationTests
    {
        private static readonly string[] CodeExtensions = { ".cs", ".asmdef", ".json", ".rsp" };
        private static readonly string[] SerializedAssetExtensions = { ".unity", ".prefab", ".asset", ".mat", ".controller", ".anim", ".meta" };
        private static readonly Regex GuidReference = new(@"guid:\s*([0-9a-f]{32})", RegexOptions.Compiled);

        [Fact]
        public void PackageFiles_DoNotMentionTheDemoProject()
        {
            string packageRoot = FindPackageRoot();
            var offenders = ShippedFiles(packageRoot, CodeExtensions.Concat(SerializedAssetExtensions))
                .Where(path => File.ReadAllText(path).Contains("PoetixDemo", StringComparison.Ordinal))
                .Select(path => Path.GetRelativePath(packageRoot, path))
                .ToList();

            Assert.True(offenders.Count == 0, "Package files referencing PoetixDemo:\n" + string.Join("\n", offenders));
        }

        [Fact]
        public void PackageAssets_DoNotReferenceDemoAssets()
        {
            string packageRoot = FindPackageRoot();
            string demoAssets = Path.Combine(Path.GetDirectoryName(packageRoot)!, "PoetixDemo", "Assets");
            if (!Directory.Exists(demoAssets))
            {
                return; // Package checked out on its own: nothing to compare against.
            }

            // TextMesh Pro Essential Resources have the same fixed GUIDs in every project that imports them,
            // so referencing them (e.g. the default LiberationSans font) is not a dependency on the demo.
            string tmpEssentials = Path.Combine(demoAssets, "TextMesh Pro") + Path.DirectorySeparatorChar;

            var demoGuids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string meta in Directory.EnumerateFiles(demoAssets, "*.meta", SearchOption.AllDirectories))
            {
                if (meta.StartsWith(tmpEssentials, StringComparison.OrdinalIgnoreCase)) continue;
                var match = GuidReference.Match(File.ReadAllText(meta));
                if (match.Success) demoGuids.Add(match.Groups[1].Value);
            }

            var offenders = new List<string>();
            foreach (string path in ShippedFiles(packageRoot, SerializedAssetExtensions.Where(e => e != ".meta")))
            {
                foreach (Match match in GuidReference.Matches(File.ReadAllText(path)))
                {
                    if (demoGuids.Contains(match.Groups[1].Value))
                    {
                        offenders.Add($"{Path.GetRelativePath(packageRoot, path)} -> {match.Groups[1].Value}");
                    }
                }
            }

            Assert.True(offenders.Count == 0, "Package assets referencing demo assets:\n" + string.Join("\n", offenders));
        }

        /// <summary>Files that ship with the package: everything except tests and build output.</summary>
        private static IEnumerable<string> ShippedFiles(string packageRoot, IEnumerable<string> extensions)
        {
            var wanted = new HashSet<string>(extensions, StringComparer.OrdinalIgnoreCase);
            string tests = Path.Combine(packageRoot, "Tests~") + Path.DirectorySeparatorChar;
            return Directory.EnumerateFiles(packageRoot, "*", SearchOption.AllDirectories)
                .Where(path => wanted.Contains(Path.GetExtension(path)))
                .Where(path => !path.StartsWith(tests, StringComparison.OrdinalIgnoreCase));
        }

        private static string FindPackageRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, "Poetix");
                if (File.Exists(Path.Combine(candidate, "package.json"))) return candidate;
                if (File.Exists(Path.Combine(dir.FullName, "package.json")) && dir.Name == "Poetix") return dir.FullName;
                dir = dir.Parent;
            }
            throw new DirectoryNotFoundException("Could not locate the Poetix package root from " + AppContext.BaseDirectory);
        }
    }
}
