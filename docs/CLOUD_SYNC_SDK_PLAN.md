# Cloud sync with a story sync key (SDK plan)

This replaces the per-version "code" model. Nothing has shipped, so there is no migration and no backward compatibility to keep. The app side is done and tested. Its contract is in `poetix-app/docs/CLOUD_SYNC_APP_PLAN.md`; the parts the SDK needs are repeated below.

## Why

Until now, a code was bound to a single version (the draft or one snapshot) and stored per file, per machine. That caused two problems:

- **Switching to a newer snapshot was a chore.** Everyone who updates had to paste a new code.
- **Old codes could roll files back.** A teammate still holding an old code could update a committed file back to an old version.

## Goal

- **Many stories and versions per project.** A project holds any number of stories, each in any number of versions, as separate `.poetix` files: one file per (story, version).
- **One sync key per story,** kept per machine (never in the project). Paste it once per machine per story. Every file of that story uses it.
- **The version is pinned per file** in the committed importer link. "Update" always fetches that file's own version, whoever clicks it.
- **The app is the source and the SDK only pulls.** The wording should say "sync key" and "Live draft", never "code" or "Latest draft".

## Contract

Base URL, User-Agent and the `POETIX_APP_URL` override are unchanged. Both routes take `Authorization: Bearer <key>`. Keys look like `pxs_…`.

### `GET {AppUrl}/api/sdk/v1/versions`

Returns:

```json
{
  "story": { "id": "…", "title": "Ruben's Dagger" },
  "versions": [
    { "id": "draft", "type": "draft", "name": "Live draft" },
    { "id": "<snapshotId>", "type": "snapshot", "name": "Alpha", "createdAt": "<ISO>", "updatedAt": "<ISO>" }
  ]
}
```

- The draft comes first, then snapshots newest first.
- `name: ""` means the snapshot is unnamed; show its `updatedAt` date instead.
- The draft has no dates.
- **Errors:** 401 for a bad, replaced or removed key; 404 for a deleted story; 429 when rate limited.

### `GET {AppUrl}/api/sdk/v1/story?version=<draft|snapshotId>&engine=unity`

`version` is required. Send `engine=unity` explicitly.

**200 response:**
- **Body:** the `.poetix` file, the same as today.
- **Headers:**
  - `ETag`; send it back as `If-None-Match`, and a 304 means nothing changed.
  - `X-Poetix-Version: draft|snapshot`
  - For snapshots only:
    - `X-Poetix-Snapshot-Id`
    - `X-Poetix-Snapshot-Name`: percent-encoded, so decode it with `Uri.UnescapeDataString`; empty when the snapshot has no name
    - `X-Poetix-Snapshot-Date`: ISO, which changes when the snapshot is updated in the app

**Errors:**
- **400 (`bad_version` / `bad_engine`):** a bug in the SDK, not something the user can fix. Map it to `Server`.
- **401:** the key is wrong, was regenerated, or sync was turned off. The user needs the new key.
- **404:**
  - For a snapshot version: that snapshot was deleted. The user should choose another version.
  - For the draft: the story was deleted.
- **422:** the story has no beats.
- **429:** rate limited.

## Changes

### 1. `Poetix/Editor/StorySyncClient.cs`
- `FetchAsync(key, version, etag)`: adds `?version=<id>&engine=unity`, URL-escaping the id.
- New `FetchVersionsAsync(key)`, which returns a parsed `StoryVersions { StoryId, Title, List<StoryVersion> }`, where `StoryVersion` is `{ Id, IsSnapshot, Name, UpdatedAt }`. Parse it with the existing JSON tooling, and add a small DTO if `JsonParser` doesn't fit.
- `StorySyncResponse`: adds `SnapshotId` and `SnapshotName` (decoded).
- `StorySyncError`:
  - Rename `InvalidCode` to `InvalidKey`.
  - 400 maps to `Server`.
  - Keep `NotFound` and interpret it in `StorySync`, using the requested version.

### 2. `Poetix/Editor/StorySync.cs`

**Keys:**
- `GetKey(storyId)`, `SetKey(storyId, key)` and `ClearKey(storyId)`, stored in `EditorPrefs["Poetix.Sync.Key.<storyId>"]`. These replace the per-GUID code functions.
- A known-stories list in `EditorPrefs["Poetix.Sync.Stories"]` (JSON: storyId → title), updated whenever a key is saved, for the Add window's dropdown.

**Version labels:**
- `StoryDownload.Version` and `VersionLabel` use the snapshot name, or the formatted date when it has none.
- The draft is labelled `"Live draft"`.

**`Save(download, path, key)`:**
- Writes the link with `versionId` and `versionName` (see 3).
- Calls `SetKey(storyId, key)`.
- Remove `SetCode`.

**`AddToProject`:**
- File name: `{Title} - {VersionLabel}.poetix`, sanitized with `CharacterPortraitImporter.SanitizeFileName` and made unique with `GenerateUniqueAssetPath`.

**`UpdateAsync(path)`:**
- The key comes from `GetKey(link.storyId)` and the version from `link.versionId`.
- Remove the code parameter, the "different version" logic and the `confirmOtherStory` flow. A key always belongs to the file's own story.
- Add `ChangeVersionAsync(path, versionId)`. It downloads the other version into the **same file**, so the asset GUID and scene references are kept, and rewrites the link.

**`CheckAsync`:**
- Same rule as `UpdateAsync`: the key comes from `link.storyId` and the version from the link.
- Skip the check when this machine has no key for the story.

**Errors:**
- `NeedsNewCode` becomes two flags:
  - **NeedsNewKey (401):** "This story's sync key changed, or sync was turned off. Paste the current key from the story's settings in Poetix (Game engines)."
  - **VersionGone (404 on a snapshot version):** "This snapshot was deleted in Poetix. Choose another version."
- A 404 on the draft keeps the "story was deleted" message.
- Update `Describe`, and remove all "code" wording.

**`FindStoryFiles(storyId, versionId = null)`:** filters by `link.versionId` when given.

### 3. `Poetix/Editor/StoryImporter.cs` (`PoetixLink`)
- Add `versionId`: `"draft"` or a snapshot id.
- Add `versionName`: the snapshot name at the last update, empty for the draft and for unnamed snapshots.
- Keep `storyId`, `isSnapshot`, `snapshotDate`, `etag` and `updatedAt`.
- Bump the `ScriptedImporter` version.

### 4. `Poetix/Editor/StorySyncWindow.cs` (Tools > Poetix > Add Story from Poetix...)
1. **Story.**
   - A dropdown of known stories (titles from `Poetix.Sync.Stories`), plus "Another story…".
   - "Another story…" shows a **Sync key** field.
   - Then **Get Versions**, which calls `/versions`. On success, save the key with `SetKey`.
2. **Version.**
   - A radio list: Live draft first, then snapshots by name, or by date when unnamed.
   - A version that's already in the project shows "In project: <path>" with **Update It**.
3. **Folder.**
   - Choose a folder, then **Add to Project**, which saves `{Title} - {Version}.poetix`.
   - Then select and ping the new asset, as today.
- Intro text: "Copy the sync key from the story's settings in Poetix (Game engines), paste it here, then choose a version. You can add more versions of the same story later without pasting again."

### 5. `Poetix/Editor/StoryAssetEditor.cs` (Inspector, "Updates from Poetix")
**Rows:** Version (the label), Last updated, Status.

**Normal buttons:**
- **Update**
- **Check for Updates**
- **Change Version…** (replaces Switch Version)
- **Open in Poetix**

**Change Version…:**
- Loads `/versions` and shows a dropdown plus **Change** and **Cancel**.
- If another file already holds that version, warn first ("<path> already follows Alpha. Change anyway?").

**No key on this machine** (for example, a teammate committed the file):
- Show "Paste this story's sync key to update it" with a key field and **Save Key**.
- The saved key covers every file of the story.

**NeedsNewKey:** the same key field replaces the buttons.

**VersionGone:** show the message, with **Change Version…** as the way forward.

### 6. Wording, everywhere
- "code" → "sync key"
- "Latest draft" → "Live draft"
- "Snapshot from {date}" → the snapshot name, or the date when it has none
- "create a code for Unity" → "copy the sync key from the story's settings (Game engines)"

### 7. Tests (`Poetix/Tests/Editor/StorySyncTests.cs`)

**`FakeApp`:**
- Serves `/versions`.
- Honours `?version=`.
- Returns the new headers.
- Returns 401 for an unknown key and 404 for an unknown or deleted snapshot.

**New tests:**
- Adding the live draft and a named snapshot of one story creates two files, each updating only its own version.
- A key saved once works for every file of the story.
- No key on this machine: the check is skipped, and Update asks for the key.
- 401 gives NeedsNewKey and leaves the file unchanged.
- A 404 on a snapshot gives VersionGone and leaves the file unchanged.
- Change Version keeps the asset GUID and updates the link.
- The file name includes the version label.
- The key isn't in `.meta`; it's in EditorPrefs under the story id.
- Snapshot names with non-ASCII characters survive the header round trip.

**Existing tests:** update them to the new names and parameters, and drop the "different version" and "another story" confirm tests.

### 8. Docs
- **`QUICKSTART.md`, "Keeping a story up to date":**
  - One sync key per story.
  - Choose a version when adding.
  - Several versions side by side.
  - Commit the `.poetix` files; teammates get them through version control. Only someone who updates or adds versions needs the key, and pastes it once on their machine.
  - Change Version, and what Regenerate and Turn off sync in the app mean for Unity.
- **`CHANGELOG.md`:** rewrite the Unreleased "Updates from the Poetix app with a code" entry.
- **`docs/CLOUD_SYNC_APP_PLAN.md`:** delete this stale copy. The app repo has the current one.

## Check by hand
1. **Run the app.**
   - Run `npm run dev` in poetix-app, with `SYNC_KEY_ENCRYPTION_KEY` set in `.env.development`.
   - Name a snapshot "Alpha", turn on sync, and copy the key.
2. **Add both versions in `PoetixDemo`.** Set `POETIX_APP_URL=http://localhost:3000`, add the story as Live draft, then add Alpha without pasting again.
3. **Edit and update.** Edit a beat in the app. "Check for Updates" should show:
   - **Live draft file:** "Update available".
   - **Alpha file:** "Up to date".
4. **Update the snapshot.** "Update to current" on Alpha in the app should make the Alpha file show an update.
5. **Regenerate the key.** Regenerate it in the app; Unity should ask for the new key, and pasting it should fix every file of the story.
6. **Delete the snapshot.** Delete Alpha in the app; its file should say "choose another version", and Change Version should move it to Live draft.
