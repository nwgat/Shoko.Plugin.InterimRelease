# Shoko.Plugin.InterimRelease

A Shoko Server (.NET 10 / `Shoko.Abstractions` 6.0) release information plugin that creates **temporary offline AniDB episode links** for unrecognized video files by inspecting already-linked sibling files in the same folder—so episodes show up immediately in Jellyfin (via Shokofin) and are **automatically replaced** once AniDB returns an exact ED2K hash match.

## How It Works

1. **Offline folder scan & sibling matching**
   - When Shoko runs a release search (during import, via **Settings → Scheduled Actions → Interim Release → Scan Unrecognized Files (Interim Sibling Match)**, or via `/api/v3/Action`), `InterimReleaseProvider` inspects other already-linked files sitting in the same directory.
   - It infers the parent AniDB anime ID from those local sibling records (ignoring temporary links created by this plugin itself so they never reinforce each other).
   - It parses the episode number/range from the filename using **`Shoko.Plugin.OfflineImporter.Abstractions`** when `Offline Importer` is installed and enabled (and falls back to built-in regex patterns otherwise).
   - It matches the parsed episode number/type against the local `IAnidbAnime.Episodes` list and emits a `ReleaseVideoCrossReference`—with **zero AniDB API calls**.

2. **Immediate visibility in Jellyfin (Shokofin)**
   - Once the local release link is saved, Shoko exposes the episode under the series immediately so Shokofin picks it up on the next Jellyfin library scan (including VFS mode).

3. **Automatic replacement when AniDB is updated**
   - Generated releases are tagged with the `interim://` ID prefix, `ProviderName = "Interim Release"`, `DeferToNext = true`, and `PreventRescan = false`.
   - `GetRescanDelay` schedules periodic re-checks through Shoko's built-in missing-release scanner (`ScanForMissingReleaseInfoAction`) using your configured interval (`RescanDelayHours`).
   - Once AniDB is reachable and returns an exact ED2K hash match, Shoko replaces the temporary interim release with official AniDB metadata automatically.

## Recommended Provider Priority

In Shoko's **Settings → Release Providers**, place:

1. **AniDB** (higher priority)
2. **Interim Release** (lower priority fallback)

That way, files already known to AniDB match immediately, while unknown or temporarily unmatchable files fall through to `Interim Release` for a provisional link and get upgraded on later rescans.

## Configuration

| Setting | Default | Description |
| --- | --- | --- |
| **Enable Automatic Matching** | `true` | Allow automatic release searches to create temporary sibling-based links. |
| **Use Offline Importer Parser** | `true` | Reuse parsing rules from `Shoko.Plugin.OfflineImporter` when installed; falls back to built-in regexes otherwise. |
| **Map Release Groups via Offline Importer** | `true` | Map parsed release group names via Offline Importer's local group list when available. |
| **Fallback to Parent Folder** | `false` | Check the immediate parent directory if no linked siblings exist in the file's own folder. |
| **Minimum Linked Siblings** | `1` | Minimum number of linked siblings agreeing on an AniDB anime ID. |
| **Require Single Series in Folder** | `true` | Only match if all linked siblings in the directory belong to the same AniDB anime ID. |
| **Store Existing ED2K Hash** | `true` | Include the video's local ED2K hash digest on the temporary release info. |
| **Rescan Delay (Hours)** | `12` | Hours before Shoko's scanner re-checks a temporary link against AniDB (`0` disables auto-rescan). |
| **Maximum Rescan Attempts** | `0` | Max automatic rescan attempts (`0` = unlimited). |

## Building

Requires the **.NET 10 SDK**.

```bash
dotnet restore
dotnet build -c Release
```

The built plugin is output to:

```text
source/Shoko.Plugin.InterimRelease/bin/Release/net10.0/
```

Copy the folder contents into Shoko Server's `plugins/Shoko.Plugin.InterimRelease/` directory and restart Shoko.

## Dependencies

- `Shoko.Abstractions` `6.0.0` (`ExcludeAssets="runtime"`)
- `Shoko.Plugin.OfflineImporter.Abstractions` `2.1.0` (optional plugin dependency `72a6ff39-2bff-534c-9216-d03cd38e7346` `^2.0.0`; ships its contract DLL so this plugin works with or without Offline Importer installed)
- `Shoko.BuildTools.Targets` `0.8.0` (build-time plugin identity metadata injection)
