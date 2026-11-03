# Cloud sync with codes: the app side

Roadmap 5.21, the simple version. The SDK side is built. This file describes what it expects from the app, and how to build that in `poetix-app`.

## How it works

1. Someone who can edit a story creates a **code** in the story's settings. A code gets either the **latest draft** or **one snapshot**.
2. In Unity they paste it: **Tools > Poetix > Add Story from Poetix...**, or **Updates from Poetix** on a story's Inspector.
3. Unity calls one plain route with the code and saves the response as the `.poetix` file. The story's Inspector shows **Up to date** or **Update available**, and **Update** downloads it again.

Updates only go from the app to Unity. Account connection is not planned for now. Codes are revoked by hand: when someone leaves the team, revoke the code they had and give the others a new one.

---

## What was built in the SDK

All in `Poetix/Editor/`:

| File | What it does |
|---|---|
| `StorySyncClient.cs` | Calls the route below. Maps HTTP statuses to errors. Uses `https://www.poetix.app` (not `poetix.app`, which redirects, and HttpClient drops the code on a redirect) unless the `POETIX_APP_URL` environment variable is set, for example to `http://localhost:3000`. |
| `StorySync.cs` | Keeps codes in `EditorPrefs`, per machine and per story asset, never in `Assets/`. Checks a story before writing it. Saves the file and the link, and checks for updates (at most every 5 minutes). |
| `StorySyncWindow.cs` | **Tools > Poetix > Add Story from Poetix...**: paste a code, see the title and version, then **Add to Project**, or **Update It** if the story is already in the project. |
| `StoryAssetEditor.cs` | The **Updates from Poetix** section: version, last updated, status, **Update**, **Check for Updates**, **Switch Version** and **Open in Poetix**. When the code is revoked or its snapshot deleted (`401`/`404`), a field to paste a new code replaces the buttons. |
| `StoryImporter.cs` | The link is saved in the story's `.meta`, so it's committed and teammates see it: story ID, draft or snapshot, snapshot date, ETag, updated at. |
| `Tests/Editor/StorySyncTests.cs` | Tests against a fake app: saving, updating, 304, errors that leave the file unchanged, a code for another story, and checking. |

Behavior the app relies on:
- **The story is checked before anything is written.** A newer `formatVersion` than the SDK supports, a body that doesn't parse, or validation errors leave the file unchanged and show a message. The app doesn't need to filter anything.
- **Each update replaces the whole file.** Unity keeps nothing of its own in the story.
- **A code for a different story** (another `story._id` than the file holds) asks for confirmation before replacing the file.
- **"Open in Poetix"** opens `{appUrl}/story/{storyId}/overview`.
- **Each machine pastes its code once.** A teammate who pulls the project sees the link and pastes a code to get updates.

---

## The contract the SDK expects

### Request

```
GET /api/sdk/v1/story
Authorization: Bearer <code>
If-None-Match: <etag>          (optional: the ETag Unity has)
User-Agent: Poetix-Unity/<sdk version>
```

No cookies, no CSRF token, no body.

### Success: `200`

- **Body:** the `ExportStory` JSON, **exactly** what an exported `.poetix` file contains: `{ formatVersion, story, beats }`. No wrapper. Unity saves the bytes as they are.
- **Headers:**
  - `ETag: "<sha256 of the body, hex>"`, quoted. Unity sends it back as `If-None-Match` and also compares it with the ETag it has saved.
  - `X-Poetix-Version: draft` or `snapshot`.
  - `X-Poetix-Snapshot-Date: <ISO 8601>`, only for a snapshot: the date shown in Unity ("Snapshot from 2 Nov 2026"). Use the snapshot's `updatedAt`, because `refresh` overwrites its content.
  - `Cache-Control: no-store`.
  - `Content-Type: application/json`.

### Not changed: `304`

Send `304` with no body when `If-None-Match` equals the current ETag. Unity uses this to show **Up to date** without downloading the story again.

### Errors

Unity reads only the status. A `{ error, code }` body is useful for logs.

| Status | When | Unity shows |
|---|---|---|
| `401` | No code, unknown code or revoked code | "This code doesn't work. It may have been revoked or copied wrong…" |
| `404` | The story or the code's snapshot was deleted | "This story or snapshot was deleted in Poetix…" |
| `422` | The story has no beats (`getExport` throws `BAD_REQUEST`) | "This story has no beats yet…" |
| `429` | Rate limited | "Too many requests to Poetix. Wait a minute…" |
| `5xx` / other | Anything else | "Poetix couldn't send the story right now…" |

`403` is treated like `401`, and `410` like `404`.

---

## Plan for the app (`poetix-app`)

### 1. Entity: `entities/syncCode/`

Use the usual layout: `zod.ts`, `mongoose.ts`, `db.ts`, `router.ts`, `types.ts`, `hooks/`.

**Fields:**
- `storyId`: ObjectId, indexed.
- `snapshotId`: ObjectId or null. **Null means the code always gets the latest draft.**
- `tokenHash`: string, unique index. The sha256 hex of the code.
- `hint`: the code's last 4 characters, so the list can show `…a1b2`.
- `label`: string, optional, for example "Unity – main project".
- `createdBy`: userId, shown in the list.
- `lastUsedAt`: date or null.
- Timestamps.

**Codes are hashed one way.** The app can compare a code with the stored hash but can't turn the hash back into the code. So the code is shown **once**, when it's created. Generate and hash it the way `features/invitations/db.ts` does (`randomBytes` and `createHash('sha256')`), not the way publications do: they store the token in plain text.

- **Format:** `pxs_` followed by `randomBytes(24).toString('base64url')`. The prefix makes a pasted code easy to recognize, and lets secret scanners find leaked ones.

**`syncCodeService`:**
- `create({ storyId, snapshotId?, label?, userId })` returns `{ code, syncCode }`. The plain code is returned only here.
  - If `snapshotId` is set, check that the snapshot exists, isn't deleted, and has `storyId === storyId`.
  - At most **20 codes per story**, the same as the snapshot limit. Throw `BAD_REQUEST` above it.
- `listByStory(storyId)`: never returns `tokenHash`.
- `revoke({ codeId, storyId })`: hard delete. **Check that the code belongs to `storyId`.** Publication and snapshot `remove` skip this check; see "Related bug" below.
- `findByCode(code)`: hash, then `findOne({ tokenHash })`.
- `touch(id)`: set `lastUsedAt`. Don't wait for it, and throttle it (for example, only if more than an hour old) so Unity's update checks don't write on every call.

**Cleanup:**
- In `snapshotService.remove`: delete the snapshot's codes, next to where it already deletes its publications.
- When a story is deleted: delete its codes.

### 2. tRPC router: `syncCode`, added to `server/router.ts`

- `create`: `protectedProcedure.use(isWriter)`. Creators and writers can create codes, which matches `useStoryAccess.canEdit`.
- `list`: `protectedProcedure.use(isWriter)`.
- `revoke`: `protectedProcedure.use(isWriter)`. Any creator or writer can revoke any code of the story. Revoking is the way to handle someone leaving, so it shouldn't depend on who created the code.

### 3. Route: `app/api/sdk/v1/story/route.ts`

Follow the shape of `app/api/auth/reset-password/route.ts`. `middleware.ts` already skips `api/`, and CSRF is only checked inside tRPC, so nothing there needs changing.

```ts
export async function GET(req: Request) {
  const logger = newLoggerWithRandomTrace()
  const ip = getClientIp(req)
  if (!(await consumeOrFailOpen(getSdkIpLimiter(), ip, logger))) return error(429, 'rate_limited')

  const code = req.headers.get('authorization')?.match(/^Bearer\s+(.+)$/i)?.[1]?.trim()
  if (!code) return error(401, 'invalid_code')
  const syncCode = await syncCodeService.findByCode(code)
  if (!syncCode) return error(401, 'invalid_code')
  if (!(await consumeOrFailOpen(getSdkCodeLimiter(), syncCode.tokenHash, logger))) return error(429, 'rate_limited')

  try {
    const exportStory = await storyExportService.getExport({
      storyId: syncCode.storyId, snapshotId: syncCode.snapshotId ?? undefined, engine: 'unity',
    })
    const body = JSON.stringify(exportStory)
    const etag = `"${createHash('sha256').update(body).digest('hex')}"`
    void syncCodeService.touch(syncCode._id)

    const headers = { ETag: etag, 'Cache-Control': 'no-store', 'X-Poetix-Version': syncCode.snapshotId ? 'snapshot' : 'draft', ... }
    if (req.headers.get('if-none-match') === etag) return new Response(null, { status: 304, headers })
    return new Response(body, { status: 200, headers: { ...headers, 'Content-Type': 'application/json' } })
  } catch (e) {
    if (e instanceof TRPCError && e.code === 'NOT_FOUND') return error(404, 'not_found')
    if (e instanceof TRPCError && e.code === 'BAD_REQUEST') return error(422, 'empty_story')
    logger.error(...)
    return error(500, 'server_error')
  }
}
```

**Notes:**
- **Rate limiters.** Add `getSdkIpLimiter` (for example 60 per minute) and `getSdkCodeLimiter` (for example 30 per minute) to `lib/rate-limiters.ts`, next to the others. Unity checks a story at most every 5 minutes per open Inspector, so these limits are generous.
- **Same file contents.** The body must be the same JSON as the export download, so a synced file and an exported file are identical. Use the same serialization as `useDownloadExport`; if it pretty-prints, do the same here.
- **Snapshot date.** For `X-Poetix-Snapshot-Date`, load the snapshot's `updatedAt`. `getExport` already loads the snapshot, so it could return the date to avoid a second query.
- **Draft ETag.** Hashing the export is what makes the draft's ETag reliable. The story's `updatedAt` doesn't change when only beats are edited.
- **Deleted stories and snapshots.** A deleted snapshot is soft-deleted, so check that `findById` treats a `deletedAt` snapshot as missing (`NOT_FOUND`). A deleted story should also give `NOT_FOUND`.
- **Plan checks.** None: sync is in the free tier for now.

### 4. UI: `app/(protected)/story/[storyId]/settings/components/SyncCodeSection.tsx`

- **Placement:** on the settings page next to `ExportSection`, shown when `useStoryAccess().canEdit`.
- **Wording:**
  - Heading: **Unity**.
  - Description: "Get this story in Unity and update it with one click. Create a code, then paste it in Unity under **Tools > Poetix > Add Story from Poetix**."
- **Create code dialog:**
  - A version picker: **Latest draft**, or a snapshot by date. Reuse the selector from `ExportDialog.tsx` and `useSnapshots`.
  - An optional label.
  - On create, show the code with **Copy** and the note: "Copy this code now. You won't be able to see it again. Anyone with it can read this story, so share it only with your team."
- **List of codes:**
  - Version (Latest draft, or "Snapshot from <date>"), label, `…hint`, created by, and last used ("Never used" before the first use).
  - **Revoke**, with a confirmation: "Unity projects using this code will stop getting updates."
  - Never show IDs (see the app's wording rules).
- **Snapshot shortcut:** on `SnapshotCard`, add a "Get Unity code" action that opens the dialog with that snapshot chosen.
- **Snapshot refresh:** a snapshot's code keeps working after `refresh`, and Unity will show **Update available**. Mention this in the refresh confirmation if it helps: "Unity projects using this snapshot will see an update."
- **Analytics:** `captureEvent` for code created and revoked, like the `StoryExport*` events. The route could also log each sync, server side.

### 5. Tests (Vitest with `mongodb-memory-server`)

- **`tests/entities/syncCode/db.test.ts`:**
  - Only the hash is stored, and the plain code is returned once.
  - `findByCode` finds a code and doesn't find a wrong one.
  - The limit of 20.
  - A snapshot from another story is rejected.
  - `revoke` requires the code to belong to the story.
  - Deleting a snapshot deletes its codes.
- **`tests/entities/syncCode/router.test.ts`:**
  - Creators and writers can create, list and revoke.
  - Editors, readers and non-members get `Access denied`.
  - `list` never returns `tokenHash`.
- **`tests/app/api/sdk/story.test.ts`.** This is the first test for an `app/api` route: call the exported `GET(new Request(...))` directly.
  - A draft code returns the same JSON as `getExport`, with `X-Poetix-Version: draft`.
  - A snapshot code returns the snapshot, with its date.
  - `If-None-Match` with the current ETag gives `304`, and a changed beat gives `200` with a new ETag.
  - No header, a wrong code or a revoked code gives `401`.
  - A deleted snapshot gives `404`.
  - A story with no beats gives `422`.
  - Mock the rate limiters, or make sure Redis failing lets the request through.

### 6. Docs

- **`CLAUDE.md`:** replace the Cloud Sync note (around line 85). It describes the removed `StoryCloudSyncUtility`. Write instead that the SDK calls `GET /api/sdk/v1/story` (described in this file), and that the body must stay identical to the export, so a change to the export shape needs a `formatVersion` bump, as before.
- **Help pages:** if the app has any about exporting to Unity, add the code workflow.

---

## Checking it end to end

1. Run the app locally. Set `POETIX_APP_URL=http://localhost:3000` in the environment Unity starts from, then restart Unity Hub and Unity.
2. In the app, create a code for the draft and one for a snapshot.
3. Check the route with `curl -i -H "Authorization: Bearer pxs_…" http://localhost:3000/api/sdk/v1/story`, then again with `-H 'If-None-Match: "<etag>"'`, which should give `304`.
4. In Unity, use **Add Story from Poetix** with the draft code and watch the portraits arrive.
5. Edit a beat in the app, then click **Check for Updates**. It should show **Update available**, and **Update** should bring the change in.
6. Use **Switch Version** with the snapshot code. The version should become "Snapshot from …". Refresh the snapshot in the app, and Unity should show **Update available**.
7. Revoke the code. Unity should show "This code doesn't work…" and the file should be unchanged. Do the same after deleting the snapshot ("…was deleted…") and with the network off ("Can't reach Poetix…").

## Related bug, outside this work

`publication.remove` and `snapshot.refresh`/`remove` check `isCreator` on `input.storyId`, but don't check that the publication or snapshot belongs to that story. A creator of one story could act on another story's snapshot by its ID. `getExport` does check this.
