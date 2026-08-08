# ThreatSense

ThreatSense is an ExileCore2 plugin for Path of Exile 2 that highlights dangerous monster affixes, spawned ground/effect hazards, and Amanamu's Void encounters with configurable world, minimap, and radar-style alerts.

## What It Does

- Loads bundled monster affix data from `data/monster_affixes.json`.
- Lets each monster affix be enabled or disabled individually.
- Scans nearby hostile monsters for `ObjectMagicProperties.Mods`.
- Draws configurable world-space warning circles around monsters with enabled dangerous affixes.
- Draws configurable world-space warning circles around spawned ground/effect entities such as volatiles, drowning orbs, Amanamu's Void / Lightless Wells, beacons/bearers, mana siphon, lightning mirage, storm herald effects, flamewalls, magma barrier, corpse detonation, burning/chilled/shocked ground, caustic ground, desecrated ground, and tar ground.
- Adds a dedicated Amanamu's Void overlay for Abyss rares: red `IN VOID - PULL`, green `OUTSIDE - KILL`, or purple `AMANAMU VOID` when the cloud state cannot be confirmed. It has its own draw distance, can draw a line from the rare to the detected void cloud, marks the rare on the small minimap or large map overlay with a high-contrast yellow/state-color ring, and can draw guide lines toward the rare.
- Tracks Abyss Pit minimap-icon entities (`AbyssPitActive` / `AbyssPitInactive`) in the current area and overlays a configurable `closed/found` counter on screen, with terrain/path fallback kept as experimental troubleshooting options.
- Supports optional labels, filled circles, scan interval, draw distance, circle thickness, and label scale.
- Recommended high-danger monster affixes and ground/effect rules are enabled by default, and every rule can still be toggled individually.
- Ground-effect rules can require a real `GroundEffect` component so common ground warnings use the game's exposed effect radius instead of a broad visual-path guess.

## Data

The plugin ships with its own data files under `data/`, plus
`data/data_manifest.json`. The manifest records the PoE2 patch baseline and
source references. It is logged at startup and a non-PoE2 manifest is rejected;
missing or malformed provenance never turns unknown runtime paths into safe
hazards.

Users do not need external game-data folders. When game data changes, update
the bundled data files and manifest, then release the plugin update. The
current reviewed baseline is PoE2 **0.5.4e**; runtime unknown-effect
collection remains the source of truth for paths not exposed by the local dump.

For maintainers, `tools/generate_monster_affixes.py` regenerates `data/monster_affixes.json` from the local game-file database used during development.

## Operation logic

`Initialise` loads the bundled affix/effect JSON and builds exact lookup tables.
`AreaChange` clears transient targets while preserving the required Abyss
continuity. Throttled `Tick` scans hostile monster mods, ground/effect paths,
Abyss pits, beacons, and Amanamu's Void state. Amanamu uses exact faction IDs,
the verified immunity buff, and cloud-distance evidence; unknown evidence stays
`Unknown` instead of being treated as safe or killable. `Render` draws warning
circles/labels, guide lines, radar/minimap marks, and the pit counter.

The plugin has no runtime network or game-data download path. See the
[central PoE2 report](../../README.md) and the
[audit](../../../docs/plugins/ThreatSense/AUDIT.md).
