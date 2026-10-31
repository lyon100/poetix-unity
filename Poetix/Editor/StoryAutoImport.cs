#if UNITY_EDITOR
#nullable enable
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PoetixSDK.Editor
{
    /// <summary>Notices imported .poetix files and hands them to <see cref="StoryAutoImport"/>.</summary>
    internal class StoryImportWatcher : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (string path in imported)
            {
                if (path.EndsWith(".poetix", StringComparison.OrdinalIgnoreCase)) StoryAutoImport.Enqueue(path);
            }
        }
    }

    /// <summary>
    /// Keeps what comes with a story up to date after it is imported: its character images and, when the story has one,
    /// its constants file. An importer must not download or create assets, so this runs afterwards, once the Editor is
    /// idle. The queue survives script reloads, so work stopped by one is picked up again. When everything is in place a
    /// pass uses no network and changes nothing, which also ends the re-import that assigning portraits causes.
    /// </summary>
    [InitializeOnLoad]
    internal static class StoryAutoImport
    {
        private const string PendingKey = "Poetix.StoryAutoImport.Pending";
        private const string ProblemsKeyPrefix = "Poetix.StoryAutoImport.Problems.";

        private static bool s_running;
        private static string? s_runningPath;

        /// <summary>Build servers don't download: the images are committed with the project. Tests turn this on.</summary>
        internal static bool RunInBatchMode { get; set; }

        /// <summary>Raised when a story's import starts or finishes, so open Inspectors can update.</summary>
        internal static event Action? StatusChanged;

        static StoryAutoImport()
        {
            if (LoadPending().Count > 0) EditorApplication.update += Tick;
        }

        /// <summary>Whether the story is waiting to be processed or being processed now.</summary>
        internal static bool IsBusy(string path) => s_runningPath == path || LoadPending().Contains(path);

        /// <summary>Whether no story is waiting or being processed.</summary>
        internal static bool IsIdle => !s_running && LoadPending().Count == 0;

        /// <summary>Problems from the story's last import, one per line. Empty when it went well.</summary>
        internal static string[] GetProblems(string path)
        {
            string stored = SessionState.GetString(ProblemsKeyPrefix + path, string.Empty);
            return stored.Length == 0 ? Array.Empty<string>() : stored.Split('\n');
        }

        /// <summary>Queues a story to be processed once the Editor is idle.</summary>
        internal static void Enqueue(string path)
        {
            if (Application.isBatchMode && !RunInBatchMode) return;

            var pending = LoadPending();
            if (!pending.Contains(path))
            {
                pending.Add(path);
                SavePending(pending);
            }
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            StatusChanged?.Invoke();
        }

        private static async void Tick()
        {
            if (s_running) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            var pending = LoadPending();
            if (pending.Count == 0)
            {
                EditorApplication.update -= Tick;
                return;
            }

            string path = pending[0];
            s_running = true;
            s_runningPath = path;
            try
            {
                // Taken off the queue only when finished, so a script reload during a download retries it.
                await ProcessAsync(path);
                pending = LoadPending();
                pending.Remove(path);
                SavePending(pending);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                pending = LoadPending();
                pending.Remove(path);
                SavePending(pending);
            }
            finally
            {
                s_running = false;
                s_runningPath = null;
                StatusChanged?.Invoke();
            }
        }

        private static async System.Threading.Tasks.Task ProcessAsync(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<StoryAsset>(path);
            if (asset == null)
            {
                // A story that failed to import keeps its problems in the Console.
                SessionState.EraseString(ProblemsKeyPrefix + path);
                return;
            }

            var problems = new List<string>();
            try
            {
                StoryConstantsFile.UpdateIfTracked(asset);
            }
            catch (Exception ex)
            {
                problems.Add($"Story constants: {ex.Message}");
            }

            int progress = Progress.Start("Poetix character images", asset.name);
            try
            {
                var result = await CharacterPortraitImporter.ImportAsync(asset);
                problems.AddRange(result.Errors);
            }
            finally
            {
                Progress.Remove(progress);
            }

            if (problems.Count == 0)
            {
                SessionState.EraseString(ProblemsKeyPrefix + path);
                return;
            }

            SessionState.SetString(ProblemsKeyPrefix + path, string.Join("\n", problems));
            Debug.LogWarning($"[Poetix] Some of '{asset.name}' could not be updated. Select the story to try again.\n{string.Join("\n", problems)}", asset);
        }

        private static List<string> LoadPending()
        {
            string stored = SessionState.GetString(PendingKey, string.Empty);
            return stored.Length == 0 ? new List<string>() : new List<string>(stored.Split('\n'));
        }

        private static void SavePending(List<string> pending)
        {
            SessionState.SetString(PendingKey, string.Join("\n", pending));
        }
    }
}
#endif
