# KrZ-W/Sonarr Documentation

Documentation for the KrZ-W fork of Sonarr (v4). For the high-level overview and
versioning scheme, see [`../FORK.md`](../FORK.md). For the release history, see
[`../CHANGELOG.md`](../CHANGELOG.md).

## User Guide

- **[User Guide](user-guide.md)** — task-oriented walkthroughs. Start here if you just
  want to *use* a feature ("make VFQ win over higher-quality audio", "fill a partial
  season from a pack", "run the fork in Docker").

## Feature Reference

| Feature | Summary |
|---|---|
| [Custom Format Priority Mode](features/custom-format-priority-mode.md) | Per-CF "Priority" flag: language beats quality, with downgrade protection |
| [VFQ Audio-Title Detection](features/vfq-audio-title-detection.md) | "Audio Title" CF condition reads audio-track titles for content-based VFQ grading |
| [Import-time Enforcement](features/import-time-enforcement.md) | MinFormatScore enforced at import, not just grab |
| [Atomic Upgrade Imports](features/atomic-upgrade-imports.md) | Existing file survives unless the replacement import fully commits; failed upgrades restore everything |
| [Season-Pack Partial Fill](features/season-pack-partial-fill.md) | Full-season packs can fill missing / upgrade some episodes |
| [Audio Language Verification](features/audio-language-verification.md) | Whisper-backed audio language probe at import when tags contradict the claim / are unknown / would cause a rejection; verified languages outrank tags, one probe per layout per season pack, outcome stored per track |
| [Audio Track Retag](features/audio-track-retag.md) | Post-import header-only `mkvpropedit` rewrite of the mistagged MKV audio-track language tags from the verification record, per episode; hardlink-aware modes, outcome stored per file, manual per-file command |
| [Grabbed Release Title](features/grabbed-release-title.md) | The release title a file was grabbed under is stored on the file and, opt-in, used to score its custom formats when it beats the scene name / original file name; scores can only go up, naming is unchanged, manual backfill command |
| [Per-Profile Size Limits](features/profile-size-limits.md) | Each quality profile can override the min / preferred / max MB-per-minute size limits of any quality or group it contains; UI inputs in the profile editor, no migration |
| [Missing Items Only Indexers](features/indexer-missing-only.md) | Per-indexer option (Newznab / Torznab): releases from the indexer are rejected when they would only replace existing files, so it fills gaps but is never used for upgrades. |
| [Symlink Import Guard](features/symlink-import-guard.md) | Import candidates that are symbolic links are rejected on every import path (reason names the link target and, when known, the library file it is; a link to the episode's own current file counts as imported), hardlinks unaffected; setting on by default, off for rclone / debrid setups |
| [User Scene Mappings](features/user-scene-mappings.md) | Bulk-import missing FR/QC series titles as `Type=User` scene mappings (refresh-proof by design); JSON import endpoint |
| [IMDb Title Provider](features/imdb-title-provider.md) | Downloads IMDb's alternative-title dataset on a schedule and feeds the missing French/Quebec series titles into the user scene-mapping importer automatically; no external scripts |
| [Completed Download Handling](features/completed-download-handling.md) | Configurable CDH interval + per-run logging + stuck `ImportPending` self-heal |
| [Regional Language Parsing](features/regional-language-parsing.md) | `en-CA` / `fr-CA` parsing entries |
| [Configurable Indexer Cooldown](features/configurable-indexer-cooldown.md) | Editable indexer back-off/escalation schedule |
| [Docker / GHCR Deployment](features/docker-deployment.md) | LinuxServer.io-style image published to GHCR |

## Maintainer

- **[Releasing](releasing.md)** — how to cut a versioned release (tag → image → GitHub release).

## Conventions used in these docs

- **"Grab time"** = when Sonarr decides which release to download.
- **"Import time"** = when a downloaded file is evaluated and moved into the library.
- **CF** = Custom Format.
- This fork targets the Sonarr **v4** line.
