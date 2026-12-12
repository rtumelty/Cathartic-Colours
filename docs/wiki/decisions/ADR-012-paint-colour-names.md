# ADR-012 — Name the block colours after paint, not light

| Field | Value |
|---|---|
| Status | Superseded in part by [ADR-013](ADR-013-palette-maps.md) (2026-12-12): neutral names in code with palette maps; the value-keyed rename approach still applies |
| Date | 2026-12-11 |
| Roadmap id | [CC-075](https://github.com/rtumelty/Cathartic-Colours/issues/178) |
| Supersedes | — |

## Context
The colour modes combine colours as bits: primaries 1, 2 and 4, a mix is the OR of its parts, and 7 is all three (`Simulation/BlockColor.cs`, `Simulation/ColorBits.cs`). The enum names the values as light: Red 1, Green 2, Blue 4, Yellow 3, Magenta 5, Cyan 6, White 7. CC-075 changes what players see to paint mixing (Red, Yellow, Blue primaries; Orange, Purple, Green mixes; Rainbow for all three). The values and the rules stay as they are.

The names reach a long way:
- about 350 `BlockColor.<name>` references in 34 files (Simulation, ECS, Presentation, save, tests);
- the board notation letters `R G B Y M C W` used in hundreds of test boards (`TestBoards`, `BoardNotation`, `BoardStepTestWorld`), the state probe's tokens (`DevStateProbe.ColorLetter`) and the test-plan cases;
- the per-colour shape fields of `BoardStyle` (`redShape`, `greenShape` … `whiteShape`), serialized by name in `DefaultBoardStyle.asset`;
- the wiki: merge-rules, configuration, presentation, save-system, ADR-008, the test plan.

Saves store the numbers (`JsonUtility` writes enums as integers), the colour profile asset stores the numbers, and the recorded-game hashes cover bytes, so none of those depend on the names.

**The trap:** "Green" names value 2 today and value 6 after a paint rename. Any text-level search and replace, any notation string such as `"Gs"`, and the `greenShape` key in the asset would silently move to the other value.

## Options

### Option A — Rename to the paint names
- **Description:** Red 1, Yellow 2, Blue 4, Orange 3, Purple 5, Green 6, Rainbow 7. Notation letters `R Y B O P G A` (`A` for all three, since `R` is taken). Done in one step with a symbol-aware rename, before any visual change.
- **Pros:** code, screen, tests, wiki and the next features (CC-076 shapes, CC-056 tap popup, CC-078 hints) all use one set of names. No translation layer to maintain.
- **Cons:** wide change. Green changing value is a trap for old notes, branches and anyone's memory of the code. Needs care with the asset's field keys.

### Option B — Keep the light names, add a display map
- **Description:** the enum stays; one helper maps each value to its on-screen name, and all text uses it.
- **Pros:** small and safe; no test or asset churn.
- **Cons:** the code says Green where the screen says Yellow, permanently. Every later feature and test-plan reader has to translate, and mistakes will be plausible-looking.

### Option C — Neutral bit names plus a display map
- **Description:** `Primary1`, `Primary2`, `Primary4`, `Mix3`, `Mix5`, `Mix6`, `All`.
- **Pros:** no colour word can be wrong if the palette changes again.
- **Cons:** as wide as A, and harder to read than either.

## Decision
**Option A** (Ronan, 2026-12-11). The game's teaching features that follow (CC-076, CC-056, CC-078) all talk in paint names, so the code should too. The trap is handled by how the rename is done (below), and by tests that pin every name and letter to its value.

How it is done (CC-075.1):
- Rename the enum members and every qualified `BlockColor.<name>` reference with a one-off script that maps all names in **one pass** (Green→Yellow, Yellow→Orange, Magenta→Purple, Cyan→Green, White→Rainbow), so no reference is renamed twice. The compiler then finds any unqualified use. The result is checked by a test, not by eye.
- Notation strings are converted by value with a one-off script that maps every letter in one pass (`G→Y`, `Y→O`, `M→P`, `C→G`, `W→A`; `R`, `B` unchanged), never by sequential replaces.
- `BoardStyle`'s shape fields are renamed and the asset's YAML keys are rewritten in the same commit. `[FormerlySerializedAs]` is **not** used: the old key `greenShape` would match the new `greenShape` field (value 6) directly and load the wrong shape.
- A test pins each enum name to its byte value, each notation letter to its value, and each value to the shape it had before the rename.

## Consequences
- Old saves, the colour profile asset and the recorded-game hashes are unaffected (they hold numbers).
- Branches cut before the rename that touch colours need a careful merge. At the time of writing no open branch does.
- "White" now only survives in history: the wildcard indicator saved before CC-007 is value 7, which is now named `Rainbow`; its meaning (wildcard, drawn as the neutral ping) doesn't change.
- Notation, probe tokens and test-plan text change letters; [test-automation](../systems/test-automation.md) and the test plan's notation paragraph say so.
- Documented in [merge-rules](../systems/merge-rules.md) (names and values table) and [configuration](../systems/configuration.md).

## Status
Accepted, 2026-12-12, with CC-075.1 ([#191](https://github.com/rtumelty/Cathartic-Colours/issues/191)).
