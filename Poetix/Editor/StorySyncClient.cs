using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace PoetixSDK.Editor
{
    /// <summary>Why the Poetix app didn't send a story.</summary>
    internal enum StorySyncError
    {
        None,
        Offline,
        InvalidCode,
        NotFound,
        EmptyStory,
        RateLimited,
        Server
    }

    /// <summary>What the Poetix app answered when asked for a story.</summary>
    internal sealed class StorySyncResponse
    {
        public StorySyncError Error { get; set; }

        /// <summary>The story didn't change since the version Unity has, so the app sent nothing.</summary>
        public bool NotModified { get; set; }

        /// <summary>The story, exactly as an exported .poetix file.</summary>
        public string Json { get; set; } = string.Empty;

        public string ETag { get; set; } = string.Empty;

        /// <summary>Whether the code gets a snapshot. Otherwise it gets the latest draft.</summary>
        public bool IsSnapshot { get; set; }

        /// <summary>When the snapshot was taken, as the app sent it. Empty for the latest draft.</summary>
        public string SnapshotDate { get; set; } = string.Empty;
    }

    /// <summary>
    /// Asks the Poetix app for a story with a code made in the story's settings. Only reads: nothing in Unity is sent back.
    /// </summary>
    internal static class StorySyncClient
    {
        // The www address: poetix.app redirects to it, and HttpClient drops the Authorization header when following a redirect.
        internal const string DefaultAppUrl = "https://www.poetix.app";

        /// <summary>Points the SDK at another copy of the app, e.g. http://localhost:3000 while working on it.</summary>
        internal const string AppUrlVariable = "POETIX_APP_URL";

        internal const string StoryRoute = "/api/sdk/v1/story";

        private const int TimeoutSeconds = 30;

        /// <summary>Replaces the network in tests.</summary>
        internal static Func<HttpMessageHandler>? HandlerFactory { get; set; }

        internal static string AppUrl
        {
            get
            {
                string? fromEnvironment = Environment.GetEnvironmentVariable(AppUrlVariable);
                return (string.IsNullOrWhiteSpace(fromEnvironment) ? DefaultAppUrl : fromEnvironment!.Trim()).TrimEnd('/');
            }
        }

        /// <summary>The story's overview in the Poetix app. The story's own address has no page of its own.</summary>
        internal static string StoryPageUrl(string storyId) => $"{AppUrl}/story/{Uri.EscapeDataString(storyId)}/overview";

        /// <summary>
        /// Gets the story the code is for. With the ETag of the version Unity has, an unchanged story comes back as
        /// <see cref="StorySyncResponse.NotModified"/> without being sent again.
        /// </summary>
        internal static async Task<StorySyncResponse> FetchAsync(string code, string? etag = null)
        {
            using var client = HandlerFactory != null ? new HttpClient(HandlerFactory(), disposeHandler: false) : new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(TimeoutSeconds);

            using var request = new HttpRequestMessage(HttpMethod.Get, AppUrl + StoryRoute);
            request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + code.Trim());
            request.Headers.TryAddWithoutValidation("User-Agent", "Poetix-Unity/" + PackageVersion());
            if (!string.IsNullOrEmpty(etag)) request.Headers.TryAddWithoutValidation("If-None-Match", etag);

            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(request);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is WebException)
            {
                return new StorySyncResponse { Error = StorySyncError.Offline };
            }

            using (response)
            {
                if (response.StatusCode == HttpStatusCode.NotModified) return new StorySyncResponse { NotModified = true, ETag = etag ?? string.Empty };

                var error = ErrorFor(response.StatusCode);
                if (error != StorySyncError.None) return new StorySyncResponse { Error = error };

                string version = Header(response, "X-Poetix-Version");
                return new StorySyncResponse
                {
                    Json = await response.Content.ReadAsStringAsync(),
                    ETag = response.Headers.ETag?.ToString() ?? Header(response, "ETag"),
                    IsSnapshot = string.Equals(version, "snapshot", StringComparison.OrdinalIgnoreCase),
                    SnapshotDate = Header(response, "X-Poetix-Snapshot-Date")
                };
            }
        }

        private static StorySyncError ErrorFor(HttpStatusCode status)
        {
            int code = (int)status;
            if (code >= 200 && code < 300) return StorySyncError.None;
            return code switch
            {
                401 or 403 => StorySyncError.InvalidCode,
                404 or 410 => StorySyncError.NotFound,
                422 => StorySyncError.EmptyStory,
                429 => StorySyncError.RateLimited,
                _ => StorySyncError.Server
            };
        }

        private static string Header(HttpResponseMessage response, string name)
        {
            return response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : string.Empty;
        }

        private static string PackageVersion()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(StorySyncClient).Assembly);
            return package?.version ?? "dev";
        }
    }
}
