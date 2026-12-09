# NewFolder3 (modified fork)

This is a **modified version** of [transparent-duck/NewFolder3](https://github.com/transparent-duck/NewFolder3), a Dalamud plugin for FFXIV deep-dungeon (Pilgrim's Traverse / Palace of the Dead) treasure farming automation. Published under **GPL v3** — see `LICENSE`.

Upstream repository: https://github.com/transparent-duck/NewFolder3

This source tree corresponds to the binary distributed via the `pluginmaster.json` of [ShiinaShiro7/DalamudPlugins](https://github.com/ShiinaShiro7/DalamudPlugins) (entry `NewFolder3`). Currently based on upstream **0.7.55.24** (commit `0429b01`) with the fork modifications reapplied on top (the upstream 0.7.55.19 restructuring made a direct merge impractical, so the changes were re-implemented on the new codebase).

## Modifications in this fork

- **Simplified Chinese UI**: upstream ships Traditional Chinese text; this fork converts all user-facing text to Simplified Chinese.
- **Bundled detailed-map catalogs**: signed detailed-map catalogs (Pilgrim's Traverse floors 21-30, 31-40) are bundled under `data/DetailedMapCatalogs/` and seeded into `pluginConfigs/NewFolder3/DetailedMapCatalogs` at startup (fill-gaps only, never overwrites). Public builds have no online catalog service endpoint, so bundled files are the only distribution path. See `shared/DeepDungeon.Fsd/Dalamud/Fsd/GameState/DetailedMapBundledSeeder.cs`.
- **Offline detailed-map usage**: `DetailedMapCatalogManager` and the UI gate detailed-map availability on the online service; this fork additionally accepts a locally installed catalog (`HasInstalledCatalog`), so seeded catalogs are usable fully offline.
- **Failure recovery loop**: on duty failure / abort / incomplete runs, FSD deletes the owned save and re-enters at the start floor instead of stopping (`FarmingSessionPolicy.cs`), with a 3-consecutive-failure fuse (`FarmingScenario.cs`, consecutive counting in `FarmingSession.cs`). `HoldOnFailure` still takes precedence.

Upstream's own fixes are preferred where they exist: the save-reset menu selection upstream (client-localized text matching via `PtEntryText`) replaces this fork's earlier index-based workaround, and upstream's rewritten target suppression / exit-prompt handling supersede earlier fork fixes. Boss movement uses upstream's built-in encounter engine; no BossMod integration remains.

## Build dependencies

- `third_party/OmenTools` is a git submodule pointing to the public repo https://github.com/AtmoOmen/OmenTools.git (pinned commit `6b8f1244bee6a8eca741b8c27e1cfc229ceef66c`). Clone with `--recurse-submodules` or run `git submodule update --init`.
- `global.json` in this fork pins .NET SDK `10.0.401` (upstream pins a preview SDK).

## License

GPL v3, same as upstream. See `LICENSE`. Modifications by ShiinaShiro7.
