# Missing Items Only Indexers

> **Status:** stable · **Since:** `v4.0.20.3014+krzw.5` · **Surface:** Settings → Indexers → edit a Newznab or Torznab indexer (advanced) → *Missing Items Only*, field `missingItemsOnly` on `/api/v3/indexer`

## What it does

Marks an indexer as usable **only to fill gaps**. A release from that indexer is rejected when it
would only replace files the library already has, so the indexer is never used for upgrades.

## Why it exists

Some indexers are worth using to find something that is missing but too costly to use for
upgrades: a tracker with a tight ratio, for example, where every quality upgrade and every
re-grabbed season pack is download that has to be seeded back. Before this option the only
choices were "enabled" (missing items and upgrades alike) or "disabled".

## Configuration

Settings → Indexers → edit the indexer → show advanced:

| Setting | Default | Meaning |
|---|---|---|
| **Missing Items Only** | off | Only grab from this indexer when at least one episode in the release has no file yet. |

Available on **Newznab** and **Torznab** indexers, which covers every indexer Prowlarr syncs.
Through the API it is the `missingItemsOnly` entry of the indexer's `fields`.

## Behavior

- **The rule.** A release is rejected only when **every** episode it maps to already has a file. A season pack that covers at least one episode without a file stays allowed, and it will then also replace the episodes it covers that already had one.
- **Where it applies.** It is a normal decision-engine specification
  (`IndexerMissingItemsOnlySpecification`), so it covers RSS sync and every automatic search.
  In Interactive Search the release is listed with the rejection *Indexer … is limited to
  missing items …* and can still be grabbed by hand.
- **Propers and repacks** from a limited indexer are upgrades like any other and are rejected.
- **Off by default, and inert when off.** The indexer is only looked up when the release would
  replace existing files, and nothing changes for indexers without the flag.

## Prowlarr sync

The option is stored as an indexer **settings field**, not as a column, on purpose. When
Prowlarr syncs an indexer to Sonarr it rebuilds the definition but keeps every remote field it
does not manage itself, so the flag survives an application sync. No database migration is
involved.

It is lost only when Prowlarr **removes and re-creates** the indexer in Sonarr (the remote
indexer was deleted, or its categories no longer match): the new indexer starts with the option
off.

## Source

`Indexers/IMissingItemsOnlyIndexerSettings.cs`, `Indexers/Newznab/NewznabSettings.cs`,
`Indexers/CachedIndexerSettingsProvider.cs`,
`DecisionEngine/Specifications/IndexerMissingItemsOnlySpecification.cs`,
`DecisionEngine/DownloadRejectionReason.cs` (`IndexerMissingItemsOnly`); tests in
`DecisionEngineTests/IndexerMissingItemsOnlySpecificationFixture.cs`.
