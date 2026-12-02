# CC-007 — Next-spawn preview

| Field | Value |
|---|---|
| Issue | [#19](https://github.com/rtumelty/Cathartic-Colours/issues/19) (status and fields live on the [board](https://github.com/users/rtumelty/projects/1)) |
| Branch | `feature/CC-007-next-spawn-preview` (cut from `develop` on approval so the plan is on `origin`; the session merges `develop` into it after CC-018 merges, before any work) |
| PR | [#137](https://github.com/rtumelty/Cathartic-Colours/pull/137) |
| Depends on | [CC-018](https://github.com/rtumelty/Cathartic-Colours/issues/30) (the neon board; its indicator is a see-through "ghost" of the incoming tile, neutral until this feature gives it a colour) |
| Related | [merge-rules](../systems/merge-rules.md) (spawn rules), [save-system](../systems/save-system.md), [ADR-005](../decisions/ADR-005-composable-rule-families.md), [ADR-008](../decisions/ADR-008-neon-board-rendering.md) (on the CC-018 branch), [CC-035](https://github.com/rtumelty/Cathartic-Colours/issues/55) (spawn rubber-banding, builds on this) |

## Goal
The indicator shows the player **what** will appear, not only where: the incoming tile's colour and shape. Ronan, in the CC-018 look-dev (2026-12-01): the indicator is the negative feedback that makes players change their plans, so it has to say what's coming.

## Today (verified on `develop`, 2026-12-01)
- **The rule:** `UniformPrimarySpawn` (`Simulation/SpawnRules.cs`), the spawn rule of all three modes.
  - Phase 2 of a move, `ResolveIndicators`: one `NextInt(0, 3)` per indicator, in cell order, picks Red, Green or Blue.
  - Phase 4, `Spawn`: one `NextInt(0, emptyCount)` picks the new indicator's cell. It's placed as `Block.Indicator` (White, Small, `IsIndicator`).
  - So the colour doesn't exist until the next move. Nothing can show it.
- **`NoSpawn`** (the spawn toggle off) resolves existing indicators the same way and places none.
- **The first indicator of a new game** is made in Presentation, by `GameRenderer.SpawnInitialBlock`, as a White indicator in the centre cell.
- **Saves** already store each block's colour, size and `isNextColorIndicator`, plus the random state. An indicator is saved as White.
- **Notation:** `i` is the indicator in `BoardNotation` (tests), `DevStateProbe` (device) and the test plan. `?` in expected boards means "a freshly resolved Small R, G or B".
- **Recorded games:** `RecordedGamesTests` hash every board and event of seeded games per mode. Changing the draw order changes them.

## Approach
- **D1 — Decide the colour at spawn, store it on the indicator.**
  - The indicator `Block` keeps its colour in its existing `Color` field: Red, Green or Blue, with `IsIndicator` still true. No new field in the simulation, ECS or save.
  - **Draw order (new):** in `Spawn`, one `NextInt(0, emptyCount)` for the cell, **then** one `NextInt(0, 3)` for the colour. `ResolveIndicators` turns each indicator into a Small block of its stored colour and draws nothing.
  - `IndicatorSpawned` events carry the decided colour (today White). `IndicatorResolved` carries the same colour.
  - **Consequence:** the default rule's recorded-game hashes change. They're recorded anew in one commit, with this decision named in its message. The old hashes are kept for the wildcard rule (D2), which proves its behaviour is unchanged.
- **D2 — Two spawn rules: previewed (the default) and wildcard (kept)** (Ronan, 2026-12-01: keep the ability to spawn "wildcard" blocks whose colour resolves later; the default in all modes assigns the colour when the indicator is created).
  - `PreviewedPrimarySpawn` (`SpawnRuleKind.PreviewedPrimary`), new: D1's behaviour. `GameRules.For` makes it the spawn rule of all three modes.
  - `WildcardPrimarySpawn` (`SpawnRuleKind.WildcardPrimary`): today's `UniformPrimarySpawn`, renamed, behaviour and draw order unchanged. Its indicators are undecided (D3) and get their colour on the next move. No mode uses it yet; it's there for future modes and levels, and CC-035 can choose either. The enum isn't saved, so the rename is safe.
  - `NoSpawn` resolves whatever is on the board, decided or wildcard.
  - Following ADR-005: each rule is a struct, an enum value and a `case`.
- **D3 — Wildcard (undecided) indicators.**
  - An indicator whose colour is `None` is a wildcard. `ResolveIndicators` draws one `NextInt(0, 3)` for it, exactly as today. A decided indicator resolves to its colour without a draw. Resolving is per indicator, so either rule (and any future one) can leave both kinds on a board.
  - Loading a save maps a saved White indicator to `None`. A game saved before CC-007 resumes with a wildcard indicator, which resolves on the next move as it would have. No save version bump is needed.
  - On screen a wildcard is CC-018's neutral ghost (D6).
- **D4 — The first indicator moves into Core.** A new game's first indicator gets its colour from the game's own random state, through the spawn rule (a `DecideColor` helper, the same draw as a spawn). It is created in Core (the system that sets up a new game), not in `GameRenderer`, because Presentation must not draw from the game's random numbers. Where exactly the new-game setup lives is confirmed in CC-007.1; if it can't move without touching more than new-game setup, that's a stop.
- **D5 — Notation:** `iR`, `iG`, `iB` for a decided indicator, `i` for a wildcard. Same in `BoardNotation`, `DevStateProbe` and the test plan. The probe's JSON keeps its shape; only the token changes.
- **D6 — Presentation only colours CC-018's ghost.** The ghost already has the real tile shape and a neutral state (CC-018 / ADR-008). This feature gives it the block's colour and shape from `BlockComponent.Color`, and keeps neutral for `None`. No new visuals, no new pattern.
- **Out:**
  - Previewing more than one move ahead (a queue).
  - Any change to which colours spawn or how often (that's CC-035).
  - The menu's "Next colour indicator" toggle keeps its meaning (spawning on or off).

## Deliverables

### CC-007.1 ([#130](https://github.com/rtumelty/Cathartic-Colours/issues/130)) — Decide the colour at spawn in the simulation
**Risk:** High · **Worker:** primary (draw order, recorded hashes, save compatibility) · **Review:** primary
- `PreviewedPrimarySpawn` (D1) as the default; `UniformPrimarySpawn` renamed `WildcardPrimarySpawn` (D2); the per-indicator wildcard path (D3); `DecideColor` for the first indicator (D4).
- `BoardNotation` tokens (D5).
- Recorded games: the existing games re-keyed to the wildcard rule with their hashes unchanged; new games recorded for the previewed rule, in their own commit with D1 named in the message.

**Tests (EditMode):**
- The new draw order: a seeded spawn picks the expected cell, then the expected colour.
- A decided indicator resolves to its colour and draws nothing (random state unchanged).
- A wildcard indicator draws one colour, as before.
- The wildcard rule's recorded games match the hashes from before CC-007.
- A board holding both kinds resolves each correctly.
- `NoSpawn` resolves both kinds.
- `GameRulesTests`: all three modes use the previewed rule.
- `StepResolveSpawnTests` and the worked examples updated to the new tokens.

**Definition of Done** (template plus):
- [ ] New recorded games in their own commit, explained in plain words; wildcard hashes unchanged
- [ ] merge-rules page: the spawn section and its draw order

### CC-007.2 ([#131](https://github.com/rtumelty/Cathartic-Colours/issues/131)) — New game, save and resume, probe
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
- The first indicator created in Core with a decided colour (D4); `GameRenderer.SpawnInitialBlock` removed.
- Load maps a saved White indicator to undecided (D3).
- `DevStateProbe` tokens (D5).

**Tests:**
- EditMode (`SaveRestoreTests`): a decided indicator survives save and resume with its colour; a pre-CC-007 save (White indicator) resumes and resolves with one draw.
- EditMode: a new game's first indicator has a colour, from the game's seed.
- PlayMode: `ResumeWith` a board holding `iG` reads back `iG`.

**Definition of Done:**
- [ ] save-system page: indicator colour and the old-save rule

### CC-007.3 ([#132](https://github.com/rtumelty/Cathartic-Colours/issues/132)) — The ghost shows the incoming tile
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
- The CC-018 indicator ghost takes the block's colour and shape (D6); neutral when undecided.
- Test plan: the "white indicator" wording in the notation paragraph and in TP-STD, TP-CM, TP-ACM, TP-MENU-07 and the DROID upgrade case becomes "the indicator shows the colour and shape of the block that will appear there, and the block that appears matches it". New case: resume a pre-CC-007 save, the indicator is neutral and resolves on the next move.
- PlayMode cases updated; device screenshots of a decided and an undecided indicator through `tools\device.ps1`.

**Definition of Done:**
- [ ] `-Device -Area STD` passes on the phone, screenshots on this page
- [ ] presentation page updated

### CC-007.4 ([#133](https://github.com/rtumelty/Cathartic-Colours/issues/133)) — Wrap-up and PR
**Risk:** Low · **Worker:** Haiku · **Review:** primary
- Feature test plan folded into the test plan; index and log.
- Device build at the PR; PR into `develop` with `Closes #19`; quiz.

## Workflow (approved 2026-12-01)
- **Starts when CC-018 merges.** The planning session starts the session then. Its first step is merging `develop` into the branch.
- **No approval stops between deliverables** (size S, one clear rule change), as CC-046. Sub-issues go to In progress, then In review on push; the planning session closes them after the merge.
- **Stop and tell Ronan over Remote Control if:**
  - the change reaches the merge rules, scoring or end conditions;
  - the save format needs a version bump after all;
  - the first indicator can't move into Core without reworking new-game setup;
  - CC-018's ghost has no neutral state or colour hook to use.
- Runs in the sandbox (`E:\Projects\Cathartic-Colours`), the only feature session.

## Risk and model routing
| Deliverable | Risk | Worker | Notes |
|---|---|---|---|
| CC-007.1 | High | primary | Draw order and recorded hashes |
| CC-007.2 | Medium | Sonnet | Save and setup against D3, D4 |
| CC-007.3 | Medium | Sonnet | Colouring an existing visual; test-plan text |
| CC-007.4 | Low | Haiku | Docs, build and PR |

## MANUAL (Ronan)
1. **At PR review, play a few moves on the phone** and judge whether you read the incoming tile at a glance and it changes how you plan. That's a feel judgement an agent can't make; the agent has already checked the colours match on the device.

## Decisions
- D1, D3 to D6 as in Approach (proposed by planning, 2026-12-01).
- D2 — keep a wildcard spawn rule beside the previewed default (Ronan, 2026-12-01).

## Divergences
- **CC-007.1, implementation specific (D3): a wildcard is White, not None.** The wildcard rule must keep the recorded-game hashes from before CC-007, and those hash the board's colours and the spawn event's colour, which were White. So a wildcard stays `Block.Indicator` (White), and `Block.IsWildcardIndicator` also accepts `None`. Consequence: a save from before CC-007 already holds a White indicator, which loads as a wildcard as it is, so CC-007.2 needs no load-time mapping. Same behaviour as D3, no save change.
- **CC-007.2, implementation specific (D4): where the first indicator is made.** New-game setup lives in `GameRenderer.InitializeGame` (Presentation), which creates every singleton; there is no Core new-game system to move it into. Moving all of setup would be the rework the stop rule names, so instead the one step that draws is in Core: `ECS.Utilities.NewGameSetup.PlaceFirstIndicator` reads the game state's random, calls `SpawnRules.FirstIndicator`, writes the random back and creates the block. `GameRenderer` calls it where it called `SpawnInitialBlock`. Presentation makes no draw, as D4 requires; the rest of setup is unchanged.
- **CC-007.2: no load-time mapping.** Follows from the White wildcard above: `SaveGameManager` is unchanged, and the old-save rule is pinned by `SaveRestoreTests.SaveFromBeforeCC007_WhiteIndicator_ResumesAsAWildcard_AndResolvesWithOneDraw` and the new PlayMode case TP-SAVE-14.
- **CC-007.1, implementation specific: recorded-game variants.** The recorded file has four spawn variants per mode: `wildcardOn` and `wildcardOff` (the 300 games from before, renamed from `spawnOn` and `spawnOff`, hashes unchanged) and `previewedOn` and `previewedOff` (new). Previewed games start with a decided indicator drawn from the game's random state, as a new game does.

## Feature test plan
1. New game: the centre indicator shows a coloured ghost; after one move a Small block of that colour and shape is there.
2. Every move: the new indicator's colour matches the block it becomes.
3. Spawn toggle off: the first indicator still shows its colour and resolves to it; nothing new appears.
4. Resume a save made during this feature: the indicator keeps its colour.
5. Resume a save made before CC-007: the indicator is neutral and resolves on the next move.

Folded into the [test plan](../test-plan.md) (CC-007.4): 1 is TP-STD-01, TP-CM-01, TP-ACM-01 and TP-MENU-05; 2 is the extended-play cases of each mode (TP-STD, TP-CM and TP-ACM "check the indicator after every move"); 3 is TP-MENU-07; 4 is TP-SAVE-03 and TP-SAVE-07; 5 is the new TP-SAVE-14 (and TP-SAVE-12 with a build from before CC-007). All are automated in PlayMode (`CaseChecks.FirstMove`, `ExtendedPlay.CheckIndicator`, `MenuCases`, `SaveCases`).

**Shortest path by hand:** start a Standard 6x6 game, note the centre indicator's colour and shape, press once: the block there is that colour and the new indicator shows its own. Play ten moves checking the same. Return to the menu and Resume: the indicator still shows its colour.

## Status log
- 2026-12-01: Planned (requested by Ronan from the CC-018 session, to start when CC-018's PR merges)
- 2026-12-01: Approved by Ronan, with D2 (keep a wildcard spawn rule beside the previewed default); sub-issues #130-#133; starts when CC-018 merges
- 2026-12-01: CC-007.1 to CC-007.3 committed (b1698ea, b2d04a4, 4057138, ab6e209); EditMode 686 passed, PlayMode 123 passed after fixes
- 2026-12-02: PR #137 opened; development APK `CatharticColours-0.0.1-9606-dev.apk` built (7 min 52 s). Device playthroughs (`-Device -Area STD`) and the decided/neutral indicator screenshots wait for the phone to be connected
