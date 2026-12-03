# CC-063 — Quick-fix batch 3

| Field | Value |
|---|---|
| Issue | [#139](https://github.com/rtumelty/Cathartic-Colours/issues/139) (status and fields live on the [board](https://github.com/users/rtumelty/projects/1)) |
| Branch | `feature/CC-063-quick-fixes` (from `develop`, created by the planning session on approval) |
| PR | [#143](https://github.com/rtumelty/Cathartic-Colours/pull/143) |
| Precedent | [CC-052](CC-052-quick-fixes.md) and [CC-041](CC-041-quick-fixes.md): one branch, one commit per issue, one PR |
| Related | [test-automation](../systems/test-automation.md), [merge-rules](../systems/merge-rules.md), [ui-layout](../systems/ui-layout.md), [presentation](../systems/presentation.md) |

## Goal
Fix the three open items in the Quick fixes phase on one branch, one commit each, with one pull request at the end:
- a device test run that never returns;
- a phone test screenshot with an unfitted camera;
- swipes that change nothing still costing a move, and no feedback when a swipe can't move anything.

## Today (verified on `develop`, 2026-12-02)
- **CC-053** ([#115](https://github.com/rtumelty/Cathartic-Colours/issues/115)): `run-playthrough.ps1 -Device` starts `device-tests.ps1` with `Start-Process -Wait`. If the child's first adb call starts the adb server, that server outlives the child and `-Wait` never returns (a CC-052 run waited 26 hours). The same happens wherever adb output is captured while adb starts its server. The issue lists the fix ideas.
- **CC-054** ([#116](https://github.com/rtumelty/Cathartic-Colours/issues/116)): in the device test app, TP-SAVE-02's screenshot shows the camera before it's fitted. `GameRenderer` subscribes to `OnLayoutRecalculated` from a coroutine, and `LayoutObserver` fires once, about 100 ms in, so the event can be missed. It wasn't seen by hand on the development build, but the same race could hit a player on a slower phone. CC-018 has since rewritten the board's rendering, so the session first checks whether it still happens.
- **CC-061** ([#135](https://github.com/rtumelty/Cathartic-Colours/issues/135)): `BoardSimulation.Step` accepts every move in one of the four directions while the game isn't over. A swipe that moves nothing still:
  - resolves the indicator;
  - places a new one;
  - counts as a move.

  `BoardStepSystem` counts a move whenever `Accepted` is true.

## Scope
**In, in this order** (each issue becomes a sub-issue of CC-063):

| # | Issue | Fix | Risk / worker |
|---|---|---|---|
| 1 | [CC-053](https://github.com/rtumelty/Cathartic-Colours/issues/115) | Wait on the child's process object with a hard time limit, not `-Wait`. `device.ps1` and `device-tests.ps1` start the adb server detached (no redirected output) before their first adb call. Prove it: after `adb kill-server`, `-Device -Case TP-STD-04` returns and writes its report, and so does `device.ps1 state`. Update test-automation. First, because every later device check depends on it. | Low / Sonnet |
| 2 | [CC-054](https://github.com/rtumelty/Cathartic-Colours/issues/116) | First check whether it still happens after CC-018 (3 runs of `-Device -Case TP-SAVE-02`). If it does, `GameRenderer` reads the current layout when it subscribes, instead of waiting for the next event. Prove it with the case's screenshot framed correctly in 3 runs, and a PlayMode check that the camera is fitted after a resume. If it doesn't happen any more, close it with the evidence. | Medium / Sonnet |
| 3 | [CC-061](https://github.com/rtumelty/Cathartic-Colours/issues/135) | A move is **valid only if at least one block slides or merges** (D2). An invalid move changes nothing on the board: no indicator resolves, nothing spawns, no move is counted and no random number is drawn. A board whose only blocks are indicators **resolves on its own**, without input (D5). EditMode tests for D2 and D5; the recorded games recorded anew with valid moves only (D3). Update merge-rules and the test plan. | **High / primary** |
| 4 | [CC-064](https://github.com/rtumelty/Cathartic-Colours/issues/140) | **Feedback for an invalid swipe** (D6): a short camera shake along the swipe direction and a new FMOD event, `event:/SFX/InvalidMove`. The simulation reports the invalid move; ECS raises an audio event and a one-off presentation event, as merges do. Shake settings in `BoardStyle`. Needs MANUAL 1 for the sound. | Medium / Sonnet |

**Out**
- A haptic for an invalid swipe (not asked for; easy to add later in `BoardStyle`).
- New finds become backlog issues, not part of this branch.

## Decisions
- **D1 — Batch workflow without stops** (as CC-041 and CC-052).
- **D2 — What counts as a change** (Ronan, 2026-12-02). A move is valid only if at least one block slides or merges. Resolving an indicator doesn't count.
  - **No stuck states:** on any grid of 2x2 or more, if a non-indicator block and an empty cell both exist, some block can slide. So the game-over rule (no empty cell and no merge) stays the same. CC-061's tests check this over every reachable small board.
- **D3 — Recorded games use valid moves only** (Ronan, 2026-12-02). The recorded-game generator picks each move from the directions that would change the board, so no recorded game relies on a swipe that changes nothing. Both spawn rules' games are recorded anew in their own commit, with D2, D3 and D5 named in its message. Tests that expect exact boards are updated to the new behaviour, not loosened. A separate test checks that an invalid move leaves the board, score, move count and random state unchanged.
- **D4 — Order:** CC-053 first, because it makes device runs reliable. Then CC-054. CC-061 next, so the recorded-game change lands on its own. CC-064 last, because it builds on CC-061's invalid-move result.
- **D5 — A board of only indicators resolves on its own** (Ronan, 2026-12-02: no reason to wait for input).
  - It runs phases 2 to 4 of a move without the slide: resolve the indicators, grid change, then spawn. So the next spawn is still previewed, and no move is counted.
  - It runs at the start of a new game, when a game is resumed, and after any move that leaves only indicators on the board (for example a clear that empties it).
  - Random draws keep the spawn rule's documented order. A wildcard indicator draws its colour here, and a previewed one draws nothing.
  - With spawning off, the indicator resolves and nothing new appears.
  - On screen the indicator turns into its block with the usual appear animation.
- **D6 — Feedback for an invalid swipe** (Ronan, 2026-12-02).
  - A short camera shake along the swipe direction, so it reads as "can't go that way". Its length and strength are set in `BoardStyle`, and CC-058's reduce-motion setting will turn it off later.
  - A new FMOD event, `event:/SFX/InvalidMove`, with its path added to `FMODEventPaths`. Until the event exists in the banks, the call does nothing and logs once, so the game never breaks.
  - Nothing happens after game over, or while the board is resolving on its own.

## Approach
- Same workflow as CC-052:
  - one commit per issue, titled `CC-0nn: <what it fixes>`;
  - every commit leaves the game playable;
  - behaviour outside an issue doesn't change.
- **Device checks:** CC-053, CC-054 and CC-064 are checked on the S23. Before each device step the session checks the phone is connected. If it isn't, it does the other fixes and tells Ronan what's waiting. Ronan's save is backed up and restored around runs on the installed game.
- **Time limits** on every batchmode, build and device run (project `CLAUDE.md` §4).

## Definition of Done (each fix)
- [ ] 0 compile errors and no new warnings
- [ ] Full EditMode and PlayMode suites pass from the command line
- [ ] Device-visible fixes: device evidence linked from this page
- [ ] Affected system pages and test-plan cases updated in the same commit
- [ ] Sub-issue set to In review on the board; committed and pushed

## Definition of Done (batch)
- [ ] All four items committed, or stopped with a recorded reason
- [ ] `-Device -Area STD` passes on the phone, and returns after an `adb kill-server`
- [ ] One Android development build at the PR
- [ ] Feature test plan folded into [test-plan.md](../test-plan.md)
- [ ] PR into `develop` with a `Closes` line for each issue; knowledge-check quiz

## Workflow
- No approval stops between fixes. Sub-issues go to In progress, then In review on push. The planning session closes them after the merge.
- **Stop and tell Ronan over Remote Control if:**
  - D2's rule needs a change to the end condition after all;
  - D5 needs a change to the save format;
  - CC-054's fix needs more than reading the layout on subscribe;
  - a fix grows beyond its issue.
- Runs in the sandbox (`E:\Projects\Cathartic-Colours`), the only feature session.

## Risk and model routing
See the Scope table. The primary model does CC-061 itself and reviews every worker's output before its commit.

## MANUAL (Ronan)
1. **During CC-064, add the sound in FMOD Studio** (FMOD edits are yours, project `CLAUDE.md` §5; the choice of sound is your call). When the session reaches it, it pushes the branch and asks to switch your manual copy (`Cathartic-Colours_2`) to it. Then:
   1. In FMOD Studio, create the event `event:/SFX/InvalidMove`, add a short sound, and assign it to the same bank as the other SFX events.
   2. Save the project (Ctrl+S) and close FMOD Studio.
   3. Commit the `Metadata/` changes on the feature branch and push, or ask the session to.

   The session pulls them into the sandbox, rebuilds the banks with `tools\build-fmod-banks.ps1` and commits the `Build/` files. Until then it carries on with the rest, since the code works without the event.
2. **At PR review, swipe against a wall on the phone.** Judge whether the shake and sound feel right: strong enough to notice, not annoying when repeated. That's a feel judgement; the agent has already proved the rule with tests.

## Divergences
- **Order (2026-12-02):** the phone wasn't connected when CC-054 came up, so CC-061 was done first, as the kickoff allowed. CC-054 waits for the phone. No other change to scope.
- **Environment:** two device-build leftovers (`ProjectSettings.asset`, a line-ending-only `UniversalRP.asset`) couldn't be discarded: the agent's permission settings blocked `git restore`. They stay uncommitted in the sandbox and are never staged (CC-065, #141).
- **CC-053 evidence:**
  - Without the phone (2026-12-02): after `adb kill-server`, a captured `tools\device.ps1 state` and `run-playthrough.ps1 -Device -Case TP-STD-04` both return (exit 3) and the runner writes its report.
  - On the S23 (2026-12-03): after `adb kill-server`, `run-playthrough.ps1 -Device -Area STD` built the test app (11:27), passed all 10 automated cases and returned in 12.5 minutes with its report. Then, after another `adb kill-server`, `device.ps1 state` returned at once ("no answer from the state probe", since the game wasn't running) instead of hanging.
- **CC-054 doesn't happen any more (2026-12-03):** three runs of `-Device -Case TP-SAVE-02` on the S23 (one build, then two runs reusing it with `-SkipBuild`) all passed. In each screenshot the 6x6 board is fitted to the width under the header, with the HUD and footer in place. The race the issue described was in the camera code that CC-018 rewrote. No code change, as the plan allows: the issue closes with this evidence.
- **CC-061 in two commits (D3):** first the recorded games, recorded anew with valid moves only, using the step code from before the rule change. Then the rule change, which left all 600 hashes unchanged. With valid moves only, a recorded game never has a board of only indicators, and never makes an invalid move.
- **CC-061 specifics:**
  - `StepResult.InvalidMove` reports an invalid move, for CC-064's feedback.
  - `BoardSimulation.Settle` does D5.
  - `BoardStepSystem` settles a board of only indicators (new or resumed game) before handling a move. It counts no move, plays no sound and saves nothing, since a resumed game settles the same way again from the saved random state.
  - Tests that relied on swipes changing nothing now use valid moves. A wall or blocked press is now asserted as an invalid move. A full board's failed spawn is tested on the spawn rule itself, since no valid move can reach it now.
  - The PlayMode game-over board (`CaseChecks.AlmostFullCheckerboard`) is now coloured (x + 2y) mod 3 and ends the game with Left, which slides the bottom row.
- **CC-061 follow-up:** PlayMode tests that start an unseeded game and press a fixed direction could hit a rare invalid move (TP-SAVE-09 failed once). They now pick a direction that slides a block (`CaseChecks.ValidMove`).
- **CC-064 specifics:**
  - Missing FMOD events: `RuntimeManager.PlayOneShot` doesn't throw for an unknown path, but FMOD logs an error on every call, which also fails PlayMode tests. So `SafeOneShot` checks the path against the loaded banks' events first and skips a missing one with a single warning per path.
  - `InvalidMoveEffectsSystem` lives in `Gameplay/` with namespace `ECS.Systems`, as `MergeEffectsSystem` does.
  - The shake settings are under a new "Invalid swipe (CC-064)" header in `BoardStyle`, after the juice fields.
- **MANUAL 1 moved out (Ronan, 2026-12-03):** the FMOD event `event:/SFX/InvalidMove` is a new backlog item, [CC-066](https://github.com/rtumelty/Cathartic-Colours/issues/142). CC-064 ships the shake and the audio call; until the event exists the call is skipped with one warning.
- **CC-061 edge, not a stop:** with the spawn toggle off, a board emptied by a clear would leave nothing to move. It can't be reached: with spawning off a game starts with one block, and blocks only ever get fewer through merges.

## Feature test plan
1. Device run after `adb kill-server` returns with a report (CC-053).
2. TP-SAVE-02 on the phone: the board is framed under the header (CC-054).
3. Swipe towards a wall with every block already against it: nothing changes; Moves, the indicator and the score stay the same (CC-061). The camera shakes along the swipe and the invalid-move sound plays (CC-064).
4. New game: the indicator turns into a block without any input, and a new indicator appears (CC-061).
5. Clear the last pair on the board: the new indicator resolves on its own (CC-061).

## Status log
- 2026-12-02: Planned
- 2026-12-02: Approved by Ronan, with D2, D3, D5 and D6 from his review; CC-064 (#140) created; sub-issues #115, #116, #135, #140
- 2026-12-03: All four items committed; device build 9807-dev; PR #143 opened
