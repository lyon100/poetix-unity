using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace PoetixSDK.Editor
{
    /// <summary>Why the Poetix app didn't send a story.</summary>
    internal enum StorySyncError
    {
        None,
        Offline,
        InvalidKey,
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

        /// <summary>Whether this is a snapshot. Otherwise it's the live draft.</summary>
        public bool IsSnapshot { get; set; }

        /// <summary>The snapshot's id in the app. Empty for the live draft.</summary>
        public string SnapshotId { get; set; } = string.Empty;

        /// <summary>The snapshot's name. Empty for the live draft and for a snapshot without a name.</summary>
        public string SnapshotName { get; set; } = string.Empty;

        /// <summary>When the snapshot was last updated, as the app sent it. Empty for the live draft.</summary>
        public string SnapshotDate { get; set; } = string.Empty;
    }

    /// <summary>One version of a story that a sync key can get: the live draft or a snapshot.</summary>
    internal sealed class StoryVersion
    {
        public string Id { get; set; } = string.Empty;
        public bool IsSnapshot { get; set; }
        public string Name { get; set; } = string.Empty;
        public string UpdatedAt { get; set; } = string.Empty;

        public string Label => StoryDownload.VersionLabel(IsSnapshot, Name, UpdatedAt);
    }

    /// <summary>A story and its versions, as the app lists them: the live draft first, then snapshots newest first.</summary>
    internal sealed class StoryVersions
    {
        public string StoryId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public List<StoryVersion> Versions { get; set; } = new();
    }

    internal sealed class StoryVersionsResponse
    {
        public StorySyncError Error { get; set; }
        public StoryVersions? Versions { get; set; }
    }

    /// <summary>
    /// Asks the Poetix app for a story with the sync key from the story's settings. Only reads: nothing in Unity is sent back.
    /// </summary>
    internal static class StorySyncClient
    {
        // The www address: poetix.app redirects to it, and HttpClient drops the Authorization header when following a redirect.
        internal const string DefaultAppUrl = "https://www.poetix.app";

        /// <summary>Points the SDK at another copy of the app, e.g. http://localhost:3000 while working on it.</summary>
        internal const string AppUrlVariable = "POETIX_APP_URL";

        internal const string StoryRoute = "/api/sdk/v1/story";
        internal const string VersionsRoute = "/api/sdk/v1/versions";

        /// <summary>The version id of the live draft. Snapshots use their own id.</summary>
        internal const string DraftVersion = "draft";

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
        /// Gets one version of the key's story. With the ETag of the version Unity has, an unchanged story comes back as
        /// <see cref="StorySyncResponse.NotModified"/> without being sent again.
        /// </summary>
        internal static async Task<StorySyncResponse> FetchAsync(string key, string versionId, string? etag = null)
        {
            string route = $"{StoryRoute}?version={Uri.EscapeDataString(versionId)}&engine=unity";
            using var sent = await SendAsync(key, route, etag);
            if (sent.Error != StorySyncError.None) return new StorySyncResponse { Error = sent.Error };

            var response = sent.Response!;
            if (response.StatusCode == HttpStatusCode.NotModified) return new StorySyncResponse { NotModified = true, ETag = etag ?? string.Empty };

            string version = Header(response, "X-Poetix-Version");
            return new StorySyncResponse
            {
                Json = await response.Content.ReadAsStringAsync(),
                ETag = response.Headers.ETag?.ToString() ?? Header(response, "ETag"),
                IsSnapshot = string.Equals(version, "snapshot", StringComparison.OrdinalIgnoreCase),
                SnapshotId = Header(response, "X-Poetix-Snapshot-Id"),
                // Names may have any characters, so the app percent-encodes them to fit in a header.
                SnapshotName = Uri.UnescapeDataString(Header(response, "X-Poetix-Snapshot-Name")),
                SnapshotDate = Header(response, "X-Poetix-Snapshot-Date")
            };
        }

        /// <summary>Gets the key's story and the versions it can get.</summary>
        internal static async Task<StoryVersionsResponse> FetchVersionsAsync(string key)
        {
            using var sent = await SendAsync(key, VersionsRoute, etag: null);
            if (sent.Error != StorySyncError.None) return new StoryVersionsResponse { Error = sent.Error };

            try
            {
                var dto = JsonSerializer.Deserialize<VersionsDto>(await sent.Response!.Content.ReadAsStringAsync());
                if (dto?.story == null || string.IsNullOrEmpty(dto.story.id)) return new StoryVersionsResponse { Error = StorySyncError.Server };

                var result = new StoryVersions { StoryId = dto.story.id, Title = dto.story.title ?? string.Empty };
                foreach (var version in dto.versions ?? new List<VersionDto>())
                {
                    if (version == null || string.IsNullOrEmpty(version.id)) continue;
                    result.Versions.Add(new StoryVersion
                    {
                        Id = version.id,
                        IsSnapshot = string.Equals(version.type, "snapshot", StringComparison.OrdinalIgnoreCase),
                        Name = version.name ?? string.Empty,
                        UpdatedAt = version.updatedAt ?? string.Empty
                    });
                }
                return new StoryVersionsResponse { Versions = result };
            }
            catch (JsonException)
            {
                return new StoryVersionsResponse { Error = StorySyncError.Server };
            }
        }

        private sealed class Sent : IDisposable
        {
            public StorySyncError Error;
            public HttpResponseMessage? Response;

            public void Dispose() => Response?.Dispose();
        }

        private static async Task<Sent> SendAsync(string key, string route, string? etag)
        {
            using var client = HandlerFactory != null ? new HttpClient(HandlerFactory(), disposeHandler: false) : new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(TimeoutSeconds);

            using var request = new HttpRequestMessage(HttpMethod.Get, AppUrl + route);
            request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key.Trim());
            request.Headers.TryAddWithoutValidation("User-Agent", "Poetix-Unity/" + PackageVersion());
            if (!string.IsNullOrEmpty(etag)) request.Headers.TryAddWithoutValidation("If-None-Match", etag);

            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(request);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is WebException)
            {
                return new Sent { Error = StorySyncError.Offline };
            }

            if (response.StatusCode == HttpStatusCode.NotModified) return new Sent { Response = response };
            var error = ErrorFor(response.StatusCode);
            if (error == StorySyncError.None) return new Sent { Response = response };
            // Only the app's own answer means the story or snapshot is gone. Any other 404, e.g. a route an older server
            // doesn't have, says nothing about the story.
            if (error == StorySyncError.NotFound && !await IsAppNotFound(response)) error = StorySyncError.Server;
            response.Dispose();
            return new Sent { Error = error };
        }

        private static StorySyncError ErrorFor(HttpStatusCode status)
        {
            int code = (int)status;
            if (code >= 200 && code < 300) return StorySyncError.None;
            return code switch
            {
                // A bad version or engine is a bug in the SDK, not something the person can fix.
                400 => StorySyncError.Server,
                401 or 403 => StorySyncError.InvalidKey,
                404 or 410 => StorySyncError.NotFound,
                422 => StorySyncError.EmptyStory,
                429 => StorySyncError.RateLimited,
                _ => StorySyncError.Server
            };
        }

        /// <summary>Whether a 404 is the app's JSON answer with code "not_found".</summary>
        private static async Task<bool> IsAppNotFound(HttpResponseMessage response)
        {
            try
            {
                var body = JsonSerializer.Deserialize<ErrorDto>(await response.Content.ReadAsStringAsync());
                return body?.code == "not_found";
            }
            catch (Exception ex) when (ex is JsonException || ex is HttpRequestException)
            {
                return false;
            }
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

        // The body of an error from the app. SDKs read only the code.
        private sealed class ErrorDto
        {
            [JsonPropertyName("code")] public string? code { get; set; }
        }

        // The /versions answer, as the app sends it.
        private sealed class VersionsDto
        {
            [JsonPropertyName("story")] public StoryDto? story { get; set; }
            [JsonPropertyName("versions")] public List<VersionDto>? versions { get; set; }
        }

        private sealed class StoryDto
        {
            [JsonPropertyName("id")] public string id { get; set; } = string.Empty;
            [JsonPropertyName("title")] public string? title { get; set; }
        }

        private sealed class VersionDto
        {
            [JsonPropertyName("id")] public string id { get; set; } = string.Empty;
            [JsonPropertyName("type")] public string? type { get; set; }
            [JsonPropertyName("name")] public string? name { get; set; }
            [JsonPropertyName("updatedAt")] public string? updatedAt { get; set; }
        }
    }
}
