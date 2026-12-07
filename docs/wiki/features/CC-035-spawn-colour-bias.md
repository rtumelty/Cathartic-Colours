# CC-035 — Spawn colour bias (rubber-banding)

| Field | Value |
|---|---|
| Issue | [#55](https://github.com/rtumelty/Cathartic-Colours/issues/55) (status and fields live on the [board](https://github.com/users/rtumelty/projects/1)) |
| Branch | `feature/CC-035-spawn-colour-bias` (from `develop`, created by the planning session on approval) |
| PR | — |
| Sub-issues | CC-035.1 [#145](https://github.com/rtumelty/Cathartic-Colours/issues/145) · .2 [#146](https://github.com/rtumelty/Cathartic-Colours/issues/146) · .3 [#147](https://github.com/rtumelty/Cathartic-Colours/issues/147) · .4 [#148](https://github.com/rtumelty/Cathartic-Colours/issues/148) · .5 [#149](https://github.com/rtumelty/Cathartic-Colours/issues/149) · .6 [#150](https://github.com/rtumelty/Cathartic-Colours/issues/150) · .7 [#151](https://github.com/rtumelty/Cathartic-Colours/issues/151) |
| Starts after | [CC-063](https://github.com/rtumelty/Cathartic-Colours/issues/139) merges (PR #143). Both change the move step and the recorded games. |
| Related | [merge-rules](../systems/merge-rules.md) (spawning), [configuration](../systems/configuration.md), [ADR-005](../decisions/ADR-005-composable-rule-families.md) (rule families), [CC-007](https://github.com/rtumelty/Cathartic-Colours/issues/19) (previewed indicator), [CC-067](https://github.com/rtumelty/Cathartic-Colours/issues/144) (drought guard, later), [CC-060](https://github.com/rtumelty/Cathartic-Colours/issues/134) (test run times) |

## Goal
A game should never feel hopeless, but it should stay hard. Ronan, 2026-12-03: late in a game, especially in Advanced Color Merge, one colour can dominate the board. A third of the board can be Magenta while no Green arrives, and the player feels they "just aren't getting the colours they need". At the same time, "if the game always gives what's most needed, it will be easy". The player should feel they're always just snatching victory from the jaws of defeat.

So spawn colours lean towards what the board needs, by an amount that grows with the danger the player is in. That lean is capped and starts only above a threshold. Optionally, it leans the other way while the player is comfortable. All of it is a per-mode configuration choice, not hard-coded in the spawn rules.

## Today (verified on `develop`, 2026-12-03)
- **Colour draw:** every spawn colour comes from `SpawnRules.DecideColor`, one `NextInt(0, 3)` (0 Red, 1 Green, 2 Blue), whatever is on the board. It's used in four places:
  - by `PreviewedPrimarySpawn.Spawn`, after its cell draw (the default rule of all modes since CC-007);
  - by `ResolveEach` for a wildcard indicator;
  - by `WildcardPrimarySpawn`, through `ResolveEach`;
  - by `FirstIndicator` for a new game.
- **Rules as data:** `GameRules` holds one rule kind per family plus `TierPoints`, built by `GameRules.For(GameMode, StepSettings)`. `StepSettings` carries settings copied from `GameConfiguration` (tier points, the spawn toggle). Nothing in `GameRules` is saved. A resume rebuilds it from the saved mode and toggle and the current configuration, as with tier points.
- **Merge rules:** `GameRules.CanMerge` and `MergeBlocks` answer per mode, so the mode's own rule can judge which spawn colour would help.
  - In Advanced mode, a Large Magenta is cleared by a Medium Green, which takes two Small Greens.
  - In Color Merge, a Small primary merges with a different primary, and a secondary merges with the primary it lacks.
  - In Standard, blocks merge with the same colour and size.
- **Determinism:** the game is a function of the seed and the moves. Recorded-game hashes (`RecordedGamesTests`) guard each spawn rule's draw order.
- **Tests:** there's no Performance Testing package, and EditMode and PlayMode runs are already slow (CC-060).

## Decisions (Ronan's review, 2026-12-03, of the options in the planning session)
- **D1 — A new rule family, the colour policy (configuration option B).** Choosing *which colour* is split from *where and when* a spawn happens.
  - `GameRules` gains `SpawnColor` (`SpawnColorPolicyKind`: `Uniform`, `NeedBiased`) and a `SpawnBias` settings struct.
  - `DecideColor` takes the board and the rules and asks the policy, at all four call sites. So the previewed rule, the wildcard rule and the first indicator all share it.
  - Following ADR-005: a policy is a struct, an enum value and a `case`. Recorded in a new **ADR-009**, because this is a new family and a new kind of draw (D6).
- **D2 — `Uniform` draws exactly as today.** One `NextInt(0, 3)` and nothing else. Modes on `Uniform` keep their recorded-game hashes unchanged, which proves the refactor changed nothing.
- **D3 — How need is measured: merge potential (N2) by default, local need (N3) as an option.**
  - **N2:** for each primary colour, take the Small block of that colour. Then take what it becomes by merging with copies of itself, up to a depth setting (default 2). In Advanced mode that's Small Green, then Medium Green. Score each board block that any of these could merge with, in either direction, under the mode's own `CanMerge`. Weight by depth: direct 4, one merge away 2, two away 1.
    - This works for every mode with no per-mode code. In Standard it favours colours that match the board. In Color Merge it favours partners and missing primaries. In Advanced it favours what dominant secondaries lack.
  - **N3:** the same scoring, but only for blocks in the spawn cell's row and column. It's a stronger, more local help, so it ships with a stricter exponent and cap.
  - **Cost** (Ronan's concern for larger boards): about 3 colours × 3 chain blocks × the number of cells `CanMerge` checks per spawn, once per move.
    - That's about 150 checks on 4x4, 600 on 8x8 and 2,300 on 16x16. Each check is a few comparisons, Burst-compiled.
    - It grows linearly with the board, never with move sequences, because it doesn't search ahead.
    - A timing test holds it to a budget on 4x4, 8x8 and 16x16 (D9).
    - **Single-threaded Burst, written to be parallel-ready** (Ronan asked about a parallel Burst job, 2026-12-03):
      - Each cell's score is a pure function of that cell and the chain blocks, with integer sums and no shared writes. So the work could move into an `IJobParallelFor` later without changing any result: integer addition doesn't depend on order.
      - It isn't parallel now, for three reasons. The work (hundreds of comparisons) is smaller than the cost of scheduling a job. It runs between phases 3 and 4 of a move, so a job would add a wait in the middle of the step. And the `Simulation` assembly references only Mathematics and Collections (ADR-001), so jobs would need a new dependency.
      - If 16x16 misses the timing budget, the session stops (Workflow), and a parallel job is the first option offered.
  - **Rejected:** colour balance (N1), which is wrong for Standard; lookahead search, whose cost grows with depth and board size.
- **D4 — Danger, not just fill, drives the bias.**
  - Danger blends how full the board is with how few merges are available: `danger = wFill × fill + wMerges × (1 − min(merges, M) / M)`, clamped to 0–1.
  - `merges` is the number of block pairs that a slide could merge now: same row or column, only empty cells between, `CanMerge` either way.
  - The weights and `M` are settings, and either weight can be 0. With `wMerges = 0` it's Ronan's original fill-only curve.
- **D5 — Soft weights, with a threshold, a curve and a cap.**
  - Bias strength: `s = cap × ((danger − threshold) / (1 − threshold))^y` above the threshold, and 0 below it.
  - Colour probabilities: `(1 − s) × even split + s × need share`, where need share is each colour's need divided by the total need.
  - At the cap, the needed colour can never be certain; the other colours keep at least `(1 − cap) / 3` each.
  - With no need at all (an empty board), the split is even.
- **D6 — Integer draws, so Burst and tests agree.**
  - Weights are whole numbers, and the colour is one `NextInt(0, totalWeight)`. The curve `x^y` comes from a lookup table of 101 steps, built once from the settings when the game starts, so there's no floating-point maths during a move.
  - A `NeedBiased` policy always makes exactly one draw per colour, whatever the weights are. A small difference in the board changes that colour, not the draws after it.
  - It stays deterministic: the same seed and moves give the same game.
- **D7 — The two-way band is separate and off by default.**
  - Below its own comfort threshold, it leans *away* from need with its own strength and curve, by the same formula using the inverse need share.
  - It's configured apart from the help side, and off in every mode until tuning shows it helps.
- **D8 — Configured per mode, as data.**
  - A `SpawnBiasProfile` ScriptableObject (menu `CatharticColors/Spawn Bias Profile`) holds:
    - the policy;
    - the need measure and depth;
    - the danger weights;
    - the help side's threshold, exponent and cap;
    - the two-way side's settings.
  - `GameConfiguration` gets one profile slot per `GameMode`, and empty means `Uniform`.
  - `GameRulesComponent.From` copies the mode's profile into the unmanaged `SpawnBias` struct, alongside the tier points.
  - Not saved: a resumed game uses the current profile, as tier points do today. So the save format doesn't change.
  - A future mode (CC-009 to CC-012) gets the bias by pointing at a profile.
- **D9 — Tuning from evidence.**
  - A headless tuning tool: a greedy bot plays seeded games for a list of profiles and writes a report. The report covers game length, score, the longest run of spawns without the most needed colour, how often the bias hits its cap, and how often games end with no merges available while one colour dominates.
  - It runs only when asked (an explicit test category and a script), never in the normal suites (CC-060).
- **D10 — Rollout.** Advanced Color Merge gets a tuned profile in this feature. Color Merge gets one only if the tuning report shows it helps (Ronan decides at MANUAL 1). Standard stays `Uniform`.
- **Out:**
  - The drought guard ([CC-067](https://github.com/rtumelty/Cathartic-Colours/issues/144); Ronan: only after the bias has been at its cap for a while).
  - A rescue budget.
  - Menu controls for the bias.
  - The reduce-motion or difficulty settings.

## Deliverables

### CC-035.1 ([#145](https://github.com/rtumelty/Cathartic-Colours/issues/145)) — The colour policy family, with `Uniform` only
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
- `SpawnColorPolicyKind`, `SpawnColorPolicies` dispatcher, `UniformColorPolicy`; `SpawnBias` struct on `GameRules` (D1, D2). The four call sites go through the policy.
- ADR-009 (colour policy family, integer biased draw) drafted with this deliverable.

**Tests (EditMode):**
- Every existing recorded game matches its hash unchanged.
- `GameRulesTests`: every mode has `Uniform`.

**Definition of Done** (template plus):
- [ ] Recorded-game hashes untouched
- [ ] merge-rules page: the colour policy family; ADR-009

### CC-035.2 ([#146](https://github.com/rtumelty/Cathartic-Colours/issues/146)) — Need and danger
**Risk:** High · **Worker:** primary (core rule logic) · **Review:** primary
- `SpawnNeed` (N2 and N3, depth setting) and `BoardDanger` (D3, D4) as pure functions in `Simulation`, Burst-compatible, using the mode's merge rule.

**Tests (EditMode):**
- Worked examples for each mode, including Ronan's: an Advanced board with a third of it Large Magenta scores Green highest.
- Standard favours the matching colour.
- In Color Merge, a lone secondary scores its missing primary.
- N3 counts only the spawn cell's row and column.
- Danger: 0 on an empty board, 1 on a full board with no merges, and the effect of each weight.
- Timing budget: need and danger together on 4x4, 8x8 and 16x16 boards stay under a fixed limit per spawn, measured with a stopwatch over many runs. No new package.

### CC-035.3 ([#147](https://github.com/rtumelty/Cathartic-Colours/issues/147)) — The `NeedBiased` policy
**Risk:** High · **Worker:** primary (draw order, determinism) · **Review:** primary
- Threshold, curve table and cap (D5), integer weights and one draw (D6), the two-way side (D7).

**Tests (EditMode):**
- Below the threshold, with two-way off, the weights are exactly even.
- At the cap, no colour's probability exceeds `cap + (1 − cap) / 3`.
- Over 10,000 seeded draws on fixed boards, frequencies match the computed weights within tolerance.
- Exactly one draw per decision, in every branch.
- The same board and seed always give the same colour.
- The two-way side leans away from need below its comfort threshold, and does nothing when off.
- A `NeedBiased` mode gets its own recorded games (a test profile), in their own commit.

### CC-035.4 ([#148](https://github.com/rtumelty/Cathartic-Colours/issues/148)) — The tuning tool
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
- A greedy bot: pick the move with the most merges, with a seeded tie-break. A runner plays N seeded games per profile and mode on the pure simulation, with no Unity scene.
- `tools\run-spawn-tuning.ps1` with a time limit writes `TestResults\spawn-tuning\<timestamp>\report.md`, containing the D9 measures per profile and a baseline `Uniform` row.
- Explicit test category, so the normal suites never run it.

**Tests:**
- The bot is deterministic for a seed.
- The report has a row per profile.
- A tiny run (10 games) finishes within a time limit.

### CC-035.5 ([#149](https://github.com/rtumelty/Cathartic-Colours/issues/149)) — Profiles in the configuration
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
- `SpawnBiasProfile` ScriptableObject and the per-mode slots on `GameConfiguration`, copied by `GameRulesComponent.From` (D8). Assets created by a batchmode editor script, not by hand. Empty slots everywhere, so behaviour is still unchanged.
- `DevStateProbe` (development builds only) reports danger and the three colour weights, so device tests and the tuning can read them. `check-probe.ps1` still finds no probe in release builds.

**Tests:**
- EditMode: a profile copied into `GameRules` keeps every value.
- EditMode: an empty slot gives `Uniform`.
- EditMode: resume uses the current profile.
- PlayMode: a resumed Advanced game, with a test profile on a Magenta-heavy board, reports Green as the heaviest weight in the probe.

**Definition of Done:**
- [ ] configuration and save-system pages updated (profile not saved, as tier points)

### CC-035.6 ([#150](https://github.com/rtumelty/Cathartic-Colours/issues/150)) — Tune and enable for Advanced Color Merge
**Risk:** High · **Worker:** primary (difficulty decision support) · **Review:** primary
- Run the tuning tool over a grid of profiles: N2 and N3, a few thresholds, exponents and caps, two-way on and off. Propose two or three candidates with the report.
- **Stop for MANUAL 1.** Ronan picks the values; that's a design call.
- Set the chosen profile on Advanced Color Merge, and on Color Merge if chosen. Re-record those modes' recorded games in their own commit, with D10 named.
- Test plan: new ACM cases.
  - On a Magenta-heavy resumed board, over several spawns, Green comes more often than an even split, as shown in the probe.
  - On an empty board, an even split.

### CC-035.7 ([#151](https://github.com/rtumelty/Cathartic-Colours/issues/151)) — Wrap-up and PR
**Risk:** Low · **Worker:** Haiku · **Review:** primary
- Feature test plan folded into the test plan; index and log; device build at the PR; `-Device -Area ACM` passes; PR into `develop` with `Closes #55`; quiz.

## Workflow
- **Normal approval stops between deliverables** (user-level §2.2), because this changes the core mechanics. There's an extra stop inside CC-035.6 for MANUAL 1.
- **Starts when CC-063's PR (#143) merges.** The planning session starts the session then.
- **Stop and tell Ronan over Remote Control if:**
  - N2 or N3 can't stay within the timing budget on 16x16;
  - a `Uniform` mode's recorded hash changes;
  - the bias needs saved state (that's CC-067's territory);
  - the tuning report shows the bias doesn't reduce hopeless endings at any setting.
- Runs in the sandbox (`E:\Projects\Cathartic-Colours`), the only feature session.

## Risk and model routing
| Deliverable | Risk | Worker | Notes |
|---|---|---|---|
| CC-035.1 | Medium | Sonnet | Refactor guarded by unchanged hashes |
| CC-035.2 | High | primary | Need and danger are the core of the design |
| CC-035.3 | High | primary | Draw order and determinism |
| CC-035.4 | Medium | Sonnet | Tool on the pure simulation |
| CC-035.5 | Medium | Sonnet | Configuration plumbing, probe |
| CC-035.6 | High | primary | Tuning analysis; Ronan picks |
| CC-035.7 | Low | Haiku | Docs, build, PR |

## MANUAL (Ronan)
1. **During CC-035.6, choose the profile values** from the tuning report: two or three candidates, each with game length, longest drought and hopeless-ending rate against `Uniform`. How hard the game should feel is your call. Also decide whether Color Merge gets a profile and whether two-way goes on.
2. **At PR review, play several Advanced Color Merge games on the phone.** Judge whether late games feel rescued just in time rather than easy, and early games still feel tense. That's a feel judgement; the agent has already checked the numbers.

## Divergences
- **CC-035.1 implementation specifics** (minor, no change of scope):
  - `ISpawnRule` methods and `SpawnRules.ResolveIndicators`, `Spawn` and `FirstIndicator` take `in GameRules` in place of the spawn kind, so the policy can see the rules. `FirstIndicator` also takes the board and the cell.
  - `NewGameSetup` passes a temporary empty board of the grid's size and the centre cell, so a policy always has a board to read (an empty board means no need, so an even split).
  - A wildcard resolving in phase 2 asks the policy with the board as it is at that moment: earlier indicators in cell order are already blocks, and its own cell still holds the indicator. Only games saved before CC-007 have wildcards, so this matters little; noted for CC-035.3.
  - `SpawnBias` is an empty struct until CC-035.3 fills it.
- **CC-035.2, danger scaled by fill (needs Ronan's approval).** D4's formula, `wFill × fill + wMerges × (1 − min(merges, M) / M)`, gives an empty board a danger of 0.5 with weights of 0.5 each: an empty board has no merges, so it looks as scarce as possible. That contradicts the plan's own test, "0 on an empty board". So the merge term is scaled by fill: `danger = fill × (wFill + wMerges × (1 − min(merges, M) / M))`.
  - The new formula gives 0 on an empty board and 1 on a full board with no merges.
  - It is unchanged for fill-only weights.
  - Merge scarcity counts for more as the board fills. For example, a half-full board with no merges is 0.5 rather than 0.75 at 0.5 and 0.5.
  - Weights are whole-number percentages (50 means 0.5), so danger is a whole-number 0–100. That is the index into D6's 101-step curve table.
- **CC-035.2 specifics** (minor):
  - Need counts each board block once per colour, at its nearest chain depth (4, 2 or 1), not the sum over depths.
  - Indicators count for nothing, even decided ones.
  - N3 with a cell outside the board counts nothing.
  - Depth is clamped to 0–2.
  - `DangerSettings.Default` is 50, 50 and a merge cap of 4. These are starting values for tuning in CC-035.6.
- **CC-035.2 timing** (D3 budget): under Burst on the development PC, need plus danger per spawn is at most 0.8 µs (4x4), 3.2 µs (8x8) and 13.5 µs (16x16). Managed is about 3x slower. The budgets are 20, 50 and 200 µs. A parallel job isn't needed.
- **CC-035.2 performance evidence (Ronan, 2026-12-03).** PC timings aren't evidence for mobile. They were accepted here only because the margin is large. Future performance decisions are made from profiling on the phone.
- **CC-035.3 specifics** (minor):
  - Both curves sit in one `FixedList512Bytes<ushort>`, because this Collections version has no 256-byte list. `GameRules` grows by about 0.6 KB.
  - Strengths are per-mille, rounded to the nearest whole number when the curves are built.
  - The comfort lean's "inverse need share" is `(total − need) / (2 × total)`, so a colour with all the need gets no extra share.
  - Help wins where the help and comfort ranges overlap.
  - Even weights are (1, 1, 1), so a calm need-biased game makes exactly the uniform draw.
  - Thresholds and caps are clamped to 0–100, and exponents below 0 count as 0.
  - The curves are built with `math.pow` once per game, outside Burst in the game. A test checks that Burst and managed builds give the same draws.
- **CC-035.4 specifics** (minor; how to run it is in [test automation](../systems/test-automation.md#spawn-tuning-cc-0354)):
  - A game starts as a real new game does: an empty board, the centre indicator, then one settle (as `BoardStepSystem` does), at each mode's real board size. Moves stop at 1000.
  - The tool measures what the policy saw at each spawn by clearing the new indicator's cell on the step's final board. If one step makes two spawns (only in a settle), each is measured on the final board, so that rare case is approximate.
  - "How often the bias hits its cap" is reported as **spawns near cap**, meaning help at 75% or more of its maximum. The maximum itself needs 100% danger (a full board with no merges), so an exact "at cap" count read 0 in every row. The report also gives the mean danger at a spawn.
  - **Drought:** spawns with no single most-needed colour are skipped. That includes the first indicator, on an empty board.
  - **Profiles file:** a `uniform` line is replaced by the baseline, which always comes first. Duplicate names are a parse error. With `comfort=on` and no values, comfort is 25 / 1 / 30.
  - **Early reading for CC-035.6** (50 games per profile, starting profiles only, nothing tuned yet):
    - **Advanced Color Merge 6x6:** the greedy bot never reaches a hopeless ending. Uniform games average about 400 moves, and 8% reach the move cap.
    - **Color Merge 4x4:** Uniform ends hopeless in 46% of games. The starting profiles give 36–48%, and games run 40–65% longer.
    - **Drought:** about the same as Uniform in every mode.
    - **Why the bias barely shows:** the mean danger at a spawn is about 50. With threshold 30, exponent 1.5 and cap 50, help at danger 50 is only about 8%, so the starting profiles lean very little.
    - **For CC-035.6:** tuning will look at lower exponents and thresholds and higher caps. Advanced Color Merge needs a measure that separates profiles for this bot (for example drought or game length), or a judgement call. Both are raised at MANUAL 1.
- **CC-035.5 specifics** (minor):
  - **Slots:** three named slots on `GameConfiguration` (`standardSpawnBias`, `colorMergeSpawnBias` and `advancedColorMergeSpawnBias`) with `ProfileFor(GameMode)`.
  - **Policy:** a profile whose policy is `Uniform` counts as an empty slot.
  - **Presets:** `LoadPreset` copies only a preset's non-empty slots, through `CopySpawnBiasSlotsFrom`, which can be tested without UI. So CC-035.6 sets the tuned profile on `Default.asset`, which the menu and the resume path both copy.
  - **Editor script:** a small editor-only assembly, `CatharticColours.SpawnBias.Editor` (`Assets/Editor/SpawnBias/`), creates the profile assets. The build editor assembly references nothing in Core.
  - **Probe:** it reports danger under `Uniform` with the default danger settings, so the field stays useful there. It computes the weights at the indicator's cell, or the centre cell when there is no indicator.
  - **Release builds:** the probe changes are inside the existing development-only `#if`, and `ReleaseBuildProbeTests` pass. `tools/check-probe.ps1` on a release APK runs with the device build at the PR (CC-035.7).
- **CC-035.6 tuning result** (`tools/spawn-tuning/cc035-6-grid.txt`, 16 profiles, 200 seeded games each, greedy bot):
  - **Color Merge 4x4:** Uniform ends hopeless in 45.5% of games. The bias lowers that to 10–32%; stronger profiles push more games to the 1000-move cap (up to 51%), which reads as too easy.
  - **Advanced Color Merge 6x6:** the bot never reaches a hopeless ending, even on Uniform, so this mode can't show a reduction (the stop rule's measure). Ronan judged it on game length and drought instead. Every profile lengthens games (330 moves on Uniform, 456–543 with bias); only the `Local` profiles shorten the longest drought (12.0 to about 9.8 spawns).
  - **Two-way (comfort)** made no measurable difference: help starts at danger 20 or below and the mean danger at a spawn is about 50, so comfort hardly ever applies.
  - **Need depth 1 vs 2** gave identical games: the Color Merge and Advanced chains are too short for depth 2 to add a block.
- **CC-035.6 choice (Ronan, MANUAL 1, 2026-12-04):** the recommended set.
  - **Advanced Color Merge:** `Local` need, help from danger 0, exponent 1, cap 60 (`local-t0-e1-c60`: 469 moves, drought 9.9, 9% at the move cap).
  - **Color Merge:** whole-board need, help from danger 20, exponent 1, cap 60 (`t20-e1-c60`: hopeless 24%, 4% at the move cap). So D10's "Color Merge only if it helps" is yes.
  - **Comfort off; Standard stays `Uniform`.**
- **CC-035.6, no re-record (minor divergence).** The plan expected the recorded games of the enabled modes to be re-recorded. They don't change: recorded games build their rules with `GameRules.For` (always `Uniform`) or the fixed `RecordedGames.TestBias`, never from `Default.asset`. Turning the profiles on is a configuration change only, so every recorded hash stays as it is.
- **CC-035.6 tests:** `ShippedSpawnBiasTests` (EditMode) pins the shipped values on `Default.asset`. The PlayMode probe test for an even split now uses Standard, since Advanced Color Merge's slot is no longer empty, and a new test checks that a resumed Advanced game reports `NeedBiased`. The probe test that swaps in its own profile now restores the slot's previous value.
- **CC-035.7 checks (2026-12-07):**
  - Development APK `CatharticColours-0.0.1-10309-dev.apk` built in 15 minutes.
  - `run-playthrough -Device -Area ACM` on the phone: 8 passed, 0 failed, 3 manual.
  - Release bundle `CatharticColours-0.0.1-10309-release.aab`: `check-probe.ps1 -Expect Absent` passes. The development APK passes `-Expect Present`.
  - Routing: the Haiku worker folded the test cases into the test plan. The primary model ran the builds and device run (commands with time limits, no code) and reviewed the fold-in. It moved TP-SAVE-15 before the run-last SAVE cases.

## Feature test plan
1. Advanced Color Merge, a long game: when one secondary dominates, its missing primary comes noticeably more often as the board gets tight, but not every time.
2. Early game, empty board: colours look evenly mixed.
3. Standard mode: unchanged.
4. Resume an Advanced game: the bias continues (the probe shows the same weights before and after).
5. Advanced Color Merge, Magenta-heavy resumed board (CC-035.6): over several spawns Green comes more often than an even split; the probe shows `spawnPolicy` `NeedBiased` and Green with the largest weight. Because the profile is `Local`, the weights depend on the indicator's row and column.
6. Advanced Color Merge, new game: the first spawns on a near-empty board look evenly mixed; the probe shows danger near 0 and weights close to even.
7. Color Merge, a long game: when the board fills, the colour it needs comes more often than an even split (probe: `NeedBiased`, the needed colour has the largest weight once danger passes 20).

Folded into the [test plan](../test-plan.md) in CC-035.7 as TP-ACM-09, TP-ACM-10, TP-ACM-11, TP-CM-08, TP-STD-12 and TP-SAVE-15.

## Status log
- 2026-12-03: Options discussed with Ronan; plan drafted with D1–D10 from his review; CC-067 (#144) created for the drought guard
- 2026-12-03: Approved by Ronan, with N2 single-threaded and parallel-ready (a parallel job is the first fallback if 16x16 misses its budget); sub-issues #145–#151; starts when CC-063 (PR #143) merges
