# CC-066 — Add the invalid-move sound in FMOD

| Field | Value |
|---|---|
| Issue | [#142](https://github.com/rtumelty/Cathartic-Colours/issues/142) (status and fields live on the [board](https://github.com/users/rtumelty/projects/1)) |
| Branch | `feature/CC-066-invalid-move-sound` (from `develop`, created by the coordination session on approval) |
| PR | — |
| Sub-issue | CC-066.1 [#186](https://github.com/rtumelty/Cathartic-Colours/issues/186) |
| Unblocks | [CC-071](https://github.com/rtumelty/Cathartic-Colours/issues/165): its release workflow runs the EditMode tests as a gate, and they are red until this event exists |
| Related | [audio-fmod](../systems/audio-fmod.md), [CC-064](https://github.com/rtumelty/Cathartic-Colours/issues/140) (added the feedback in code), [CC-068](CC-068-fmod-event-path-test.md) (the event-path test), test-plan TP-AUDIO-07 |

## Goal
A swipe where nothing can slide or merge plays a short "can't move" sound. CC-064 already raises the audio event (`FMODEventPaths.InvalidMove`, `event:/SFX/InvalidMove`) from `BoardStepSystem`, and the camera shakes along the swipe. Only the FMOD event is missing. Until it exists, `SafeOneShot` logs one "[Audio] Could not play event:/SFX/InvalidMove" warning per session, and the CC-068 EditMode test that checks every `FMODEventPaths` constant against the banks fails.

No game code changes. Approved by Ronan on 2026-12-11 ("start CC-066"), with the plan from the issue.

## Deliverable
### CC-066.1 — Add the event, rebuild the banks, check the tests
**Risk:** Low. **Worker:** primary model (a handful of commands and a review; nothing worth delegating).

**MANUAL (Ronan), in FMOD Studio, in the manual copy** (choosing the sound is a feel judgement only Ronan can make):
1. The agent first pushes the branch and asks to switch `Cathartic-Colours_2` to `feature/CC-066-invalid-move-sound` (CLAUDE.local.md).
2. In FMOD Studio, create the event `event:/SFX/InvalidMove`: a short, soft "blocked" sound. Assign it to the same bank as the other SFX events.
3. Save the project (Ctrl+S), close FMOD Studio, then commit the `Metadata/` changes on the branch and push (or ask the agent to, after reviewing the diff).

**Agent:**
1. Pull the `Metadata/` changes into the sandbox.
2. Rebuild the banks with `tools\build-fmod-banks.ps1` (sandbox only, time-limited), and commit the changed `Build/` files.
3. Run EditMode and PlayMode from the command line. The FMOD event-path test now passes, and the suites are fully green, apart from anything already known that's unrelated (name it).
4. Run TP-AUDIO-07 (automated if it is, otherwise note it for Ronan's device check), and check that the "Could not play" warning no longer appears in the log.
5. Update the wiki: audio-fmod (the event list), the TP-AUDIO-07 preconditions (drop the "until then" note), this page, and the index and log.

**Definition of Done:** the user-level template, plus: the event is in the committed banks (Desktop and Mobile); the EditMode FMOD event-path test passes; no `InvalidMove` warning in a PlayMode run.

**Tests:** no new tests; the existing CC-068 event-path test covers it.

## Device build
One, when the PR is opened (user-level §2.3), installed on the connected phone so Ronan can hear the sound in play.

## Divergences
—

## Feature test plan
1. Start a Standard game, swipe toward a wall the blocks already touch: the new sound plays once and the camera shakes.
2. Make a normal move: no invalid-move sound.
