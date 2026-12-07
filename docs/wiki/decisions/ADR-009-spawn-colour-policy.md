# ADR-009 — Spawn colour as its own rule family, with integer biased draws

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-03 |
| Roadmap id | [CC-035](https://github.com/rtumelty/Cathartic-Colours/issues/55) |
| Supersedes | — |

## Context
Every spawn colour comes from one `NextInt(0, 3)` in `SpawnRules.DecideColor` (`Assets/Scripts/Simulation/SpawnRules.cs`), whatever is on the board. Four places use it:
- the previewed spawn rule, after its cell draw;
- a wildcard indicator when it resolves;
- the wildcard spawn rule, through the same resolve step;
- the first indicator of a new game.

CC-035 makes spawn colours lean towards what the board needs as the player gets into danger. The lean is capped, and it's configured per mode. That needs the board, the spawn cell and the mode's merge rule when the colour is chosen. It also needs settings that don't belong to any spawn rule.

Constraints:
- The simulation stays pure and Burst-compatible (ADR-001), and the rule families stay enum-picked structs (ADR-005).
- A game is a function of its seed and moves. Recorded-game hashes (`RecordedGamesTests`) guard each rule's draw order, and saves store the random state.

## Options

### Option A — Bias inside the spawn rules
- **Description:** each spawn rule (previewed, wildcard, first indicator) gets bias settings and weights its own colour draw.
- **Pros:** no new family.
- **Cons:**
  - The same logic sits in three places, or is shared through a helper with no home.
  - A future spawn rule (a puzzle or levels mode) has to remember to call it.
  - The spawn-rule kinds multiply: previewed-biased, wildcard-biased and so on.

### Option B — A colour policy family beside the spawn rules (chosen)
- **Description:** spawn rules decide *where and when* a spawn happens, and a colour policy decides *which colour*. `GameRules` holds `SpawnColor` (`SpawnColorPolicyKind`) and the policy's settings (`SpawnBias`). `SpawnRules.DecideColor(in GameRules, in BoardState, cellIndex, ref Random)` asks `SpawnColorPolicies.Decide`, which switches on the kind, at all four call sites.
- **Pros:**
  - One place for colour choice; every spawn rule gets it for free.
  - Follows ADR-005: a policy is a struct, an enum value and a `case`.
  - A mode picks the bias as data (per-mode profile, D8 of CC-035).
- **Cons:** the spawn rules' signatures carry the rules, and one more family to document.

### Option C — Floating-point weights
- **Description:** compute colour probabilities as floats and draw with `NextFloat`.
- **Cons:**
  - Burst and Mono can round differently, so EditMode tests and a device game could disagree.
  - The number of draws could depend on the weights.

## Decision
Option B, with integer draws:
- `Uniform` makes exactly the draw of today, one `NextInt(0, 3)`, so modes on it keep their recorded hashes.
- A biased policy makes exactly one `NextInt(0, totalWeight)` per decision, over whole-number weights, whatever the weights are. A small difference in the board changes that colour, not the draws after it.
- Curves (`x^y`) come from a lookup table built once from the settings when a game starts, so a move does no floating-point maths.
- The policy's settings are copied from configuration and never saved, as tier points are.

## Consequences
- `ISpawnRule` methods and `SpawnRules.ResolveIndicators`, `Spawn` and `FirstIndicator` take `in GameRules` instead of a spawn kind (CC-035.1).
- `NewGameSetup` passes an empty board of the grid's size for the first indicator, so a policy always sees a board.
- A biased mode changes its recorded games once, in its own commit, when it's turned on (CC-035.3 for a test profile, CC-035.6 for Advanced Color Merge).
- Need and danger measures (CC-035.2) and the `NeedBiased` policy (CC-035.3) are added to this family. Documented in [merge-rules](../systems/merge-rules.md#spawning).

## Status
Accepted, 2026-12-03 (with the CC-035 plan).
