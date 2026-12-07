# CC-068 — Test that every FMOD event path is in the banks

| Field | Value |
|---|---|
| Issue | [#152](https://github.com/rtumelty/Cathartic-Colours/issues/152) (status and fields live on the [board](https://github.com/users/rtumelty/projects/1)) |
| Branch | `feature/CC-068-fmod-event-path-test` (from `develop`, created by the planning session on approval) |
| PR | [#155](https://github.com/rtumelty/Cathartic-Colours/pull/155) |
| Sub-issue | CC-068.1 [#153](https://github.com/rtumelty/Cathartic-Colours/issues/153) |
| Starts after | [CC-035](https://github.com/rtumelty/Cathartic-Colours/issues/55) merges, since only one feature session works in the sandbox at a time |
| Related | [CC-066](https://github.com/rtumelty/Cathartic-Colours/issues/142) (adds the missing InvalidMove event), [CC-064](https://github.com/rtumelty/Cathartic-Colours/issues/140) (`SafeOneShot`), [audio-fmod](../systems/audio-fmod.md) |

## Goal
A sound the code asks for but the banks don't contain should turn a test red, not pass quietly. Ronan, 2026-12-03: missing audio events must show up loudly, and he is asked before any error is silenced.

## Today (verified on `develop`, 2026-12-03)
- **The paths the code uses:** `FMODEventPaths` (`Assets/Scripts/ECS/Utilities/`, Core) holds six static `FixedString64Bytes` properties:
  - `Block_Move`, `Block_Merge_Small`, `Block_Merge_Medium`, `Block_Merge_Large` and `GameOver`, which are in the banks;
  - `event:/SFX/InvalidMove`, which isn't yet (CC-066).
- **How a missing event behaves:** `SafeOneShot` (CC-064) checks the loaded banks before playing, and skips a missing event with one warning per path. Nothing fails, so a missing event is easy to miss.
- **The banks:** committed in `Cathartic Colours - FMOD/Build/Desktop/` and `Build/Mobile/`, each with `Master.bank` and `Master.strings.bank`. The FMOD settings asset points at them (`sourceBankPath: ../Cathartic Colours - FMOD/Build`). `Master.strings.bank` is compressed, so its paths can't be found by searching the file as text.
- **Tests:** `CatharticColours.Presentation.Tests` is an editor-only EditMode assembly. No test assembly references `FMODUnity` yet.

## Decisions (proposed)
- **D1 — Read the built banks with the FMOD Studio API.**
  - The test creates its own short-lived FMOD Studio system. It finds **every platform folder** under the bank path, not a fixed list: today that's Desktop and Mobile, and a platform added later is checked with no test change (Ronan, 2026-12-03). In each folder it loads every `.bank` and lists each bank's events with `getEventList` and `getPath`, then releases the system.
  - It checks what ships, on every platform, and doesn't depend on FMOD's editor cache, which reads only one platform.
  - **Rejected:** FMOD's editor cache (`EventManager.EventFromPath`), because it covers one platform and depends on when the cache was last refreshed. Searching the bank files as text doesn't work, because they're compressed.
- **D2 — Every path, found automatically.** The test reads all static properties of `FMODEventPaths` by reflection, so a new event path is checked without editing the test. Each missing path is listed with its platform in a single failure message.
- **D3 — No silencing.** Any missing path fails the test. There is no list of allowed missing events, which would be exactly the quiet skipping Ronan doesn't want.
  - **While CC-066 is open, the test fails for InvalidMove.** CC-068 waits for CC-035 anyway, so CC-066 (your FMOD step) can land before it starts.
  - If CC-066 isn't merged when the CC-068 session starts, the session stops and asks you. The options would be to wait, or to mark that one case as an expected failure linked to #142, which is your call.
- **D4 — Where it lives:** `CatharticColours.Presentation.Tests`, with a reference to `FMODUnity` added. FMOD is an audio-and-presentation concern, and that assembly is editor-only. The bank folder comes from the FMOD settings asset, not a hard-coded path.
- **D5 — A guard for the guard.** If the test finds no platform folders, a folder with no banks, or no events at all, it fails rather than passing on an empty list.

## Deliverable

### CC-068.1 ([#153](https://github.com/rtumelty/Cathartic-Colours/issues/153)) — The test
**Risk:** Low · **Worker:** Sonnet · **Review:** primary
- The test (D1, D2, D3, D5), and the `FMODUnity` reference on the test assembly.
- audio-fmod system page: how missing events are caught. Test plan: TP-AUDIO-07 notes that the EditMode test checks the event exists.

**Tests (EditMode):**
- All paths present in every platform folder: passes once CC-066 is in.
- The check itself:
  - a fake path such as `event:/DoesNotExist` checked through the same helper is reported missing, for each platform folder found;
  - an empty bank folder fails with "no banks found".
  - a test bank folder with a third platform folder copied from Desktop is checked too, so new platforms are picked up.

**Definition of Done** (template plus):
- [ ] Runs in the normal EditMode suite and adds less than 5 seconds to it (CC-060)
- [ ] Wrap-up: PR into `develop` with `Closes #152`; quiz. No device build is needed, since nothing in the game changes.

## Workflow
- One deliverable, so it's one approval: your review of the PR.
- **Stop and tell Ronan over Remote Control if:**
  - CC-066 isn't merged when the session starts (D3);
  - FMOD can't load the banks in a batchmode EditMode run.
- Runs in the sandbox (`E:\Projects\Cathartic-Colours`), the only feature session.

## Risk and model routing
| Deliverable | Risk | Worker | Notes |
|---|---|---|---|
| CC-068.1 | Low | Sonnet | Test-only change; primary reviews |

## MANUAL (Ronan)
None. The FMOD sound itself is CC-066's manual step.

## Divergences
- **D3 resolved without the stop (Ronan, 2026-12-07).** CC-066 was still open at the start. Ronan's answer: the test passes or fails on what is in the banks, and is meant to fail until CC-066 adds InvalidMove. So there is no expected-failure marker, and `EveryEventPathIsInTheBanksOnEveryPlatform` is red on `develop` until #142 lands.
- **Two extra self-tests** beyond the plan: a bank root with no platform folders, and a bank root that doesn't exist. Both cover D5's guard.

## Feature test plan
1. EditMode suite: the event-path test passes, with every event found in every platform folder.
2. Temporarily add a bogus path to `FMODEventPaths` locally: the test fails and names it, for each platform. The agent does this check and doesn't commit the bogus path.

## Status log
- 2026-12-03: Requested by Ronan from the CC-063 session; planned
- 2026-12-03: Ronan's review: check every platform folder found, not only Desktop and Mobile
- 2026-12-03: Approved by Ronan; sub-issue #153
- 2026-12-07: EditMode run: 845 tests, 842 passed, 2 skipped (the existing opt-in recording and tuning tools), 1 failed: `EveryEventPathIsInTheBanksOnEveryPlatform`, naming `event:/SFX/InvalidMove` as missing on Desktop and Mobile, as intended until CC-066. The six new tests take 0.64 s in total. Feature test plan step 2 is shown by that real failure (one line per platform), so no bogus path was added. PlayMode was not rerun: only an editor-only test assembly changed
- 2026-12-07: Feature session started after CC-035 merged; develop merged in; test written (Sonnet worker, primary review)
