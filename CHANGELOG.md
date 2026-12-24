# Changelog

All notable **fork-specific** changes to KrZ-W/Sonarr are documented here.
This changelog covers only what this fork adds on top of upstream Sonarr (v4) — it does
**not** reproduce [upstream's own changelog](https://github.com/Sonarr/Sonarr/releases).

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this fork's versioning is described in [FORK.md](FORK.md#versioning):
`v<upstream-version>+krzw.<N>`.

## [Unreleased]

_Nothing yet._

## [v4.0.20.3014+krzw.5] — based on Sonarr 4.0.20.3014

### Added

- **Missing Items Only indexers.** A per-indexer option (Newznab and Torznab, advanced, off by
  default) that keeps the indexer for filling gaps and rejects its releases when they would
  only replace existing files, in RSS and automatic searches alike; Interactive Search shows
  the rejection and still allows a manual grab. Stored as an indexer settings field, so it
  survives Prowlarr's application sync and needs no migration. See
  [docs/features/indexer-missing-only.md](docs/features/indexer-missing-only.md).

Container image: `ghcr.io/krz-w/sonarr:4.0.20.3014-krzw.5`.

## [v4.0.20.3014+krzw.4] — based on Sonarr 4.0.20.3014

### Changed

- **The image now reports the real version and runs as a production build.** Fork images used
  to report `10.0.0.x`, the placeholder in upstream's source, and a major version of 10 or more
  makes Sonarr treat itself as an unofficial development build. The build now stamps the
  upstream version the fork is based on (`4.0.20.3014`), as upstream's own CI does. What changes:
  - **HTTP redirects are followed by default**, so requests no longer fail with *Server
    requested a redirect ... while in developer mode*;
  - error reporting and analytics are no longer forced on (see the next point).
- **Analytics and error reporting to the upstream project are off in the image**
  (`SONARR__LOG__ANALYTICSENABLED=false`): a fork build should not report its errors to
  upstream. The variable overrides `config.xml`; set it to `true` in the container
  environment to hand control back to *Settings → General → Analytics*.
- **Updates are declared as managed by the image.** A `package_info` file makes
  *System → Status* show the fork version (`4.0.20.3014-krzw.4`, package author `KrZ-W`) and
  *System → Updates* point at the image instead of offering the built-in updater, which
  could otherwise have installed an upstream build over the fork.
- **Image layout:** the binaries live in `/app/bin` instead of `/app` (the only layout in
  which `package_info` is read). Volumes, ports and environment are unchanged; only something
  that calls `/app/Sonarr` or `/app/ffprobe` directly needs the new path.
- Image: the frontend build stage moves from `node:20.11.1` to `node:20.19.5` ahead of the next
  upstream rebase (current upstream lockfiles require node 20.19+; the Prowlarr fork's
  2.7.0 rebase failed on the old pin).
- CI: `docker-image.yml` builds only `personal/**`; topic-branch pushes no longer publish
  `:<branch>` / `sha-` images (use *Run workflow* on a branch when one is needed).

Container image: `ghcr.io/krz-w/sonarr:4.0.20.3014-krzw.4`.

## [v4.0.20.3014+krzw.3] — based on Sonarr 4.0.20.3014

### Fixed

- **Audio Language Verification never probed in Sonarr (F11b).** 0 of 22,408 episode files on
  sonarr-fr ever got a verification record while the same feature works in Radarr. The augmenter
  read the profile from `Series.QualityProfile.Value`, a `HasOne` lazy load that queries the row
  directly and bypasses `QualityProfileRepository.Query`, the only place that swaps the Id-only
  `CustomFormat` stubs (`CustomFormatIntConverter`) for the real formats. With no
  `Specifications` on any format item, "no language custom format → never probe" always won.
  `AugmentLanguageFromAudioProbe` now resolves the profile through `IQualityProfileService.Get`
  (hydrated) and falls back to the series' profile only when the service has none. Radarr is not
  affected in practice because its profiles carry a `Language` column that satisfies the fast
  path on its own; its custom-format branch has the same latent gap on `MovieRepository.Query`
  joins.
- **Upgrades wrote no `episodeFileDeleted` / Upgrade history rows and sent no delete webhooks
  (F11a).** Since the atomic-upgrade reordering the old row is deleted in `FinalizeUpgrade`,
  after the replacement row is added and `EpisodeService` re-points the episodes at it. The
  `EpisodeFile.Episodes` lazy load queries `WHERE EpisodeFileId = <old id>`, so resolved that
  late it is empty and both the history handler and the notification handler skip the file.
  `UpgradeMediaFileService.UpgradeEpisodeFile` now resolves the episodes before parking the
  file (and attaches the matching local episodes if the load is already empty).
- Tests: `AugmentLanguageFromAudioProbeFixture` (Id-only lazy profile still probes, language-free
  profile still skips, Contradiction trigger, service fallback), `UpgradeMediaFileServiceFixture`
  (episodes resolved before the add, delete event carries them, empty-load fallback),
  `HistoryServiceFixture` (one Upgrade row per episode, nothing without episodes).

## [v4.0.20.3014+krzw.2] — based on Sonarr 4.0.20.3014

### Fixed

- **Symlink Import Guard: every import path now refuses a symbolic link, and a link to the
  episode's own file counts as imported.** Incident 2026-11-02 on this stack: a single-episode
  seed payload that the seed pipeline had replaced by a link into the library was imported
  **as a 130-byte symlink** under the wrong episode. The decision spec was the only check, and the final
  Manual Import step (`ManualImport` command, UI or API) builds approved decisions without
  running the specs; a payload relinked between the decision and the copy slipped past it too.
  - One shared `SymlinkImportGuard` now backs three layers: the spec, a gate in
    `ImportApprovedEpisodes.Import` (the funnel every entry point uses: completed download handling,
    *Downloaded Episodes Scan*, library rescan, Manual Import) and a last check in the file mover right
    before the transfer, which throws `SymlinkImportSourceException` ("Failed to import …").
  - The reason now says what the link resolves to: `SourceIsSymlinkToLibraryFile` (… *which is
    already the library file of* `<Series> SxxEyy`) or `SourceIsSymlinkToCurrentFile` (… *the current
    file of this episode*); unknown targets keep `SourceIsSymlink`.
  - Queue items whose payload is a link to **that same episode's current file** no longer sit in
    *Import Pending* / *Import Blocked* forever: completed download handling marks the download
    imported (download history row, `DownloadCompletedEvent`, client removal per settings) and
    logs once at Info. Links to another episode's file stay blocked with the new, explicit reason.
  - Docs: `docs/features/symlink-import-guard.md` (layers, reasons table, already-imported rule).

## [v4.0.20.3014+krzw.1] — based on Sonarr 4.0.20.3014

### Changed

- **Rebased onto Sonarr 4.0.20.3014** (from 4.0.19.2979; 20 upstream commits, no conflicts
  in fork code). All fork features are unchanged, the fork's database migrations (218-220)
  and the build SDK pin are unaffected, and the fork commit hashes cited in
  `docs/features/*.md` were refreshed.
- **Upstream: Trusted Networks** (*Settings → General → Security*). Forwarded headers are
  now honoured only from the configured networks; upstream no longer trusts every private
  range (10/8, 172.16/12, 192.168/16, fc00::/7) or IPv6 link-local (fe80::/10) as a proxy. **Behind a reverse proxy with
  Authentication Required set to "Disabled for Local Addresses", add the proxy's network
  here, or LAN users get a login prompt.** Restart after changing it.
- **Upstream: Allowed Hosts** (opt-in hostname validation against DNS rebinding), plus a
  health warning while it is unset and authentication is not fully enabled. If you set it,
  list every name clients use: the browser's host name and the container names Prowlarr
  and other apps call. Restart after changing it.
- **Other upstream fixes:** zip-slip guard on archive extraction (backup restore); SQLite
  busy timeout raised to 1000 ms; unknown language ids stored in the database read as
  Unknown instead of failing; the free-space check runs only after the cheaper
  specifications pass; `.strm` / `.m3u` files are no longer probed; Jellyfin 12+, Emby,
  Freebox and Discord-timestamp fixes.

Container image: `ghcr.io/krz-w/sonarr:4.0.20.3014-krzw.1`.

## [v4.0.19.2979+krzw.25] — based on Sonarr 4.0.19.2979

### Added

- **Symlink Import Guard.** New import specification `NotSymlinkSpecification` rejects any
  import candidate whose source file is a symbolic link, with the permanent rejection reason
  `SourceIsSymlink` and the message `Source is a symbolic link → <resolved target>`; each
  rejection is logged at Warn with the link and its target. Applies to completed download
  handling, the Downloaded Episodes Scan command, the Manual Import listing and re-evaluation,
  and library rescans of untracked files. Hardlinks are not affected, and only the file itself
  is checked (no real-path rule, so in-folder Manual Import of real files is unchanged).
  Controlled by the new advanced Media Management setting **Reject Symbolic Links as Import
  Sources** (`rejectSymlinkImportSources`), **on by default** in this fork; turn it off for
  rclone / debrid setups whose downloads legitimately arrive as links. Motivated by the
  2026-10-04 incident where seed symlinks from a shared download folder were imported as
  upgrades and the episodes they pointed at were deleted (upstream sizes a link by its target
  and the Mono disk provider recreates the link instead of copying bytes). New
  `IDiskProvider.GetSymbolicLinkTarget` resolves relative, chained, broken and looping links.
  Docs: [docs/features/symlink-import-guard.md](docs/features/symlink-import-guard.md).

## [v4.0.19.2979+krzw.24] — based on Sonarr 4.0.19.2979

### Added

- **Per-Profile Size Limits.** Each item of a quality profile (a quality row or a group row)
  can now override the global Quality Definition size limits with its own `minSize`,
  `preferredSize` and `maxSize` in MB per minute (`/api/v3/qualityprofile` items; three
  inputs per row in the profile editor). `null` inherits the global value; `maxSize: 0`
  means unlimited in that profile. Resolution per field is
  *member override → group override → global definition*. Used by the grab-time size check
  (`AcceptableSizeSpecification`, still summing per-episode runtime for season packs) and by
  the release ordering's preferred-size comparison. The effective preferred size is clamped
  into the effective `[min, max]` window, so a profile that only caps `max` orders releases
  toward that cap and the ordering can never prefer a size the size check rejects, even after
  the global definitions change. Validation bounds every override to 0..1000 MB/min, checks
  `min ≤ preferred ≤ max` among the values set on the same item, and refuses an inverted
  effective `min`/`max` window with a message naming where each value came from. Moving a
  quality into a group in the editor clears its own overrides (the editor cannot show them
  there). Items are embedded JSON, so there is no migration and untouched profiles serialise
  unchanged.
  Docs: [docs/features/profile-size-limits.md](docs/features/profile-size-limits.md).

## [v4.0.19.2979+krzw.23] — based on Sonarr 4.0.19.2979

### Added

- **Grabbed Release Title.** The release title a file was grabbed under is now stored on the
  episode file (`GrabbedReleaseTitle`, migration 220) and exposed read-only on
  `GET /api/v3/episodefile` as `grabbedReleaseTitle`. It is captured at import from the grab
  history whenever the import has a tracked download behind it; a manual import with no download
  id leaves it null. The stored value is sanitised — trackers that put a whole description blob
  in the title (`...-PopHD\n\t\n\tTaille: 4 GB Seeders: 27 ...`) contribute only their first
  non-empty line, trimmed, with internal whitespace collapsed.
- **Optional scoring by the grabbed release title.** New advanced Media Management setting
  **Score Files by Grabbed Release Title** (`scoreFilesByGrabbedReleaseTitle`, default off). With
  it on, an existing file's custom formats are evaluated under the grabbed title, the scene name
  and the original file name as well as the title today's ladder picks, and the best one wins.
  A candidate only counts if it lowers **neither** the total custom format score **nor** the
  priority score (Priority Mode compares the priority score before quality, so a plain
  max-by-total could weaken the file on the axis read first and cause the re-grab this is meant
  to prevent). Since the incumbent is always a candidate, **neither score can ever decrease**.
  Everything but the release title — release group, languages, quality, size, indexer flags,
  release type, audio titles — is frozen across candidates.
  Applied at the grab-time upgrade decisions (`UpgradeAllowedSpecification`,
  `UpgradeDiskSpecification`), the import-time upgrade decision, the manual import listing and
  the episode file API resource. **Naming is deliberately excluded**: `EpisodeFileMovingService`
  passes `LocalEpisode.NamingCustomFormats`, which stays on the legacy ladder, so the
  `{Custom Formats}` token, `{Scene Name}`, `{Original Title}` and the rename preview are
  unchanged and turning the setting on never proposes a library-wide rename.
  With the setting **on**, the custom format list *and* the score reported on webhooks, Discord,
  custom scripts, the `ScriptImport` environment, the manual-import UI and the
  `downloadFolderImported` history row all follow the scoring ladder, so they stay consistent
  with each other; they may differ from what those surfaces reported before the setting was
  enabled. With the setting **off** (the default) nothing changes anywhere.
  Note that a higher file score can **block upgrades that were previously allowed** — that is
  the intended effect, and turning the setting back off restores the old behaviour.
- **`BackfillGrabbedReleaseTitles` command.** Manual, never scheduled, idempotent. Fills the
  column for files imported before the feature existed. Matching is oracle-first: the
  `downloadFolderImported` history row carries the imported file's id in `Data["fileId"]`, which
  is an exact link; when such a row exists but has no download id the file's real import was a
  manual import and the file is **skipped** rather than matched by time (on a real library that
  removes 38 of 39 measured misattributions). Only files with no `fileId`-bearing row fall back
  to the closest download-id bearing import within six hours of `DateAdded`. Download ids are
  compared case-insensitively. Logs `scanned / set / no-import-event / no-download-id / no-grab /
  unchanged`.

### Fixed

- **Grabbed Release Title: the reported custom formats now match the reported score.** The format
  list carried on `LocalEpisode` is the scoring ladder's list, so webhooks, Discord, custom
  scripts, the `ScriptImport` environment, the manual-import UI and the `downloadFolderImported`
  history row can no longer show a format list that cannot produce the score printed next to it.
  Naming keeps the legacy ladder through the new `LocalEpisode.NamingCustomFormats`.
- **Grabbed Release Title: no more needless audio-language probes at import.** The audio-probe
  augmenter's rejection predictor mirrored the old ladder while
  `MinimumCustomFormatScoreSpecification` had moved to the scoring one, so it predicted rejection
  for exactly the files the feature rescues and fired an unnecessary Whisper probe. It now
  predicts from the scoring ladder, and `AggregateReleaseInfo` runs at `Order 0` so the grabbed
  release title is always populated before the language aggregator reads it (it was tied at
  `Order 1`, leaving the ordering undefined).

## [v4.0.19.2979+krzw.22] — based on Sonarr 4.0.19.2979

### Added

- **Audio Track Retag: remux of non-MKV files.** New advanced setting **Non-MKV Files**
  (*Skip*, the default, unchanged behaviour: record `skipped-container` / *Remux to MKV then
  retag*) next to *Hardlinked Files*, on `/api/v3/config/mediamanagement` as
  `audioTrackRetagNonMkvMode` (`skip` / `remuxToMkv`). With *Remux* selected, a mistagged
  MP4/M4V/AVI (a verification record with at least one mismatched track) is **stream-copied**
  by the bundled `ffmpeg` (the same binary and process runner the verification clip extractor
  uses) into `<stem>.krzw-remux.tmp.mkv` in the same directory, with the corrected language
  of each mismatched audio track written in the same pass (`-map` per stream, `-c copy`,
  `-metadata:s:a:N language=<ISO 639-2>`, never a re-encode, no second `mkvpropedit` pass).
  Every video, audio, subtitle and attachment stream is kept; only streams Matroska cannot
  carry (MP4 timed text, `eia_608`, `xsub`, teletext, timecode/data) are dropped and logged;
  audio/video streams are never dropped, so a file ffmpeg refuses ends as `failed` with the
  ffmpeg stderr tail, never a half-converted library file. Free space for the full source
  size is checked first; the run is bounded by 10 × the verification *Timeout* (default 20
  min, floor 10 min). The result is verified with ffprobe (stream count, duration within 1 s
  of the source, requested tags present), then the source is parked as `.krzw-remux.bak`,
  the temp moved to `<stem>.mkv`, the backup deleted, and the file record updated
  (`RelativePath`/`Path` with the new extension, `Size`, `MediaInfo`, `Languages` by the
  existing reconcile rule) with `result = done`, `remuxed = true`,
  `originalContainer = "<ext>"`. The renamer's `EpisodeFileRenamedEvent + SeriesRenamedEvent` are raised so history,
  notifications (*On Rename*: webhook / cross-seed, Plex / Jellyfin / Emby library updates),
  extras and metadata see the new path. Any failure deletes the temp, restores the original
  from the backup when one was made, and records `failed`. A remux writes a brand-new file
  (link count 1) and only removes the library's own directory entry, so a hardlinked
  non-MKV source is remuxed whatever *Hardlinked Files* says and the seed keeps its bytes.
  The manual `RetagAudioTracks` command honours the setting.

### Changed

- Docs: the Audio Track Retag page and the FORK.md issue index now also cross-reference
  upstream [Radarr#6072](https://github.com/Radarr/Radarr/issues/6072) (open, retag
  downloaded files) and [Radarr#1976](https://github.com/Radarr/Radarr/issues/1976) (closed,
  wipe embedded file properties). Docs only.

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.22`.

## [v4.0.19.2979+krzw.21] — based on Sonarr 4.0.19.2979

### Fixed

- **Audio Track Retag: languages of unprobed tracks.** The verification record only covers the
  tracks the trigger probed (*Unknown* probes just the `und` tracks, *positive verification*
  just the expected-language ones). The post-retag reconciliation of `EpisodeFile.Languages` now
  counts every stream the record does not cover as its post-edit tag language, so an unprobed
  English track next to a rewritten one keeps English in the list. A test cross-checks the
  20-pair ISO 639-2 bibliographic table (the complete set the standard defines) against the
  file-naming map.

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.21`.

## [v4.0.19.2979+krzw.20] — based on Sonarr 4.0.19.2979

### Fixed

- **Audio Track Retag follow-ups.**
  - The ISO 639-2 code written to the track was picked by a reverse lookup of the file-naming
    B/T map, which has several bibliographic keys per language (`ger`/`gsw` → `deu`) and no
    defined order, so German could be written as `gsw`. The planner now has an explicit table
    of the 20 standard terminology→bibliographic pairs (`deu`→`ger`, `fra`→`fre`, `ces`→`cze`,
    `nld`→`dut`, `ell`→`gre`, `ron`→`rum`, `slk`→`slo`, `zho`→`chi`, ...), falling back to the
    terminology code; every pair is unit-tested.
  - The post-edit check indexed `MediaInfo.AudioLanguages`, which drops untagged streams, with
    the record's stream index over *all* audio streams; an untagged track ahead of the edited
    one shifted the comparison. It now reads one entry per stream through the same layout
    reader the verification feature uses.
  - `EpisodeFile.Languages` is no longer rebuilt from raw tags after a retag (that could introduce
    `Unknown` for an `und` track and drop the verified language of a track that had no ISO
    code). It is reconciled with the verification result: import languages, rewritten tracks
    counted as their detected language, `Unknown` never added; for the common case the list is
    unchanged by the retag.
  - When the platform cannot report a link count (non-Linux builds) and the import did not
    record a hardlink transfer, *Skip* mode now records `skipped-hardlinked` with
    `link count unavailable` instead of assuming the file is not linked; the manual command
    behaves the same.
  - The non-atomic fallback of *Copy then retag* (no `rename(2)`) no longer deletes the library
    file before moving the copy in: it parks the original as `.krzw-retag.bak`, moves the copy
    in, then drops the backup, and restores the original if the move fails.
  - Docs: the `tracks` field is documented as the planned edits (always recorded), the
    `skippedTracks` addition is documented; the new `en.json` keys are in alphabetical position.

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.20`.

## [v4.0.19.2979+krzw.19] — based on Sonarr 4.0.19.2979

### Added

- **Audio Track Retag.** The follow-up to Audio Language Verification, ported from the Radarr
  fork: after a successful import of a new download, the MKV audio tracks whose verified
  language differs from their tag (detection at or above the verification threshold) get a
  header-only `mkvpropedit --edit track:aN --set language=<ISO 639-2>` edit, so
  Plex/Jellyfin/Bazarr read the right language; the file is re-probed and
  `MediaInfo`/`Languages` updated. Every episode of a season pack is decided on its own record.
  Two advanced settings under *Audio Language Verification*: **Retag Audio Tracks** (default
  off) and **Hardlinked Files** = *Skip* (default) / *Copy then retag* (temp copy in the same
  folder, free-space check, retag the copy, atomic rename; the seed keeps its bytes) / *Retag
  in place* (a seeding torrent will fail hash checks). Outcome persisted as
  `EpisodeFile.AudioTrackRetag` (migration 219: `{mode, result:
  done|skipped-hardlinked|skipped-container|failed, tracks, skippedTracks, at, error}`),
  `done` is final; never on rescan/refresh/media-info update; non-MKV files untouched. Manual
  per-file command `RetagAudioTracks {episodeFileId}`, no library-wide task. `mkvpropedit`
  bundled in the image (only that MKVToolNix binary is kept) and resolved like `ffmpeg`. New
  `IDiskProvider.GetHardLinkCount` (Linux `stat`), import transfer mode recorded on
  `LocalEpisode` as the fallback hardlink hint. Docs:
  [features/audio-track-retag.md](docs/features/audio-track-retag.md).

### Changed

- Docs: the Audio Language Verification page and the FORK.md issue index now cross-reference
  upstream [Sonarr#8453](https://github.com/Sonarr/Sonarr/issues/8453),
  [Sonarr#7523](https://github.com/Sonarr/Sonarr/issues/7523), [Sonarr#5225](https://github.com/Sonarr/Sonarr/issues/5225)
  and [Radarr#11385](https://github.com/Radarr/Radarr/issues/11385). Docs only.

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.19`.

## [v4.0.19.2979+krzw.18] — based on Sonarr 4.0.19.2979

### Fixed

- **Audio Language Verification follow-ups.**
  - Settings saved through the API were written with the process culture, so in a
    comma-decimal locale (the image runs with `LANG=fr_FR.UTF-8` and real globalization) the
    confidence threshold was stored as `0,75`, read back as the `0.85` default and could
    never be changed. `ConfigService.SaveConfigDictionary` now writes and compares values
    with `InvariantCulture`; the threshold getter also accepts a value an older build wrote
    in the current culture. The same path fixes the Season Pack Upgrade threshold.
  - Failed probes were cached for 12 hours like successes, so a pack imported while Whisper
    was down was not re-probed on retry. Failures now expire after **15 minutes**.
  - The augmenter's history lookup ran outside its error handling; the whole augmenter is
    now guarded, so any exception logs one warning and the import falls through to the
    existing evidence.
  - *Timeout* is now a per-track **total**: the clip extraction gets at most a third of it
    and the detector call whatever is left, so a track can never take longer than the
    setting (it used to be two separate budgets). UI help text and docs updated.
  - The clip extractor reads the clip and locates the bundled `ffmpeg` through the disk
    provider, and its failure paths (ffmpeg missing, non-zero exit, timeout → process
    killed, temp file always deleted) are unit-tested.

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.18`.

## [v4.0.19.2979+krzw.17] — based on Sonarr 4.0.19.2979

### Added

- **Audio Language Verification.** Settings → Media Management gains an advanced
  *Audio Language Verification* section (Enable, Whisper Endpoint, Confidence Threshold
  `0.85`, Clip Offset `300` s, Clip Length `30` s, Verify Tagged Tracks `Never` / for
  release groups / `Always`, Timeout `120` s). At import, when an episode's audio-track
  language tags contradict the language claimed by the release name, folder, download
  client or grab history, are `und`/missing, or would drop the file below the profile's
  MinFormatScore through a language custom format, a 30 s clip of each suspicious track is
  sent to a self-hosted [whisper-asr-webservice](https://github.com/ahmetoner/whisper-asr-webservice)
  (`POST /detect-language`); a detection at or above the threshold outranks the MediaInfo
  tags. One probe per distinct track layout per download, so a season pack costs one probe
  per triggered track, not one per episode. The per-track outcome is stored on
  `EpisodeFile.AudioLanguageVerification` (migration 218, exposed read-only on
  `/api/v3/episodefile`) for the planned *Audio Track Retag* feature; rescans and
  media-info refreshes never re-probe or rewrite it. Files are never modified. A
  MinFormatScore rejection after a probe now reads "… Audio verified (detected en 0.97,
  en 0.94)". Any probe failure (endpoint down, timeout, ffmpeg error) logs one warning and
  the import proceeds exactly as before. Profiles without a language custom format never
  probe. Replaces the detection half of the external `frtag_rescue.py`. Image: `ffmpeg` is
  now symlinked into `/app` next to `ffprobe`. Docs:
  [features/audio-language-verification.md](docs/features/audio-language-verification.md).

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.17`.

## [v4.0.19.2979+krzw.16] — based on Sonarr 4.0.19.2979

### Added

- **IMDb Title Provider.** Settings → Metadata gains an *IMDb Title Provider* section
  (Enabled, Regions `CA,FR`, Languages `fr`, Refresh Interval 7 days) backed by a new
  `/api/v3/config/metadata` endpoint. A new scheduled task `ImdbTitleDatasetRefresh`
  downloads IMDb's `title.akas` dataset (conditionally on ETag / Last-Modified), streams
  the rows for the configured regions/languages into a local `imdb-akas.db` index (atomic
  replace, previous index kept on failure) and then adds every title a series is missing
  as a user scene mapping through the existing importer, keyed on the series' IMDb id.
  New series are synced on `SeriesAddedEvent` and after each metadata refresh; rows whose
  attributes say `literal` are skipped; the region lands in the mapping's comment. A
  health check warns while the feature is on but the index is missing or older than twice
  the interval. Replaces the external `process_akas_series.py` feeder. Docs:
  [features/imdb-title-provider.md](docs/features/imdb-title-provider.md).

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.16`.

## [v4.0.19.2979+krzw.15] — based on Sonarr 4.0.19.2979

### Changed

- Docs: every feature page gains an **Upstream** section cross-referencing the Sonarr
  issues it addresses, is adjacent to, or was declined as, and FORK.md gains an index table of
  those issues so people arriving from upstream can find the corresponding patch. Docs only.

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.15`.

## [v4.0.19.2979+krzw.14] — based on Sonarr 4.0.19.2979

### Fixed

- **Indexer cooldown: housekeeping no longer breaks on long custom schedules.** The daily
  "fix future status times" task indexed the *default* 10-entry table with the persisted
  escalation level; with a custom `IndexerCooldownPeriods` of more than 10 entries, an
  indexer at level 10+ made the task throw and abort for every indexer, every day. It now
  clamps the level and bounds `DisabledTill` with the **configured** schedule (previously a
  custom period above 60× the default at that level was clipped on restart). The setting is
  validated on save (whole non-negative minutes) instead of silently falling back to the
  default on negatives, decimals or text; parsing lives in one `IndexerCooldownPeriods`
  class shared by the status service, the housekeeper and the validator.
- **Audio Title: MediaInfo schema revision no longer collides with upstream.** The fork
  had bumped the revision 11 → 12 for `AudioTitles`; upstream's own next bump would have
  reused 12 and fork-probed files would never re-probe for it. The revision is back at
  upstream's 11 and files probed before audio titles were captured are detected by the
  missing `AudioTitles` list instead. Files already stamped 12 are unaffected.
- **Atomic upgrade imports: import scripts get `Sonarr_DeletedPaths` & co. again** (the
  list was only filled after the script had run), and a stale `*.krzw-upgrade-bak` left
  by an interrupted run is sent to the recycle bin instead of being deleted permanently.
- **Season-pack partial fill: the threshold percentage is validated** (0–100). Above 100
  could never accept a pack; below 0 always did.

### Changed

- Custom Format Priority: removed the unused "regular score" calculation left over from
  an earlier design (no behaviour change).
- Review note: unlike Radarr, Sonarr's extras cleanup on file deletion is synchronous, so
  the Radarr `krzw.3` same-name subtitle race does not exist here; no change was needed.

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.14`.

## [v4.0.19.2979+krzw.13] — based on Sonarr 4.0.19.2979

### Changed

- **User scene mapping import pipeline moved into Core**
  (`DataAugmentation/Scene/UserSceneMappingImportService`). The endpoint is now a thin
  controller; series resolution, the library-title guard, the loop and the counting
  previously lived in the API project, where the guard was untestable. Behaviour is
  unchanged for existing callers. Improvements that came with the move: a row that
  throws is reported in a new `seriesFailed` list and the request continues instead of
  returning HTTP 500 after partial inserts; requests are validated up front (max 5000
  series, 100 titles per series, 500 characters per title → HTTP 400); the summary
  gains `titlesGuardedLibrary`, `titlesConflictingMapping`, `titlesUnsearchable` and
  `titlesAlreadyPresent` (their sum is the existing `titlesSkipped`), sourced from a new
  `UpsertUserMappingsDetailed` that reports why each title was skipped; `titles` is
  accepted as an alias of `missingFrenchTitles`. Brings the Sonarr importer to the same
  shape as Radarr's krzw.2 refactor. See
  [docs](docs/features/user-scene-mappings.md#architecture).

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.13`.

## [v4.0.19.2979+krzw.12] — based on Sonarr 4.0.19.2979

### Changed

- **Fork markers:** every fork change to an upstream source file now carries a
  `krzw(<feature>)` comment (118 markers across 38 files; previously 3). Comment-only
  change, no functional difference. `git grep -n 'krzw('` lists them.
- **Upstream base confirmed and tagged:** the aggregate sits exactly on upstream
  `main` at `v4.0.19.2979` (`4ff1b7800`); that tag is now on the fork so
  `docs/releasing.md`'s base-version check works. Upstream `main` has not moved since,
  so no rebase was needed.
- **CI:** `docker-image.yml` now also builds `feat/**` branches; `docker-release.yml`
  only triggers on `v*krzw*` tags so a mirrored upstream tag can never publish a
  release image.
- **Repository hygiene:** default branch is `personal/all-features-main`; the 45
  upstream development branches that had been mirrored into the fork and 5 upstream
  leftovers with no fork commits were removed (they still exist on Sonarr/Sonarr);
  `origin/main`, `origin/develop` and `origin/v5-develop` are now current upstream
  mirrors instead of 2026-05 snapshots.
- Docs: `docs/releasing.md` and `FORK.md` no longer reference non-existent
  `upstream`/`myfork` remotes; the base-version check works on this clone; the marker
  convention is documented.

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.12`.

## [v4.0.19.2979+krzw.11] — based on Sonarr 4.0.19.2979

### Fixed

- **Stuck "Import Pending" self-heal now actually reaches `ImportPending` items.**
  krzw.10 placed the revert inside `CompletedDownloadService.Check`, but the download
  monitor only calls `Check` for `Downloading`/`ImportBlocked` items; `ImportPending`
  items are routed to `Import` on every run instead, so only the `ImportBlocked` half
  of the fix was live. The same guard now sits at the top of `Import`: a client item
  no longer reported `Completed` reverts to `Downloading` with its stale warnings
  cleared, before any import is attempted. See
  [docs](docs/features/completed-download-handling.md#stuck-import-pending-self-heal).

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.11`.

## [v4.0.19.2979+krzw.10] — based on Sonarr 4.0.19.2979

### Fixed

- **Downloads permanently stranded in "Import Pending" (mark-failed mid-download):** a
  transient completed-state misread from the download client (seen during external
  recheck/relocate operations) moved a still-downloading item to `ImportPending` /
  `ImportBlocked` with a stale import warning attached. Once there, the item never
  recovered — the completed-download check returns early for any item the client no
  longer reports as `Completed`, so the state and its warning persisted while the
  download was still running, and external queue cleaners read that warning as a failed
  import and marked the grab failed mid-download. Such items now self-heal on the next
  refresh: the state reverts to `Downloading` and the stale warnings are cleared until
  the client actually reports the download complete. Settled states (`Imported`,
  `Failed`, `Ignored`) are left untouched. See
  [docs](docs/features/completed-download-handling.md#stuck-import-pending-self-heal).

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.10`.

## [v4.0.19.2979+krzw.9] — based on Sonarr 4.0.19.2979

### Fixed

- **Phantom empty slots on failed upgrade imports (data loss):** an upgrade import
  deleted the existing file and its DB row *before* moving the replacement into the
  library, so any failure after that point (destination error, crash, DB write failure)
  destroyed the old file while importing nothing — with no recycle bin configured, the
  loss was permanent. Triggered at scale on 2026-08-30 when a CF score change queued
  ~1000 upgrade grabs: 242 `episodeFileDeleted`/Upgrade events, only 27 imports. The
  ordering is inherited from upstream; the fork's priority-CF upgrades made it fire
  constantly. Upgrades are now **atomic**: the existing file is parked aside (renamed),
  the replacement is imported and committed, and only then is the original recycled —
  any failure restores the original and returns a moved replacement to the download
  folder. See [docs](docs/features/atomic-upgrade-imports.md).
- **Manual Import no longer 500s on stale file rows:** a database-referenced episode
  file missing from disk made the Manual Import listing throw a fatal
  `FileNotFoundException`; it now logs a warning and lists the item with its last-known
  size.

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.9`.

## [v4.0.19.2979+krzw.8] — based on Sonarr 4.0.19.2979

### Fixed

- **Library rescans no longer reject existing files below the minimum CF score.**
  The fork's import-time `MinFormatScore` enforcement also ran on unmapped files
  already inside a series folder during a disk rescan; a file scoring below the
  profile minimum was rejected on every rescan and never mapped into the database
  (present on disk, invisible to Sonarr, episode still treated as missing).
  Existing files now skip the check, matching the convention of the other
  import-gatekeeping specs. Enforcement on the download/import path is unchanged.
- **Regional-language unit test updated.** `IsoLanguagesFixture` still asserted
  `fr-CA` is an invalid code, contradicting the fork's `en-CA`/`fr-CA` entries;
  the case is now a positive French/English mapping test.

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.8`.

## [v4.0.19.2979+krzw.7] — based on Sonarr 4.0.19.2979

### Fixed

- **Curly double quotes no longer fold to apostrophe.** `"Mon Titre"` (U+201C/201D)
  was folded to `'Mon Titre'` instead of `"Mon Titre"`, producing a search term
  indexers would never match.
- **Modifier-letter apostrophe (U+02BC) is now folded.** Titles using the
  typographically correct apostrophe `ʼ` (common in transliterated names) were
  silently rejected because the character's code point exceeds Latin-1.

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.7`.

## [v4.0.19.2979+krzw.6] — based on Sonarr 4.0.19.2979

### Fixed

- **User scene mapping import robustness:** the collision guard no longer calls the
  series lookup that throws `MultipleSeriesFoundException` when two library series
  share a clean title (The Office UK/US) — one such title used to abort the whole
  import with a 500 after earlier series had already been inserted. The library is
  now read once per request and compared directly, which is also fewer queries than
  the previous per-title lookup.
- **Guard now compares what is actually stored.** It cleaned the raw title while the
  row stored the folded spelling, so ligature titles (`Cœur…` vs `Coeur…`) could slip
  past and hijack an existing series' parsing.
- **Parse terms follow upstream's convention** (derived from `Title`), with a second
  row inserted for the folded spelling when it differs, so releases named either way
  resolve. Import summaries count titles, not rows.
- **Typography folding is category-based** (`\p{Zs}`, `\p{Pd}`, `\p{Pi}\p{Pf}`) plus
  explicit ligatures, covering characters the hand-written list missed (narrow
  no-break space, non-breaking hyphen). A title still unsearchable after folding is
  skipped with a warning instead of stored as a row that never contributes a query.

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.6`.

## [v4.0.19.2979+krzw.5] — based on Sonarr 4.0.19.2979

### Added

- **User scene mappings:** new `POST /api/v3/scenemapping/user/import` endpoint
  bulk-upserts missing French/Quebec series titles as `Type=User` scene mappings
  from the curated dataset format
  (`[{tvdbId, imdbId, seriesTitle, year, missingFrenchTitles:[{title, region}]}]`);
  idempotent, library series only, `region` stored in the mapping comment, returns
  an added/skipped/not-found summary. User rows are refresh-proof by design (mapping
  updates clear per provider type only), participate in search scene titles, release
  parsing, and import identification, and show on the series page's Alternate Titles
  list. Search terms are normalized to Latin-1 (`œ→oe`, `’→'`, `—→-`) so the
  scene-name search filter keeps them; titles colliding with another series' parse
  term are refused to protect release parsing. See
  [features/user-scene-mappings.md](docs/features/user-scene-mappings.md).

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.5`.

## [v4.0.19.2979+krzw.4] — based on Sonarr 4.0.19.2979

### Fixed

- **Priority CF upgrades respect Upgrades Allowed:** a profile with upgrades disabled
  no longer auto-replaces files when a release carries a higher priority CF score.
  (Import stays permissive, matching upstream: the flag is a grab-side gate.)

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.4`.

## [v4.0.19.2979+krzw.3] — based on Sonarr 4.0.19.2979

### Fixed

- **Season-pack partial fill:** unmonitored missing episodes no longer count as
  fillable (a pack is never grabbed just to fill episodes you opted out of), and in
  `Any`/`Threshold` mode a missing episode no longer counts for a release that was
  previously grabbed and imported without producing a file for it — ending the
  re-grab-the-same-pack-every-RSS-sync loop. Failed downloads still retry as before.
  See [docs](docs/features/season-pack-partial-fill.md).
- **CI:** a manual `docker-release.yml` dispatch now checks out the requested tag —
  previously it built the default branch HEAD but published it under the release tag,
  silently mislabeling an immutable release image. The image's `revision` label now
  records the actually-built commit.
- **Tests:** removed an unused using directive that broke the test build (`IDE0005`).

### Docs

- The VFQ audio-title guide now prescribes a **separate** `VFQ (Audio)` custom format
  with a negated title condition — combining Audio Title and Release Title conditions
  in one format matches nothing at grab time (conditions AND by type group).
- The CDH interval is documented as **API-only** (`checkForFinishedDownloadInterval`);
  it never had a Settings UI field.
- Refreshed post-rebase `Source` hashes, fixed stale tag/image version examples, and
  added a mandatory image boot-test step to the release procedure.

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.3`.

## [v4.0.19.2979+krzw.2] — based on Sonarr 4.0.19.2979

Docker image fix only — no source or feature changes.

### Fixed

- **Container crash-loop at startup** (`FileLoadException` for
  `System.Text.Encoding.CodePages` / `Microsoft.Extensions.*`). The Dockerfile built with
  the *latest* .NET 6 SDK, which resolved Sonarr 4.0.18+'s out-of-band package references
  to net7/net8 assets that can't load on the net6 runtime. Pinned the build to the exact
  upstream toolchain — **SDK 6.0.405**, framework-dependent (upstream's `SelfContained=false`)
  — so the correct net6.0 assets are bundled. Image now boots (`/ping` → OK).

Use `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.2` — `4.0.19.2979-krzw.1` is broken.

## [v4.0.19.2979+krzw.1] — based on Sonarr 4.0.19.2979

Maintenance release — rebased the fork onto upstream Sonarr **4.0.19.2979** (from `4.0.17.2950`).
All fork features carry forward unchanged; the rebase was clean (no conflicts). The full feature set is unchanged
from the previous release (below).

### Changed

- Rebased onto upstream Sonarr **4.0.19.2979** (from 4.0.17.2950), picking up upstream's fixes
  between those versions. No fork feature behavior changed.

Container image: `ghcr.io/krz-w/sonarr:4.0.19.2979-krzw.1`.

## [v4.0.17.2950+krzw.1] — based on Sonarr 4.0.17.2950

First documented fork release. Bundles every feature currently merged into
`personal/all-features-main`. Container image:
`ghcr.io/krz-w/sonarr:4.0.17.2950-krzw.1`.

### Added

- **Custom Format Priority Mode** — a per-custom-format **Priority** checkbox in the
  quality-profile editor. Priority CFs are compared *before* quality, so a language
  CF (e.g. VFQ) can win over a higher-quality release while still allowing quality
  upgrades within the same priority tier. Honored at grab, upgrade, and import.
  See [docs](docs/features/custom-format-priority-mode.md).
- **"Audio Title" custom format condition** — a new regex condition matching against
  each audio stream's title tag. Audio-track titles are now captured into
  `MediaInfoModel.AudioTitles`, enabling content-based VFQ detection for releases
  scene-named only "FRENCH". See [docs](docs/features/vfq-audio-title-detection.md).
- **Season-Pack Partial Fill** — an opt-in **Allow Season Pack Upgrades** setting
  (`All` / `Threshold` / `Any`, default `All` = unchanged) in *Settings → Media
  Management*, letting a full-season pack fill missing episodes / upgrade some
  episodes instead of being rejected all-or-nothing. Also lets a single-episode
  interactive search grab a matching full-season pack.
  See [docs](docs/features/season-pack-partial-fill.md).
- **Configurable Completed Download Handling interval** — a configurable CDH run
  interval (default 1 min; API-only, `checkForFinishedDownloadInterval` on
  `/api/v3/config/downloadclient`, no UI field), plus per-run start/duration
  logging, so a slow or hung CDH no longer silently starves manually-queued disk
  commands. See [docs](docs/features/completed-download-handling.md).
- **Configurable indexer cooldown** — `IndexerCooldownPeriods` (CSV of minutes) in
  *Settings → Indexers → Options (advanced)*, replacing the hard-coded escalation
  schedule for indexers only. See [docs](docs/features/configurable-indexer-cooldown.md).
- **Docker image + GHCR publishing** — multi-stage `Dockerfile` (.NET 6),
  LinuxServer.io-compatible entrypoint (PUID/PGID/TZ/UMASK, `/config` volume, port
  8989), and a GitHub Actions workflow that pushes to `ghcr.io/krz-w/sonarr`.
  See [docs](docs/features/docker-deployment.md).

### Changed

- Initial **grab/release selection** now ranks the priority-CF tier ahead of quality
  (`DownloadDecisionComparer`), matching the upgrade path. Backward compatible: with
  no CF flagged Priority, scores are 0 and ordering is unchanged.
- **Import-side upgrade decisions** mirror the grab-side priority-first logic, so a
  file grabbed for a priority language is no longer refused at import by a
  quality-only check.
- **Priority-upgrade rejection messages** now list the matched custom formats and
  absolute scores for both the new and existing file (previously only a delta).
- **MediaInfo schema** bumped 11 → 12 (CURRENT and MINIMUM) so existing files
  re-probe and gain `AudioTitles` on the next library scan.

### Fixed

- **MinFormatScore is now enforced at import time** (mirrors the grab-side
  `CustomFormatAllowedByProfileSpecification`). Adds the `CustomFormatMinimumScore`
  rejection reason. Because Sonarr has **no profile Language field**, custom formats
  are the only language lever — so this is what keeps a wrong-language file out of the
  library once its CF score drops below the profile minimum.
- **Regional language parsing** — added `en-CA` and `fr-CA` entries to `IsoLanguages`
  so regional tags in release filenames/subtitles (e.g. `FRENCH-CA`) parse correctly.
- **ffprobe is bundled** in the Docker image (ffmpeg apt package + symlink to
  `/app/ffprobe`); imports no longer fail at sample-detection with
  "Cannot determinate if file is a sample".
- **`groupadd`/`useradd` use `-o`** so PUID/PGID can reuse an existing GID/UID;
  fixes container start failure when `PGID=100` collides with Debian's `users` group.

[Unreleased]: https://github.com/KrZ-W/Sonarr/compare/v4.0.20.3014+krzw.5...HEAD
[v4.0.20.3014+krzw.5]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.20.3014%2Bkrzw.5
[v4.0.20.3014+krzw.4]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.20.3014%2Bkrzw.4
[v4.0.20.3014+krzw.3]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.20.3014%2Bkrzw.3
[v4.0.20.3014+krzw.2]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.20.3014%2Bkrzw.2
[v4.0.20.3014+krzw.1]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.20.3014%2Bkrzw.1
[v4.0.19.2979+krzw.25]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.25
[v4.0.19.2979+krzw.24]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.24
[v4.0.19.2979+krzw.23]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.23
[v4.0.19.2979+krzw.22]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.22
[v4.0.19.2979+krzw.21]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.21
[v4.0.19.2979+krzw.20]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.20
[v4.0.19.2979+krzw.19]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.19
[v4.0.19.2979+krzw.18]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.18
[v4.0.19.2979+krzw.17]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.17
[v4.0.19.2979+krzw.16]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.16
[v4.0.19.2979+krzw.15]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.15
[v4.0.19.2979+krzw.14]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.14
[v4.0.19.2979+krzw.13]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.13
[v4.0.19.2979+krzw.12]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.12
[v4.0.19.2979+krzw.11]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.11
[v4.0.19.2979+krzw.10]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.10
[v4.0.19.2979+krzw.9]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.9
[v4.0.19.2979+krzw.8]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.8
[v4.0.19.2979+krzw.7]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.7
[v4.0.19.2979+krzw.6]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.6
[v4.0.19.2979+krzw.5]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.5
[v4.0.19.2979+krzw.4]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.4
[v4.0.19.2979+krzw.3]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.3
[v4.0.19.2979+krzw.2]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.2
[v4.0.19.2979+krzw.1]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.19.2979%2Bkrzw.1
[v4.0.17.2950+krzw.1]: https://github.com/KrZ-W/Sonarr/releases/tag/v4.0.17.2950%2Bkrzw.1
