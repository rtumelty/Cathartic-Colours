# ADR-013 — Palette maps over neutral colour values

| Field | Value |
|---|---|
| Status | Accepted (Ronan, 2026-12-12) |
| Date | 2026-12-12 |
| Roadmap id | [CC-075](https://github.com/rtumelty/Cathartic-Colours/issues/178) |
| Supersedes | [ADR-012](ADR-012-paint-colour-names.md) (the naming part; its value-keyed conversion approach still applies) |

## Context
CC-075.1 renamed the block colours in code to paint names (ADR-012). During CC-075.3 Ronan asked for paint and light colours to be a player setting, toggled in a menu. The values and rules are the same in both: three primaries are bits 1, 2 and 4, a mix is their OR, and 7 is all three. Only what a value is called and how it looks differ. In both schemes value 1 is red and value 4 is blue; value 2 is yellow in paint and green in light, so every mix differs too.

## Options
1. **Keep the paint names in code, with a light display map.** Small change, but the code would call value 2 "Yellow" while a light player sees green, and every later feature would have to remember that.
2. **Neutral names in code, with a palette map per scheme (chosen).** The enum names say which primaries make a value; each palette map gives every value its render colour and display name. Code never assumes a scheme.
3. **Two enums, one per scheme.** Duplicates every switch and table; rejected.

## Decision
- `BlockColor` values keep their numbers and take neutral names: `PrimaryA 1, PrimaryB 2, PrimaryC 4, MixAB 3, MixAC 5, MixBC 6, All 7` (`None 0` unchanged). Renamed with the same one-pass, value-keyed scripts as CC-075.1. `BoardStyle`'s shape fields follow (keyed by value, asset keys rewritten).
- A **palette map** gives each value a render colour and a display name. Both maps live in the one `ColorProfile` asset (`paintMappings`, `lightMappings`; Ronan, 2026-12-12, at CC-075.4, instead of one asset per scheme: no scene or prefab wiring, and a save's recorded profile name doesn't decide the colours). The maps (paint: Red, Yellow, Blue, Orange, Purple, Green, Rainbow; light: Red, Green, Blue, Yellow, Magenta, Cyan, Rainbow). Paint has Ronan's candidate C, Light the colours shipped before CC-075. Value 7 draws as the rainbow tile in both (Ronan, 2026-12-12).
- A **colour scheme** setting (`Paint` or `Light`, default Paint) picks the active palette map. Player-facing text that names colours (help text, menu descriptions) is built from the active map's names.
- The toggle's place in the menus and how the setting is stored are decided in the menu overhaul ([CC-055](https://github.com/rtumelty/Cathartic-Colours/issues/118)) (Ronan, 2026-12-12). CC-075 delivers the setting and its effect, not the menu control.
- Test notation keeps the paint letters `R Y B O P G A` as a fixed notation for the values, whatever palette is on screen.

## Consequences
- A second wide rename, with the same risks as CC-075.1 (hashes and the whole suite prove nothing changed).
- Saves, the recorded-game hashes and the colour profile data store numbers, so nothing on disk changes meaning.
- Adding a palette later (for example a colour-blind palette) is a new map field and a scheme value.
