# Merge rules, scoring, spawning and end conditions

## Purpose
Describes what a move does to the board in each game mode: which blocks merge and into what, how sliding is executed, how merges score, where new blocks come from and when the game ends. When each system runs is in [ecs-frame-order.md](ecs-frame-order.md); where the mode and point values are configured is in [configuration.md](configuration.md).

All paths are relative to the Unity project folder (`Cathartic Colours/`). Coordinates below are `(x, y)` with `x` increasing to the right and `y` upwards; directions are `(1,0)` right, `(-1,0)` left, `(0,1)` up, `(0,-1)` down (`Assets/Scripts/Gameplay/GameInputHandler.cs`).

## Key files
| File | Role |
|---|---|
| `Assets/Scripts/Simulation/IMergeRules.cs`, `MergeResult.cs` | `IMergeRules` (`CanMerge`, `Merge`) and `MergeResult` |
| `Assets/Scripts/Simulation/GameRules.cs` | `GameRules`: a mode as one rule per family plus settings; `GameRules.For(GameMode, StepSettings)` (since CC-008, replacing `MergeRulesFactory`) |
| `Assets/Scripts/Simulation/SpawnRules.cs`, `SpawnColorPolicies.cs`, `SpawnNeed.cs`, `BoardDanger.cs`, `SpawnBias.cs`, `ScoringRules.cs`, `EndConditions.cs`, `GridMutations.cs`, `TimerRules.cs` | The other rule families: interface, rule structs, kind enum and dispatcher each ([ADR-005](../decisions/ADR-005-composable-rule-families.md)) |
| `Assets/Scripts/Simulation/StandardMergeRules.cs` | Standard rules |
| `Assets/Scripts/Simulation/ColorMergeRules.cs` | Color Merge rules |
| `Assets/Scripts/Simulation/AdvancedColorMergeRules.cs` | Advanced Color Merge rules |
| `Assets/Scripts/Simulation/BoardSimulation.cs`, `BoardState.cs`, `Block.cs`, `SimEvent.cs`, `StepSettings.cs` | The move step: runs the phases in order and calls each family's rule; `Advance` for time passing |
| `Assets/Tests/EditMode/` | Unit tests for all of the above (`CatharticColours.Simulation.Tests`) |
| `Assets/Scripts/Data/GameConfiguration.cs` | Tier point values (`tier1Points`..`tier4Points`) and the spawn toggle, built into `GameRulesComponent` (by `GameRulesComponent.From`) at game start or resume (CC-008.3) |
| `Assets/Scripts/ECS/Systems/BoardStepSystem.cs` | Runs `Step` for each move and turns its events into audio and merge events ([ecs-frame-order.md](ecs-frame-order.md)) |
| `Assets/Scripts/Simulation/BlockColor.cs`, `BlockSize.cs`, `ScoreTier.cs`, `GameMode.cs` | Block and mode enums (namespace `Simulation`, assembly `CatharticColours.Simulation`, since CC-006) |
| `Assets/Scripts/ECS/Components/BlockComponent.cs` | `BlockComponent` |

## How it works

### Data model
- `BlockColor` values: None 0, PrimaryA 1, PrimaryB 2, MixAB 3, PrimaryC 4, MixAC 5, MixBC 6, All 7 (`Assets/Scripts/Simulation/BlockColor.cs`). Primaries are single bits; a mix is the OR of two (MixAB = A+B, and so on); All is all three bits. The names are neutral since CC-075.3 ([ADR-013](../decisions/ADR-013-palette-maps.md)): a palette map names and colours each value on screen. Paint (the default): Red, Yellow, Blue, Orange, Purple, Green, Rainbow. Light: Red, Green, Blue, Yellow, Magenta, Cyan, Rainbow. The numbers, and so the rules, saves and recorded games, never changed (CC-075.1 had named them after paint, before that after light). Test notation keeps the paint letters `R Y B O P G A`.
- `BlockSize`: None 0, Small 1, Medium 2, Large 3.
- A block (`Simulation.Block`) has `Color`, `Size` and `IsIndicator` (the placeholder for the next spawn); an empty cell has `Size` `None`. Its cell is its index in `BoardState`. The ECS `BlockComponent` holds the same data plus `GridPosition`, with the flag named `IsNextColorIndicator`. All three rule structs refuse to merge any indicator block.

### The merge strategy
Each mode's merge rules are a struct implementing `IMergeRules` in the `Simulation` assembly (since CC-006.2, replacing the `IMergeUtility` classes). `GameRules.For` maps `GameMode` to a `MergeRuleKind`: `AdvancedColorMergeRules` for `AdvancedColorMerge`, `ColorMergeRules` for `ColorMerge`, and `StandardMergeRules` for `Standard` and any other value. `BoardSimulation.Step(ref board, direction, in GameRules, …)` switches on that kind once and runs the generic `Step<TMerge>` with the matching struct, so the per-cell merge loop is never dispatched (see "Rule families" below). Everything below is the behaviour of `Step` (`Assets/Scripts/Simulation/BoardSimulation.cs`), pinned by the EditMode tests in `Assets/Tests/EditMode/`; it is the same as the five ECS systems it replaced in CC-006.3.

`IMergeRules` has two methods: `CanMerge(mover, target)` and `Merge(mover, target)`. `Merge` returns a `MergeResult` with `Color`, `Size`, `Tier` and `DestroysBoth`. `mover` is the moving block and `target` is the block in the cell it moves into. If `DestroysBoth` is false the target block takes the result's colour and size and the moving block is destroyed; if true, both blocks are destroyed. The interface covers only merge rules; spawning, scoring and the end condition are their own rule families (since CC-008).

### Rules per mode

**Standard** (`Assets/Scripts/Simulation/StandardMergeRules.cs`)
- `CanMerge`: same colour and same size, neither an indicator. Any colour (the game only ever spawns Red, Yellow, Blue, so in practice three independent colour families).
- `MergeBlocks` by the moving block's size:

| Pair | Result | Tier |
|---|---|---|
| Small + Small | Medium, same colour | Tier1 |
| Medium + Medium | Large, same colour | Tier2 |
| Large + Large | both destroyed | Tier3 |

**Color Merge** (`Assets/Scripts/Simulation/ColorMergeRules.cs`)
- `CanMerge` is false for equal colours, for Rainbow or None on either side, and for indicators. Size is ignored. It is true for two different primaries, and for a secondary with the primary it lacks (the two share no bits and together make 7). Two secondaries never merge.
- `MergeBlocks` ORs the colour bits. Result size is the **moving block's** size (blocks are only ever Small in this mode, so size never matters here).

| Pair | Result | Tier |
|---|---|---|
| Red + Yellow | Orange | Tier1 |
| Red + Blue | Purple | Tier1 |
| Yellow + Blue | Green | Tier1 |
| Orange + Blue, Purple + Yellow, Green + Red | both destroyed (result colour Rainbow, `DestroysBoth`) | Tier3 |

**Advanced Color Merge** (`Assets/Scripts/Simulation/AdvancedColorMergeRules.cs`)
- `CanMerge` is false for indicators and None, then by size pair:

| Pair | Condition | Result | Tier |
|---|---|---|---|
| Small + Small | same primary colour | Medium, same colour | Tier1 |
| Medium + Medium | two different primaries | Large, OR of the colours (secondary) | Tier2 |
| Large + Medium (either way round) | Large is secondary, Medium is the primary it lacks | Large Rainbow | Tier3 |
| Large + Large | both Rainbow | both destroyed | Tier4 |

Every other combination does not merge, including Small + Medium, Small of different colours, two Medium of the same colour, and a Large that is not secondary/Rainbow. Same-colour Medium pairs therefore have no merge path. This is intended (Ronan, 2026-12-03).

### Sliding and merging
Source: `Assets/Scripts/Simulation/BoardSimulation.cs`, `Slide`.

0. **Rejected moves.** `Step` does nothing (no change, no events, random state untouched) if the direction is not one of the four unit directions, the board is already game over, or the move is **invalid**: no block slides or merges that way (since CC-061, [#135](https://github.com/rtumelty/Cathartic-Colours/issues/135), decision D2). An invalid move resolves no indicator, spawns nothing, draws nothing and isn't counted; `StepResult.InvalidMove` is set so presentation can give feedback. Resolving an indicator doesn't make a move valid. The check is the slide itself: `Slide` reports whether anything moved or merged, and touches nothing otherwise.
   - **No stuck states:** on a grid of 2x2 or more holding at most one indicator (a game never has more), if a non-indicator block and an empty cell both exist, some block can slide, because one cell can't cut a grid that size in two. So the end condition (no empty cell and no merge) is unchanged. `StepValidMoveTests.EveryBoardWithABlockAndAnEmptyCell_HasASlide` checks every such board up to 3x3 and 4x2.
1. **Each input moves each block at most one cell.** Each block is examined once per move, so there is no repeated sliding to the wall. This matches the PuzzleScript prototype, whose movement rule `[ > Colours | no Colours ] -> [ | Colours ]` also advances a block one cell per turn (`CatharticColours.pz`, RULES; see [raw sources](../../raw/README.md)). A consequence: a block with free space ahead moves rather than merges, so a merge needs the cell ahead to be occupied when the block is processed.
2. Every block on the board at the start of the move is processed except indicators, which never move.
3. Cells are visited in order of decreasing progress along the direction (for a move right, from the right-hand column to the left), so blocks furthest along the direction of travel are processed first. Blocks in different rows or columns are independent.
4. For each block, the target cell is its cell + direction:
   - **Out of bounds:** the block stays.
   - **Empty:** the block moves one cell. The board updates immediately, so a block behind can move into the cell just vacated.
   - **Occupied and `CanMerge` and the target has not already been merged into this move:** merge. The mover's cell empties; the target takes the result colour and size. If `DestroysBoth`, the target cell empties too.
   - **Occupied otherwise** (cannot merge, or the target was already merged into this move): the block stays.
5. **One merge per block per move:** a mover is gone once it merges, a block that was merged into cannot be merged into again in the same move, and a merge result never moves further in the same move (it sits in a cell already visited).
6. Each move appends a `Moved` event; each merge a `Merged` event (mover cell, target cell, result colour and size, the mover's size, tier, points, `DestroysBoth`). `BoardStepSystem` turns `Merged` events into a `MergeEventComponent` and a merge sound ([ecs-frame-order.md](ecs-frame-order.md#event-entities)).

### Worked examples
Rows only; one row of a grid of width 4 (`x = 0..3`), `.` = empty, the move is right `(1,0)` unless stated. Other rows are independent. `R/Y/B` = Red/Yellow/Blue, `O/P/G/A` = Orange/Purple/Green/Rainbow (since CC-075, [ADR-012](../decisions/ADR-012-paint-colour-names.md); before it the letters were light names, `R G B Y M C W`); `s/m/l` = Small/Medium/Large. The indicator, if present, sits in another cell and is ignored here. Point values assume the default tier points (below).

**Standard**
- `[Rs Rs Bs .]` move right: Bs (x2) moves to x3, then Rs (x1) moves to x2, then Rs (x0) moves to x1 -> `[. Rs Rs Bs]`. No merge, because the cell ahead was empty when each block was processed.
- `[. . Rs Rs]` move right: x3 is blocked by the wall; Rs at x2 targets x3, same colour and size -> `[. . . Rm]`. Tier1, 10 points.
- `[. Rs Rs Rs]` move right: x3 blocked; x2 merges into x3 (Rm); x1 then finds x2 empty and moves -> `[. . Rs Rm]`. Only one merge happens.
- `[. . Rl Rl]` move right: both destroyed -> `[. . . .]`. Tier3, 100 points.

**Color Merge**
- `[Rs Ys . .]` move left: Rs at x0 blocked by wall; Ys at x1 merges into it -> `[Os . . .]`. Tier1, 10 points.
- `[Os Bs . .]` move left: Orange + Blue is a secondary with its missing primary -> both destroyed -> `[. . . .]`. Tier3, 100 points.
- `[Rs Rs . .]` move left: equal colours do not merge; Rs at x1 stays blocked -> unchanged, so the move is invalid (CC-061). `[Os Ps . .]`: two secondaries do not merge.

**Advanced Color Merge**
- `[. . Rs Rs]` right -> `[. . . Rm]` (Tier1). `[. . Rs Ys]` right: different colours at Small do not merge; Rs stays.
- `[. . Rm Bm]` right: two different primaries at Medium -> `[. . . Pl]` (Purple Large, 1 OR 4 = 5). Tier2, 50 points.
- `[. . Ym Pl]` right: Large secondary Purple meets the Medium primary it lacks (Yellow) -> `[. . . Al]`. Tier3, 100 points. The mirror `[. . Pl Ym]` right is also legal: Ym at x3 cannot move (wall) and is the merge target; Ml at x2 is the mover.
- `[. . Al Al]` right -> `[. . . .]` both destroyed. Tier4, 200 points.
- `[. . Rm Rm]` right: no merge (same colour at Medium has no rule); Rm at x2 stays.

### Scoring
Source: `Assets/Scripts/Simulation/ScoringRules.cs` (`TierPointsScoring`, called from `BoardSimulation.Slide`), `Assets/Scripts/Simulation/StepSettings.cs` (`TierPoints`), `Assets/Scripts/Data/GameConfiguration.cs`.

- Only merges score; each merge earns `TierPoints.For(tier)`, and `StepResult.ScoreDelta` is the sum for the move. There is no multiplier, chain or per-move bonus. The points come from `GameConfiguration` through `GameRulesComponent` (CC-008.3); score no longer depends on a particle spawner existing (it did before CC-006.3).
- Defaults: Tier1 10, Tier2 50, Tier3 100, Tier4 200 (`None` gives 0). The configuration assets do not override these ([configuration.md](configuration.md)).
- `BoardStepSystem` adds the delta to `ScoreComponent.TotalScore`; `CurrentFrameScore` is this frame's sum (zero on frames with no merge).
- Each merge also emits particles at the merge cell with the result colour (`MergeEffectsSystem` calls `PointsParticleSpawner.Emit(points, colour, position)`).

| Mode | Tier use |
|---|---|
| Standard | T1 Small pair, T2 Medium pair, T3 Large pair (clears) |
| Color Merge | T1 secondary made, T3 white clear |
| Advanced Color Merge | T1 Small to Medium, T2 Medium to secondary Large, T3 to Rainbow Large, T4 Rainbow clear |

### Spawning
Since CC-007 ([#19](https://github.com/rtumelty/Cathartic-Colours/issues/19)) an indicator's colour is decided when it's placed, so the board shows the player what will appear. Source: `Assets/Scripts/Simulation/SpawnRules.cs`.

- **Two kinds of indicator.** Both are Small blocks with `IsIndicator` set. A **decided** indicator holds the colour it will become in `Color` (Red, Yellow or Blue; `Block.IndicatorOf`, notation `iR`, `iY`, `iB`). A **wildcard** is Rainbow (`Block.Indicator`, notation `i`, `Block.IsWildcardIndicator`; `None` counts too) and draws its colour when it resolves. Every indicator was a wildcard before CC-007, so a save from then resumes with a wildcard and needs no conversion.
- **Spawn rules.**
  - `PreviewedPrimarySpawn` (`SpawnRuleKind.PreviewedPrimary`): the rule of all three modes. Places decided indicators.
  - `WildcardPrimarySpawn` (`SpawnRuleKind.WildcardPrimary`, called `UniformPrimarySpawn` before CC-007): places wildcards. Kept for future modes and levels (Ronan, CC-007 D2); no mode uses it. Its behaviour and draw order are as before CC-007 (its recorded games were re-recorded in CC-061 only because the move choice changed).
  - `NoSpawn` (the spawn toggle off, `GameConfiguration.spawnNextColourSystem` false): resolves what is on the board and places nothing.
- **Colour policy** (since CC-035, [ADR-009](../decisions/ADR-009-spawn-colour-policy.md)). Spawn rules decide where and when; *which colour* a spawn gets is asked of the game's colour policy (`GameRules.SpawnColor`, `SpawnColorPolicies.Decide`) through `SpawnRules.DecideColor(in GameRules, in BoardState, cellIndex, ref Random)`. It's asked in four places: the previewed rule's new indicator, a wildcard as it resolves (both spawn rules), and the first indicator. The policy sees the board and the cell that gets the colour, and makes exactly one draw per decision.
  - `UniformColorPolicy` (`SpawnColorPolicyKind.Uniform`), the policy of every mode today: one `random.NextInt(0, 3)` (0 Red, 1 Yellow, 2 Blue), ignoring the board. Exactly the draw made before CC-035, so no recorded game changed. Unknown kinds use it.
  - `NeedBiasedColorPolicy` (`SpawnColorPolicyKind.NeedBiased`, CC-035.3): leans towards the colours the board needs as danger rises. Since CC-035.6, Advanced Color Merge and Color Merge use it through the profiles on `Default.asset` (see [configuration](configuration.md)); Standard stays `Uniform`. `GameRules.For` itself still returns `Uniform`: the policy comes from the configuration, so the recorded games don't change.
    - It computes need and danger (below), turns them into whole-number weights with `SpawnBias.Weights`, then makes exactly one `random.NextInt(0, total)`. A roll below the Red weight is Red, below Red + Yellow is Yellow, otherwise Blue.
    - **Help** above `HelpThreshold`: strength `s = HelpCap × ((danger − threshold) / (100 − threshold))^HelpExponent`. Each colour's probability is `(1 − s)/3 + s × need share`, so at the cap no colour falls below `(1 − cap)/3`.
    - **Comfort** (two-way, off unless `ComfortEnabled`), below `ComfortThreshold`: strength `c = ComfortCap × ((threshold − danger) / threshold)^ComfortExponent`. Each colour's probability is `(1 − c)/3 + c × (total − need) / (2 × total)`, which leans away from need. Help wins if both apply.
    - With no need, no strength or no curves, the weights are (1, 1, 1), so the one draw is `NextInt(0, 3)`, exactly the uniform draw.
    - Integer weights: `(1000 − s) × total + 3 × s × need` (help) and `2 × (1000 − c) × total + 3 × c × (total − need)` (comfort). Strengths are per-mille.
  - The policy's settings are `GameRules.Bias` (`SpawnBias`), never saved: the profile's values (`SpawnBiasSettings`) plus both strength curves, 101 steps each, built once by `SpawnBias.Create` (rounded to the nearest per-mille). A move then does no floating-point maths. Read the curves with `HelpStrength` and `ComfortStrength`, and the weights a spawn would get with `SpawnColorPolicies.Weights`.
  - **Need** (`SpawnNeed.Compute`, CC-035.2): how much the board needs Red, Yellow and Blue, as whole numbers, judged by the mode's own `CanMerge`.
    - Each primary's chain is its Small block, then what it becomes by merging with a copy of itself, up to `NeedSettings.Depth` merges (0 to 2, default 2). Advanced gives Small and Medium, Standard Small, Medium and Large, and Color Merge Small only.
    - Each board block that isn't empty or an indicator scores, per colour, the weight of the nearest chain block that merges with it either way: direct 4, one merge away 2, two away 1. Each block scores at most once per colour.
    - `NeedMeasure.MergePotential` (N2) counts the whole board. `NeedMeasure.Local` (N3) counts only the spawn cell's row and column, and nothing for a cell outside the board.
    - Example (Advanced, 4x4): five Large Purple, a Small Red and a Medium Blue give Red 6, Yellow 12, Blue 0.
  - **Danger** (`BoardDanger.Percent`, CC-035.2): 0 to 100, from `DangerSettings` (whole-number percent weights `FillWeight`, `MergeWeight` and a `MergeCap`, default 50, 50, 4).
    - `danger = fill × (FillWeight + MergeWeight × (cap − min(merges, cap)) / cap)`, rounded down once and clamped to 100. Fill counts indicators as occupied.
    - The merge term is scaled by fill, so an empty board is 0 and a full board with no merges is `FillWeight + MergeWeight`.
    - `merges` (`CountAvailableMerges`) counts block pairs in one row or column, with only empty cells between them, that `CanMerge` allows either way. An indicator blocks the line.
  - Both are pure integer maths, Burst-compatible, one pass over the board. Measured under Burst on the development PC, both together take about 1 µs on 4x4, 3 µs on 8x8 and 14 µs on 16x16 per spawn, against budgets of 20, 50 and 200 µs (`SpawnNeedAndDangerTests`).
- **Initial indicator.** A new game (not a resume) gets one indicator at `(gridWidth / 2, gridHeight / 2)` (integer division), placed by `ECS.Utilities.NewGameSetup.PlaceFirstIndicator` (Core), which `GameRenderer.InitializeGame` calls. Its colour comes from `SpawnRules.FirstIndicator`, which asks the colour policy with an empty board of the grid's size and the centre cell: one `DecideColor` draw from the game's random state (also with the spawn toggle off), or a wildcard with no draw under the wildcard rule. Since CC-061 it then resolves on its own (below).
- **A board of only indicators resolves on its own** (since CC-061, decision D5). `BoardSimulation.Settle` runs phases 2 to 4 of a move without the slide (resolve, grid change, spawn), then the end check, when the board holds at least one indicator and no other block. Its draws are the spawn rule's, in the usual order (a wildcard draws its colour, a decided indicator nothing), and with the spawn toggle off nothing new appears. It isn't a move: no move is counted and nothing is saved for it, and since the random state is saved, a resumed game resolves in exactly the same way. It runs:
  - after a move, inside `Step`, when the move leaves only indicators (for example a clear that empties the board, then the spawn);
  - from `BoardStepSystem` at the start of its update whenever the block entities are all indicators: a new game, a resumed game, or a save from before CC-061.

  Without it, a new game would wait on a swipe that, under D2, nothing could make valid. On screen the indicator turns into its block with the usual appear animation, since the renderer sees an indicator become a block.
- **Each move**, after sliding:
  1. **Resolve** (phase 2, `SpawnRules.ResolveEach`, the same for every rule): every indicator, in cell index order (`x + y * Width`), becomes a Small block and loses the indicator flag. A decided one becomes its own colour and draws nothing; a wildcard draws its colour from the colour policy (`DecideColor`; under `Uniform` one `random.NextInt(0, 3)`: 0 Red, 1 Yellow, 2 Blue). Sliding is already done, so it doesn't move on the move that resolves it. The draws advance the stored random state, so the spawn draws from the next state (since CC-006.4, [CC-020](https://github.com/rtumelty/Cathartic-Colours/issues/32)).
  2. **Spawn** (phase 4), unless the spawn toggle is off: the empty cells are counted and one draw `random.NextInt(0, emptyCount)` picks the cell among them in cell index order. The previewed rule then makes one `DecideColor` draw for the new indicator's colour; the wildcard rule draws nothing more and places a Rainbow wildcard. Only a board with no empty cell fails: nothing is spawned, nothing is drawn and `StepResult.SpawnFailed` is true; the move is still saved (since CC-006.4, [CC-021](https://github.com/rtumelty/Cathartic-Colours/issues/33)). Since CC-061 a valid move can't reach this: a full board can't slide, and a merge frees a cell. Only a grid change that fills the board could.
- **Draw order of a move under the default rule:** one colour per wildcard on the board (none in a game started since CC-007), then the new indicator's cell, then its colour.
- **Events.** `IndicatorSpawned` carries the indicator's colour (the decided colour, or Rainbow for a wildcard); `IndicatorResolved` carries the colour it became.
- The indicator is a real block on the board: it blocks movement, never merges, and counts as an occupied cell for game over.
- **Randomness source:** `GameStateComponent.Random` (`Unity.Mathematics.Random`), seeded with `(uint)DateTime.Now.Ticks` at game start and on restart, or restored from the save's `randomState` on resume (`Assets/Scripts/Gameplay/GameRenderer.cs`, `Assets/Scripts/SaveSystem/SaveGameManager.cs`).
- With `spawnNextColourSystem` false, nothing is spawned: the single initial indicator (decided) resolves on its own at the start (CC-061) and nothing else is ever spawned.

### End conditions
Source: `Assets/Scripts/Simulation/EndConditions.cs` (`NoMovesLeftEnd`), `Assets/Scripts/Simulation/BoardSimulation.cs` (`IsGameOver`, `HasEmptyCell`, `HasMergeablePair`).

- `GameStateComponent` has `WaitingForInput`, `GameOver`, `LevelComplete`, `MoveCount` and `Random`. Only `GameOver` is set by the end-condition logic; `LevelComplete` is never set ([CC-019](https://github.com/rtumelty/Cathartic-Colours/issues/31)).
- At the end of every accepted move, `Step` reports game over when **both** hold:
  1. No cell of the `Width x Height` grid is empty (the white indicator counts as occupied), and
  2. No block has a 4-neighbour for which the current mode's `CanMerge(block, neighbour)` is true.
- On game over `Step` appends a `GameOver` event; `BoardStepSystem` sets `GameOver` and `WaitingForInput` to true and creates a `GameOver` audio event. Moves are rejected while `GameOver` is true, with no sound ([CC-023](https://github.com/rtumelty/Cathartic-Colours/issues/35), fixed in CC-006.3).
- The rule is identical for all three modes; only `CanMerge` differs. It does not look at the score or the move count, and clearing the board does not end the game. (The PuzzleScript prototype declares a win when the board is cleared, `CatharticColours.pz`, RULES; the Unity game has no equivalent, see [CC-019](https://github.com/rtumelty/Cathartic-Colours/issues/31).)
- UI: `GameUIManager.UpdateGameState` shows the status "Grid Full!" and the game-over panel when `GameOver` is true (`Assets/Scripts/Gameplay/GameUIManager.cs`).

### Rule families (since CC-008)
A game mode is a `GameRules` value: one rule from each family, plus the rules' settings ([ADR-005](../decisions/ADR-005-composable-rule-families.md)). Each family is an interface with struct implementations. Merge rules are passed as a generic type, because they run in the per-cell loop; every other family is picked by an enum in `GameRules` and a small static dispatcher that switches on it, once per move. Everything is unmanaged and Burst-compatible.

| Family | Interface | Rules today | Enum, dispatcher | Phase |
|---|---|---|---|---|
| Merge | `IMergeRules` | `StandardMergeRules`, `ColorMergeRules`, `AdvancedColorMergeRules` | `MergeRuleKind`, `BoardSimulation.Step` | 1 |
| Scoring | `IScoringRule` | `TierPointsScoring` (uses `GameRules.Points`) | `ScoringRuleKind`, `ScoringRules` | 1 (each merge) |
| Spawn | `ISpawnRule` | `PreviewedPrimarySpawn`, `WildcardPrimarySpawn`, `NoSpawn` | `SpawnRuleKind`, `SpawnRules` | 2 and 4 |
| Spawn colour (CC-035) | `ISpawnColorPolicy` | `UniformColorPolicy`, `NeedBiasedColorPolicy` (settings `GameRules.Bias`) | `SpawnColorPolicyKind`, `SpawnColorPolicies` | whenever a spawn rule decides a colour (2 and 4, and the first indicator) |
| Grid change | `IGridMutation` | `NoGridMutation` | `GridMutationKind`, `GridMutations` | 3 |
| End condition | `IEndCondition` | `NoMovesLeftEnd` | `EndConditionKind`, `EndConditions` | before the move, and 5 |
| Timer | `ITimerRule` | `NoTimer` | `TimerRuleKind`, `TimerRules` | `BoardSimulation.Advance` |

**Phases of a move**, fixed in `BoardSimulation.Step<TMerge>`: a move in a non-unit direction, or on a finished game (end condition), is rejected with nothing changed. Otherwise: 1. slide and merge (merge rule; each merge scored by the scoring rule), and if nothing slid or merged, stop: an invalid move (`StepResult.InvalidMove`, CC-061); 2. resolve the indicators (spawn rule); 3. grid change; 4. spawn (spawn rule; `StepResult.SpawnFailed` when it had no room); 5. if only indicators are left, phases 2 to 4 again (`Settle`, CC-061); 6. end check, adding a `GameOver` event.

**Time.** `BoardSimulation.Advance(ref board, elapsedSeconds, in GameRules, ref random, events)` hands time passing to the timer rule. With `NoTimer` nothing changes, nothing is drawn and the result isn't accepted. Nothing calls it yet; time attack (CC-010) will.

**The three original modes** share every rule except the merge rule: `PreviewedPrimarySpawn` (since CC-007; `NoSpawn` when the spawn toggle is off), `UniformColorPolicy`, `TierPointsScoring`, `NoMovesLeftEnd`, `NoGridMutation`, `NoTimer`. `NoSpawn` still resolves indicators already on the board, exactly as before CC-008.

**Random draws** belong to the rule that makes them, in its documented order (`PreviewedPrimarySpawn`: one colour draw per wildcard in cell order, then one cell draw and one colour draw for the new indicator). A rule that changes the order changes replays and resumed games, so it needs new recorded-game hashes (below) and a deliberate decision.

**Rules aren't saved.** They are rebuilt with `GameRules.For` from the saved `gameMode` and `spawnNextColourSystem`. A rule with state of its own (a timer) adds that state to the save in its own feature.

### How to add a mode
1. Add the `GameMode` value.
2. For each family, reuse a rule or add one. A new rule is a struct implementing the family's interface, a value in the family's enum and a `case` in its dispatcher (for a merge rule: a `MergeRuleKind` value and a `case` in `BoardSimulation.Step`, `BoardSimulation.IsGameOver`, `GameRules.CanMerge` and `GameRules.MergeBlocks`). Put any random draws in a documented order.
3. Map the mode to its rules in `GameRules.For`. Settings a rule needs go into `GameRules` and come from `StepSettings` (or a new configuration field).
4. Add EditMode tests for each new rule, and, if the mode should be pinned, add it to the recorded games and record its hashes. Existing hashes must not change.
5. Add the mode's UI text and test-plan area.

## Interactions with other systems
- System ordering, events and singletons: [ecs-frame-order.md](ecs-frame-order.md).
- Mode selection, tier points and spawn toggle come from `GameConfiguration`: [configuration.md](configuration.md).
- Merge events drive particles and score display; audio events drive FMOD one-shots; the save system stores blocks, score and random state. See [save-system.md](save-system.md), [audio-fmod.md](audio-fmod.md) and [presentation.md](presentation.md).

## Recorded games (CC-008.1)
- `Assets/Tests/EditMode/RecordedGames/recorded-games.txt` pins today's step behaviour: 3 modes x 5 spawn variants x 50 seeds = 750 seeded random games on a 6x6 board (up to 300 moves each). Each game's start board and, every move, the step result, the whole board, the random state and every event are folded into one 64-bit FNV-1a hash.
- **Spawn variants (since CC-007):** `wildcardOn` and `wildcardOff` are played with `WildcardPrimarySpawn` (or the toggle off) from a wildcard start. `previewedOn` and `previewedOff` use the default rule and start with a decided indicator, as a new game does. `biasedOn` (since CC-035.3) is `previewedOn` with the need-biased colour policy and a test profile, `RecordedGames.TestBias`: help above 30 (exponent 1.5, cap 60) and comfort below 25 (exponent 1, cap 30). It isn't a tuned profile; changing it changes those 150 hashes. They were added in their own commit, and no other line changed.
- **Valid moves only (since CC-061, D3):** each move is picked, with one setup draw, among the directions in which at least one block slides or merges (`RecordedGames.ValidDirections` steps a copy of the board and looks for a `Moved` or `Merged` event). So no recorded game relies on a swipe that changes nothing. All 600 games of the time were recorded anew for this in their own commit, with the step code from before CC-061; the CC-061 rule change (invalid moves rejected, a board of only indicators resolving on its own) then left every hash as it was. A game ends early if no direction is valid.
- `RecordedGamesTests` replays the games and compares move counts and hashes. A changed hash means behaviour changed: that needs a deliberate decision, newly recorded hashes and a note on the feature page. Pure refactors must leave every hash as it is.
- Code: `RecordedGames.cs` (all steps go through one seam method, `StepOnce`) and `RecordedGamesTests.cs`.
- With spawning off, the one starting indicator resolves on the first move and nothing else appears, so those games always run the full 300 moves. They still pin sliding, merging and scoring.
- To re-record, run the explicit test by name with `CC_RECORD_GAMES=1` set (close the editor first). Without the variable the recorder is skipped, so a class-wide test run can't overwrite the hashes by accident. In PowerShell:
  `$env:CC_RECORD_GAMES = '1'; . .\tools\unity-editor.ps1; & (Get-UnityEditorPath) -batchmode -projectPath "Cathartic Colours" -runTests -testPlatform EditMode -testFilter "Simulation.Tests.RecordedGamesTests.Record_WritesRecordedGamesFile" -testResults "TestResults\record.xml" -logFile -; Remove-Item Env:CC_RECORD_GAMES`

## Known issues
- Move mechanics (one cell per move, furthest block first) are fixed in `BoardSimulation.Slide`, not a rule family.
- `LevelComplete` is never set. [CC-019](https://github.com/rtumelty/Cathartic-Colours/issues/31)

## Related test cases
- [Standard](../test-plan.md#standard-mode-std): TP-STD-01 to TP-STD-07. [Color Merge](../test-plan.md#color-merge-mode-cm): TP-CM-01 to TP-CM-06. [Advanced Color Merge](../test-plan.md#advanced-color-merge-mode-acm): TP-ACM-01 to TP-ACM-07.
- [HUD](../test-plan.md#gameplay-hud-hud): TP-HUD-05 (score). [Game over](../test-plan.md#game-over-over): TP-OVER-01, TP-OVER-02 (end condition).
